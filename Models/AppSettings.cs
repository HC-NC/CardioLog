namespace CardioLog.Models;

/// <summary>
/// User preferences persisted in the IndexedDB <c>settings</c> store.
/// </summary>
public sealed record AppSettings
{
    public int HighSysThreshold { get; init; } = 135;

    public int HighDiaThreshold { get; init; } = 85;

    public bool EnableHealthShortcut { get; init; }

    public string ShortcutName { get; init; } = "LogPressure";

    /// <summary>
    /// Interface language preference: <c>"auto"</c> (browser language), <c>"en"</c>, or <c>"ru"</c>.
    /// </summary>
    public string Language { get; init; } = "auto";

    /// <summary>
    /// Interface theme preference: <c>"auto"</c> (system), <c>"light"</c>, or <c>"dark"</c>.
    /// </summary>
    public string Theme { get; init; } = "auto";

    /// <summary>GitHub repository in <c>owner/repo</c> form. Reserved for Phase 2.</summary>
    public string? GitHubRepo { get; init; }

    public string? GitHubBranch { get; init; } = "main";

    public string? GitHubFilePath { get; init; } = "data/cardiolog.json";

    /// <summary>
    /// Personal access token. It is stored locally in IndexedDB; the settings UI must
    /// explain that anyone with access to this browser profile can read it.
    /// </summary>
    public string? GitHubToken { get; init; }

    public bool AutoSyncGitHub { get; init; }

    /// <summary>
    /// Local time of the last completed JSON/CSV backup export or GitHub push.
    /// Null when no backup has been recorded on this device.
    /// </summary>
    public DateTimeOffset? LastBackupAt { get; init; }

    /// <summary>
    /// Optional note printed at the top of the A4 report, such as a clinic or
    /// appointment reference. Stored locally and included in JSON/GitHub backups.
    /// </summary>
    public string? ReportHeaderNote { get; init; }
}
