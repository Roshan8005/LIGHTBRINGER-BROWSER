using Lightbringer.Core.Entities;

namespace Lightbringer.Core.Services;

public enum ThemeMode
{
    System = 0,
    Light = 1,
    Dark = 2
}

public enum TabLayoutMode
{
    Horizontal = 0,
    Vertical = 1
}

public interface IThemePreferenceService
{
    Task<ThemeMode> GetThemeModeAsync(string profileId, CancellationToken ct = default);
    Task SetThemeModeAsync(string profileId, ThemeMode mode, CancellationToken ct = default);
    ThemeMode ResolveEffectiveTheme(ThemeMode mode);

    Task<TabLayoutMode> GetTabLayoutAsync(string profileId, CancellationToken ct = default);
    Task SetTabLayoutAsync(string profileId, TabLayoutMode layout, CancellationToken ct = default);

    Task<string> GetHomepageAsync(string profileId, CancellationToken ct = default);
    Task SetHomepageAsync(string profileId, string homepageUrl, CancellationToken ct = default);
}

public interface IWorkspaceService
{
    Task<WorkspaceEntity> EnsureDefaultWorkspaceAsync(string profileId, CancellationToken ct = default);
    Task<IReadOnlyList<WorkspaceEntity>> GetWorkspacesAsync(string profileId, bool includeArchived = false, CancellationToken ct = default);
    Task<WorkspaceEntity> CreateWorkspaceAsync(string profileId, string name, CancellationToken ct = default);
    Task RenameWorkspaceAsync(string workspaceId, string newName, CancellationToken ct = default);
    Task SetArchivedAsync(string workspaceId, bool isArchived, CancellationToken ct = default);

    Task<IReadOnlyList<TabGroupEntity>> GetTabGroupsAsync(string workspaceId, CancellationToken ct = default);
    Task<TabGroupEntity> CreateTabGroupAsync(string workspaceId, string title, string colorHex = "#d97706", CancellationToken ct = default);
    Task UpdateTabGroupAsync(string groupId, string title, string colorHex, bool isCollapsed, CancellationToken ct = default);
    Task DeleteTabGroupAsync(string groupId, CancellationToken ct = default);
}
