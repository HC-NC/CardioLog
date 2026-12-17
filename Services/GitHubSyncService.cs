using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Phase 1 placeholder. It intentionally performs no network I/O and never participates
/// in the local save path.
/// </summary>
public sealed class GitHubSyncService : IGitHubSyncService
{
    private const string PhaseTwoMessage =
        "GitHub backup is planned for Phase 2 and is not available yet.";

    public Task<GitHubSyncResult> PushBackupAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new GitHubSyncResult(false, PhaseTwoMessage, null));
    }

    public Task<GitHubSyncResult> PullBackupAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new GitHubSyncResult(false, PhaseTwoMessage, null));
    }
}
