namespace CardioLog.Models;

/// <summary>
/// Portable, versioned backup document used for JSON export and import.
/// </summary>
public sealed record DataExportDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public DateTimeOffset ExportedAt { get; init; }

    public IReadOnlyList<MeasurementEntry> Measurements { get; init; } = Array.Empty<MeasurementEntry>();

    public AppSettings Settings { get; init; } = new();
}
