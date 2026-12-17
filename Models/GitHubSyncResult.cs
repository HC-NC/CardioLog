namespace CardioLog.Models;

public sealed record GitHubSyncResult(
    bool Succeeded,
    string? Message,
    DateTimeOffset? CompletedAt);
