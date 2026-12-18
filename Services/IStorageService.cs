using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Local-first persistence contract. The IndexedDB implementation is the only
/// source of truth for readings and settings in Phase 1.
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Opens the database, creates object stores when needed, seeds default settings,
    /// and makes a best-effort persistent-storage request.
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the browser's best-effort persistent-storage status after initialization.
    /// </summary>
    Task<StoragePersistenceStatus> GetPersistenceStatusAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MeasurementEntry>> GetMeasurementsAsync(
        CancellationToken cancellationToken = default);

    Task<MeasurementEntry?> GetMeasurementAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task SaveMeasurementAsync(
        MeasurementEntry entry,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a reading and reports whether it existed.</summary>
    Task<bool> DeleteMeasurementAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<AppSettings> GetSettingsAsync(
        CancellationToken cancellationToken = default);

    Task SaveSettingsAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Merges measurements by <see cref="MeasurementEntry.Id"/>, keeping existing records.
    /// Returns the number of newly added readings.
    /// </summary>
    Task<int> ImportAndMergeAsync(
        DataExportDocument document,
        CancellationToken cancellationToken = default);

    /// <summary>Serializes all local data as a formatted, versioned JSON document.</summary>
    Task<string> ExportRawJsonAsync(
        CancellationToken cancellationToken = default);
}
