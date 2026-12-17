using CardioLog.Models;
using Microsoft.JSInterop;

namespace CardioLog.Services;

public sealed class HealthBridgeService : IHealthBridgeService
{
    private readonly IJSRuntime _js;

    public HealthBridgeService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<bool> LaunchShortcutAsync(
        string shortcutName,
        MeasurementEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shortcutName);
        ArgumentNullException.ThrowIfNull(entry);

        var text = $"{entry.Sys};{entry.Dia};{entry.Pulse}";
        var url = "shortcuts://run-shortcut"
            + $"?name={Uri.EscapeDataString(shortcutName)}"
            + "&input=text"
            + $"&text={Uri.EscapeDataString(text)}";

        return await _js.InvokeAsync<bool>("cardioLog.shortcuts.launch", cancellationToken, url);
    }
}
