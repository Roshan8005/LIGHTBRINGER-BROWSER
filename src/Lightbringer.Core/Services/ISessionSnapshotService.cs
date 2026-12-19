namespace Lightbringer.Core.Services;

public sealed record SessionTabSnapshot(
    string Id,
    string Url,
    string Title,
    int SortOrder,
    bool IsPinned,
    bool IsActive,
    string? TabGroupId = null,
    string? WorkspaceId = null);

public sealed record SessionRecoveryInfo(
    string SessionId,
    IReadOnlyList<SessionTabSnapshot> Tabs,
    string SavedUtc);

/// <summary>
/// Persists open tab sessions to SQLite for crash recovery and clean-exit restore.
/// </summary>
public interface ISessionSnapshotService
{
    Task SaveSnapshotAsync(
        string profileId,
        string workspaceId,
        IReadOnlyList<SessionTabSnapshot> tabs,
        string? windowBounds,
        bool isCleanExit,
        CancellationToken ct = default);

    Task MarkSessionStartedAsync(string profileId, string workspaceId, CancellationToken ct = default);
    Task<SessionRecoveryInfo?> GetUncleanExitRecoveryAsync(string profileId, CancellationToken ct = default);
    Task MarkCleanExitAsync(string profileId, CancellationToken ct = default);
}
