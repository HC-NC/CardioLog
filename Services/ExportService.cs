using System.Globalization;
using System.Text;
using System.Text.Json;
using CardioLog.Models;
using Microsoft.JSInterop;

namespace CardioLog.Services;

/// <summary>
/// Creates portable CSV/JSON files and delegates sharing/downloading to the browser.
/// </summary>
public sealed class ExportService : IExportService
{
    private static readonly JsonSerializerOptions ExportJsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly IJSRuntime _js;

    public ExportService(IJSRuntime js)
    {
        _js = js;
    }

    public byte[] CreateCsv(IReadOnlyCollection<MeasurementEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var builder = new StringBuilder();
        builder.Append("Date/Time;Sys;Dia;Pulse;PulsePressure;Tag;Note\r\n");

        foreach (var entry in entries)
        {
            builder.Append(EscapeCsvField(entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
            builder.Append(';').Append(entry.Sys.ToString(CultureInfo.InvariantCulture));
            builder.Append(';').Append(entry.Dia.ToString(CultureInfo.InvariantCulture));
            builder.Append(';').Append(entry.Pulse.ToString(CultureInfo.InvariantCulture));
            builder.Append(';').Append(entry.PulsePressure.ToString(CultureInfo.InvariantCulture));
            builder.Append(';').Append(EscapeCsvField(entry.ContextTag));
            builder.Append(';').Append(EscapeCsvField(entry.Note));
            builder.Append("\r\n");
        }

        return Encoding.UTF8.GetBytes("\uFEFF" + builder);
    }

    public string CreateJson(DataExportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return JsonSerializer.Serialize(document, ExportJsonOptions);
    }

    public async Task<bool> ShareFileAsync(
        string fileName,
        string contentType,
        byte[] contents,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentNullException.ThrowIfNull(contents);

        cancellationToken.ThrowIfCancellationRequested();

        return await _js.InvokeAsync<bool>(
            "cardioLog.files.shareOrDownload",
            cancellationToken,
            fileName,
            contentType,
            Convert.ToBase64String(contents));
    }

    public async Task DownloadFileAsync(
        string fileName,
        string contentType,
        byte[] contents,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentNullException.ThrowIfNull(contents);

        cancellationToken.ThrowIfCancellationRequested();

        await _js.InvokeVoidAsync(
            "cardioLog.files.download",
            cancellationToken,
            fileName,
            contentType,
            Convert.ToBase64String(contents));
    }

    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuoting = value.IndexOfAny([';', '"', '\r', '\n']) >= 0;
        if (!needsQuoting)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
