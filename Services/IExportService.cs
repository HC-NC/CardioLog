using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Produces portable files and hands them to the platform share sheet or download fallback.
/// </summary>
public interface IExportService
{
    /// <summary>UTF-8 with BOM, semicolon-delimited, Excel-friendly CSV.</summary>
    byte[] CreateCsv(IReadOnlyCollection<MeasurementEntry> entries);

    /// <summary>Formatted, versioned JSON backup.</summary>
    string CreateJson(DataExportDocument document);

    /// <summary>
    /// Attempts <c>navigator.share({ files })</c>. Returns <c>false</c> when the browser
    /// cannot share files, allowing the caller to use <see cref="DownloadFileAsync"/>.
    /// </summary>
    Task<bool> ShareFileAsync(
        string fileName,
        string contentType,
        byte[] contents,
        CancellationToken cancellationToken = default);

    /// <summary>Standard <c>&lt;a download&gt;</c> fallback for desktop browsers.</summary>
    Task DownloadFileAsync(
        string fileName,
        string contentType,
        byte[] contents,
        CancellationToken cancellationToken = default);
}
