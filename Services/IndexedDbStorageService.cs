using System.Text.Json;
using CardioLog.Models;
using Microsoft.JSInterop;

namespace CardioLog.Services;

/// <summary>
/// Thin C# facade over <c>wwwroot/js/interop.js</c>. All IndexedDB mechanics live in
/// JavaScript so the browser storage boundary stays small and explicit.
/// </summary>
public sealed class IndexedDbStorageService : IStorageService
{
    private static readonly JsonSerializerOptions ExportJsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly IJSRuntime _js;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public IndexedDbStorageService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
            {
                return;
            }

            await _js.InvokeVoidAsync("cardioLog.storage.initialize", cancellationToken);

            var settings = await _js.InvokeAsync<AppSettings?>(
                "cardioLog.storage.getSettings",
                cancellationToken);

            if (settings is null)
            {
                await PutSettingsCoreAsync(new AppSettings(), cancellationToken);
            }

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<StoragePersistenceStatus> GetPersistenceStatusAsync(
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var status = await _js.InvokeAsync<StoragePersistenceStatus?>(
            "cardioLog.storage.getPersistenceStatus",
            cancellationToken);

        return status ?? new StoragePersistenceStatus(false, false);
    }

    public async Task<IReadOnlyList<MeasurementEntry>> GetMeasurementsAsync(
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var entries = await _js.InvokeAsync<MeasurementEntry[]>(
            "cardioLog.storage.getAllMeasurements",
            cancellationToken);

        return entries ?? Array.Empty<MeasurementEntry>();
    }

    public async Task<MeasurementEntry?> GetMeasurementAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        return await _js.InvokeAsync<MeasurementEntry?>(
            "cardioLog.storage.getMeasurement",
            cancellationToken,
            id);
    }

    public async Task SaveMeasurementAsync(
        MeasurementEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Sys <= 0 || entry.Dia <= 0 || entry.Pulse <= 0)
        {
            throw new ArgumentException("Systolic, diastolic, and pulse values must be positive.", nameof(entry));
        }

        await EnsureInitializedAsync(cancellationToken);

        var normalized = entry with
        {
            Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id,
            ContextTag = string.IsNullOrWhiteSpace(entry.ContextTag) ? "Other" : entry.ContextTag,
            Note = string.IsNullOrWhiteSpace(entry.Note) ? null : entry.Note.Trim()
        };

        await _js.InvokeVoidAsync("cardioLog.storage.putMeasurement", cancellationToken, normalized);
    }

    public async Task<bool> DeleteMeasurementAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        return await _js.InvokeAsync<bool>(
            "cardioLog.storage.deleteMeasurement",
            cancellationToken,
            id);
    }

    public async Task<AppSettings> GetSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var settings = await _js.InvokeAsync<AppSettings?>(
            "cardioLog.storage.getSettings",
            cancellationToken);

        return settings ?? new AppSettings();
    }

    public async Task SaveSettingsAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await EnsureInitializedAsync(cancellationToken);
        await PutSettingsCoreAsync(settings, cancellationToken);
    }

    public async Task<int> ImportAndMergeAsync(
        DataExportDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.SchemaVersion <= 0 || document.SchemaVersion > DataExportDocument.CurrentSchemaVersion)
        {
            throw new ArgumentException(
                $"Unsupported backup schema version {document.SchemaVersion}.",
                nameof(document));
        }

        await EnsureInitializedAsync(cancellationToken);

        var entries = document.Measurements
            .Where(entry => entry.Id != Guid.Empty)
            .Select(entry => entry with
            {
                ContextTag = string.IsNullOrWhiteSpace(entry.ContextTag) ? "Other" : entry.ContextTag,
                Note = string.IsNullOrWhiteSpace(entry.Note) ? null : entry.Note.Trim()
            })
            .ToArray();

        if (entries.Length == 0)
        {
            return 0;
        }

        return await _js.InvokeAsync<int>(
            "cardioLog.storage.mergeMeasurements",
            cancellationToken,
            new object?[] { entries });
    }

    public async Task<string> ExportRawJsonAsync(
        CancellationToken cancellationToken = default)
    {
        var entries = await GetMeasurementsAsync(cancellationToken);
        var settings = await GetSettingsAsync(cancellationToken);

        var document = new DataExportDocument
        {
            ExportedAt = DateTimeOffset.Now,
            Measurements = entries.OrderBy(entry => entry.Timestamp).ToArray(),
            Settings = settings
        };

        return JsonSerializer.Serialize(document, ExportJsonOptions);
    }

    private async Task PutSettingsCoreAsync(
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        await _js.InvokeVoidAsync("cardioLog.storage.putSettings", cancellationToken, settings);
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (!_initialized)
        {
            await InitializeAsync(cancellationToken);
        }
    }
}
