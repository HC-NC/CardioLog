using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Phase 2 GitHub Contents API backup. Phase 1 ships an isolated stub so the offline
/// entry flow never depends on network availability.
/// </summary>
public interface IGitHubSyncService
{
    Task<GitHubSyncResult> PushBackupAsync(
        CancellationToken cancellationToken = default);

    Task<GitHubSyncResult> PullBackupAsync(
        CancellationToken cancellationToken = default);
}
