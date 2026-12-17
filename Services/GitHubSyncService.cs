using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Phase 1 placeholder. It intentionally performs no network I/O and never participates
/// in the local save path.
/// </summary>
public sealed class GitHubSyncService : IGitHubSyncService
{
    private readonly ILocalizationService _localization;

    public GitHubSyncService(ILocalizationService localization)
    {
        _localization = localization;
    }

    public Task<GitHubSyncResult> PushBackupAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new GitHubSyncResult(
            false,
            _localization[LocalizationKey.SettingsGitHubPhaseTwoMessage],
            null));
    }

    public Task<GitHubSyncResult> PullBackupAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new GitHubSyncResult(
            false,
            _localization[LocalizationKey.SettingsGitHubPhaseTwoMessage],
            null));
    }
}
