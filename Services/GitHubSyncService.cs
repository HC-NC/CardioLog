using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Backs up and restores the local IndexedDB data through the GitHub Contents REST API.
/// All requests are explicit and token-scoped; the personal access token is never serialized
/// into the uploaded document.
/// </summary>
public sealed class GitHubSyncService : IGitHubSyncService
{
    private const string ApiRoot = "https://api.github.com";
    private const string CommitMessage = "chore(backup): update cardiolog backup";

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _http;
    private readonly IStorageService _storage;
    private readonly ILocalizationService _localization;

    public GitHubSyncService(
        HttpClient http,
        IStorageService storage,
        ILocalizationService localization)
    {
        _http = http;
        _storage = storage;
        _localization = localization;
    }

    public async Task<GitHubSyncResult> PushBackupAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await _storage.GetSettingsAsync(cancellationToken);
        if (!TryCreateConnection(settings, out var connection, out var validationError))
        {
            return Failure(validationError);
        }

        try
        {
            var entries = await _storage.GetMeasurementsAsync(cancellationToken);
            var document = new DataExportDocument
            {
                ExportedAt = DateTimeOffset.Now,
                Measurements = entries.OrderBy(entry => entry.Timestamp).ToArray(),
                Settings = settings with { GitHubToken = null }
            };

            var json = JsonSerializer.Serialize(document, JsonOptions);
            var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));

            string? sha;
            using (var metadataRequest = CreateRequest(
                       HttpMethod.Get,
                       ContentsUrl(connection, includeRef: true),
                       connection.Token))
            using (var metadataResponse = await _http.SendAsync(metadataRequest, cancellationToken))
            {
                if (metadataResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    sha = null;
                }
                else if (metadataResponse.StatusCode == HttpStatusCode.OK)
                {
                    var metadata = await ReadMetadataAsync(metadataResponse, cancellationToken);
                    if (metadata is null || string.IsNullOrWhiteSpace(metadata.Sha))
                    {
                        return Failure(LocalizationKey.SettingsGitHubRepoNotFound);
                    }

                    sha = metadata.Sha;
                }
                else
                {
                    return Failure(StatusErrorKey(metadataResponse.StatusCode));
                }
            }

            object payload = string.IsNullOrWhiteSpace(sha)
                ? new { message = CommitMessage, content = base64, branch = connection.Branch }
                : new { message = CommitMessage, content = base64, branch = connection.Branch, sha };

            using var putRequest = CreateRequest(
                HttpMethod.Put,
                ContentsUrl(connection, includeRef: false),
                connection.Token);
            putRequest.Content = new StringContent(
                JsonSerializer.Serialize(payload, JsonOptions),
                Encoding.UTF8,
                "application/json");

            using var putResponse = await _http.SendAsync(putRequest, cancellationToken);
            if (putResponse.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Created))
            {
                return Failure(StatusErrorKey(putResponse.StatusCode));
            }

            var completedAt = DateTimeOffset.Now;
            await TryRecordBackupAsync(completedAt);

            return new GitHubSyncResult(
                true,
                _localization.Format(
                    LocalizationKey.SettingsGitHubPushSuccess,
                    connection.Repo,
                    connection.Branch),
                completedAt);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Failure(LocalizationKey.SettingsGitHubOffline);
        }
        catch (HttpRequestException)
        {
            return Failure(LocalizationKey.SettingsGitHubOffline);
        }
        catch (JsonException)
        {
            return Failure(LocalizationKey.SettingsGitHubRepoNotFound);
        }
    }

    public async Task<GitHubSyncResult> PullBackupAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await _storage.GetSettingsAsync(cancellationToken);
        if (!TryCreateConnection(settings, out var connection, out var validationError))
        {
            return Failure(validationError);
        }

        try
        {
            using var request = CreateRequest(
                HttpMethod.Get,
                ContentsUrl(connection, includeRef: true),
                connection.Token);
            using var response = await _http.SendAsync(request, cancellationToken);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                return Failure(StatusErrorKey(response.StatusCode));
            }

            var metadata = await ReadMetadataAsync(response, cancellationToken);
            if (metadata is null
                || string.IsNullOrWhiteSpace(metadata.Content)
                || !string.Equals(metadata.Encoding, "base64", StringComparison.OrdinalIgnoreCase))
            {
                return Failure(LocalizationKey.SettingsGitHubInvalidBackup);
            }

            var base64 = metadata.Content
                .Replace("\r", string.Empty, StringComparison.Ordinal)
                .Replace("\n", string.Empty, StringComparison.Ordinal);

            DataExportDocument? document;
            try
            {
                var bytes = Convert.FromBase64String(base64);
                var json = Encoding.UTF8.GetString(bytes);
                document = JsonSerializer.Deserialize<DataExportDocument>(json, JsonOptions);
            }
            catch (FormatException)
            {
                return Failure(LocalizationKey.SettingsGitHubInvalidBackup);
            }
            catch (JsonException)
            {
                return Failure(LocalizationKey.SettingsGitHubInvalidBackup);
            }

            if (document is null)
            {
                return Failure(LocalizationKey.SettingsGitHubInvalidBackup);
            }

            if (document.SchemaVersion <= 0
                || document.SchemaVersion > DataExportDocument.CurrentSchemaVersion)
            {
                return Failure(LocalizationKey.SettingsGitHubSchemaError);
            }

            var added = await _storage.ImportAndMergeAsync(document, cancellationToken);

            return new GitHubSyncResult(
                true,
                _localization.FormatPlural(
                    added,
                    LocalizationKey.SettingsGitHubPullMergedOne,
                    LocalizationKey.SettingsGitHubPullMergedFew,
                    LocalizationKey.SettingsGitHubPullMergedMany,
                    added),
                DateTimeOffset.Now);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Failure(LocalizationKey.SettingsGitHubOffline);
        }
        catch (HttpRequestException)
        {
            return Failure(LocalizationKey.SettingsGitHubOffline);
        }
        catch (JsonException)
        {
            return Failure(LocalizationKey.SettingsGitHubInvalidBackup);
        }
        catch (ArgumentException)
        {
            return Failure(LocalizationKey.SettingsGitHubSchemaError);
        }
    }

    private async Task TryRecordBackupAsync(DateTimeOffset backupAt)
    {
        try
        {
            var current = await _storage.GetSettingsAsync(CancellationToken.None);
            await _storage.SaveSettingsAsync(
                current with { LastBackupAt = backupAt },
                CancellationToken.None);
        }
        catch (Exception)
        {
            // Backup freshness metadata is advisory; the uploaded backup already succeeded.
        }
    }

    private async Task<ContentsMetadata?> ReadMetadataAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<ContentsMetadata>(
            stream,
            JsonOptions,
            cancellationToken);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        request.Headers.UserAgent.ParseAdd("CardioLog-PWA");
        return request;
    }

    private static string ContentsUrl(Connection connection, bool includeRef)
    {
        var encodedPath = string.Join(
            "/",
            connection.Path.Split('/').Select(Uri.EscapeDataString));
        var url = $"{ApiRoot}/repos/{connection.Repo}/contents/{encodedPath}";

        return includeRef
            ? $"{url}?ref={Uri.EscapeDataString(connection.Branch)}"
            : url;
    }

    private GitHubSyncResult Failure(LocalizationKey key) =>
        new(false, _localization[key], null);

    private static LocalizationKey StatusErrorKey(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => LocalizationKey.SettingsGitHubAuthError,
        HttpStatusCode.Forbidden => LocalizationKey.SettingsGitHubPermissionError,
        HttpStatusCode.NotFound => LocalizationKey.SettingsGitHubRepoNotFound,
        HttpStatusCode.Conflict => LocalizationKey.SettingsGitHubConflict,
        _ => LocalizationKey.SettingsGitHubRequestFailed
    };

    private static bool TryCreateConnection(
        AppSettings settings,
        out Connection connection,
        out LocalizationKey error)
    {
        connection = default!;
        error = default;

        if (!IsValidRepository(settings.GitHubRepo))
        {
            error = LocalizationKey.SettingsGitHubRepoInvalid;
            return false;
        }

        if (!IsValidBranch(settings.GitHubBranch))
        {
            error = LocalizationKey.SettingsGitHubBranchInvalid;
            return false;
        }

        if (!IsValidPath(settings.GitHubFilePath))
        {
            error = LocalizationKey.SettingsGitHubPathInvalid;
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.GitHubToken))
        {
            error = LocalizationKey.SettingsGitHubTokenRequired;
            return false;
        }

        connection = new Connection(
            settings.GitHubRepo!.Trim(),
            settings.GitHubBranch!.Trim(),
            settings.GitHubFilePath!.Trim(),
            settings.GitHubToken.Trim());
        return true;
    }

    private static bool IsValidRepository(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Trim().Split('/');
        return parts.Length == 2
            && parts.All(part => part.Length > 0
                && part is not "." and not ".."
                && !part.Any(char.IsWhiteSpace)
                && !part.Any(char.IsControl));
    }

    private static bool IsValidBranch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var branch = value.Trim();
        return branch.Length <= 255
            && branch is not "." and not ".."
            && !branch.StartsWith('/')
            && !branch.EndsWith('/')
            && !branch.Contains("..", StringComparison.Ordinal)
            && !branch.Contains("//", StringComparison.Ordinal)
            && !branch.Any(char.IsWhiteSpace)
            && !branch.Any(char.IsControl)
            && branch.IndexOfAny(['~', '^', ':', '?', '*', '[', '\\']) < 0;
    }

    private static bool IsValidPath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var path = value.Trim();
        return !path.StartsWith('/')
            && !path.EndsWith('/')
            && !path.Contains('\\')
            && !path.Any(char.IsControl)
            && path.Split('/').All(segment =>
                segment.Length > 0 && segment is not "." and not "..");
    }

    private sealed record Connection(string Repo, string Branch, string Path, string Token);

    private sealed record ContentsMetadata(string? Sha, string? Content, string? Encoding);
}
