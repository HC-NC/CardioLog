namespace CardioLog.Models;

/// <summary>
/// Best-effort browser persistent-storage result. <see cref="Supported"/> reflects
/// whether the Storage API is available; <see cref="Persisted"/> is true only when
/// the browser has granted durable storage for this origin.
/// </summary>
public sealed record StoragePersistenceStatus(bool Supported, bool Persisted);
