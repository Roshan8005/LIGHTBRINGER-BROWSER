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

/// <summary>
/// Persists open browser tab sessions to SQLite for crash recovery and clean-exit restore.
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
}
