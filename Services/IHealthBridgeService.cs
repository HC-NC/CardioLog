using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Opens an Apple Shortcuts automation with a reading encoded as <c>Sys;Dia;Pulse;Date</c>.
/// Launching is best-effort because iOS may decline custom-scheme navigation.
/// </summary>
public interface IHealthBridgeService
{
    Task<bool> LaunchShortcutAsync(
        string shortcutName,
        MeasurementEntry entry,
        CancellationToken cancellationToken = default);
}
