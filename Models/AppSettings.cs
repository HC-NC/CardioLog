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
}
