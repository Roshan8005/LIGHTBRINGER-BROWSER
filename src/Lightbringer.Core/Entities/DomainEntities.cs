namespace Lightbringer.Core.Entities;

public sealed class ProfileEntity
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "globe";
    public string AccentColor { get; set; } = "#0f2b4c";
    public string DataFolder { get; set; } = string.Empty;
    public string? ProxyUrl { get; set; }
    public bool IsDefault { get; set; }
    public string CreatedUtc { get; set; } = string.Empty;
    public string UpdatedUtc { get; set; } = string.Empty;

    public ICollection<WorkspaceEntity> Workspaces { get; set; } = new List<WorkspaceEntity>();
    public ICollection<SessionEntity> Sessions { get; set; } = new List<SessionEntity>();
    public ICollection<BookmarkFolderEntity> BookmarkFolders { get; set; } = new List<BookmarkFolderEntity>();
    public ICollection<BookmarkEntity> Bookmarks { get; set; } = new List<BookmarkEntity>();
    public ICollection<HistoryEntryEntity> HistoryEntries { get; set; } = new List<HistoryEntryEntity>();
    public ICollection<DownloadEntity> Downloads { get; set; } = new List<DownloadEntity>();
    public ICollection<PermissionEntity> Permissions { get; set; } = new List<PermissionEntity>();
}

public sealed class WorkspaceEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsArchived { get; set; }
    public string CreatedUtc { get; set; } = string.Empty;

    public ProfileEntity? Profile { get; set; }
    public ICollection<TabGroupEntity> TabGroups { get; set; } = new List<TabGroupEntity>();
    public ICollection<SessionTabEntity> SessionTabs { get; set; } = new List<SessionTabEntity>();
}

public sealed class TabGroupEntity
{
    public string Id { get; set; } = string.Empty;
    public string WorkspaceId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#d97706";
    public bool IsCollapsed { get; set; }

    public WorkspaceEntity? Workspace { get; set; }
    public ICollection<SessionTabEntity> SessionTabs { get; set; } = new List<SessionTabEntity>();
}

public sealed class SessionEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string? WindowBounds { get; set; }
    public string SavedUtc { get; set; } = string.Empty;
    public bool IsCleanExit { get; set; }

    public ProfileEntity? Profile { get; set; }
    public ICollection<SessionTabEntity> Tabs { get; set; } = new List<SessionTabEntity>();
}

public sealed class SessionTabEntity
{
    public string Id { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
    public string WorkspaceId { get; set; } = string.Empty;
    public string? TabGroupId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsPinned { get; set; }
    public bool IsActive { get; set; }

    public SessionEntity? Session { get; set; }
    public WorkspaceEntity? Workspace { get; set; }
    public TabGroupEntity? TabGroup { get; set; }
}

public sealed class BookmarkFolderEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public ProfileEntity? Profile { get; set; }
    public BookmarkFolderEntity? Parent { get; set; }
    public ICollection<BookmarkFolderEntity> Children { get; set; } = new List<BookmarkFolderEntity>();
    public ICollection<BookmarkEntity> Bookmarks { get; set; } = new List<BookmarkEntity>();
}

public sealed class BookmarkEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string? FolderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public string CreatedUtc { get; set; } = string.Empty;

    public ProfileEntity? Profile { get; set; }
    public BookmarkFolderEntity? Folder { get; set; }
}

public sealed class HistoryEntryEntity
{
    public long Id { get; set; }
    public string ProfileId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string VisitedUtc { get; set; } = string.Empty;
    public int VisitCount { get; set; } = 1;

    public ProfileEntity? Profile { get; set; }
}

public sealed class DownloadEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string TargetPath { get; set; } = string.Empty;
    public long? TotalBytes { get; set; }
    public long ReceivedBytes { get; set; }
    public string State { get; set; } = string.Empty;
    public string StartedUtc { get; set; } = string.Empty;
    public string? CompletedUtc { get; set; }

    public ProfileEntity? Profile { get; set; }
}

public sealed class PermissionEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProfileId { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string PermissionKind { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string UpdatedUtc { get; set; } = string.Empty;

    public ProfileEntity? Profile { get; set; }
}

public sealed class SettingEntity
{
    public string ScopeKey { get; set; } = string.Empty;
    public string SettingKey { get; set; } = string.Empty;
    public string ValueJson { get; set; } = string.Empty;
    public string UpdatedUtc { get; set; } = string.Empty;
}

public sealed class FeatureFlagEntity
{
    public string FeatureId { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public string EditionMin { get; set; } = "Free";
    public string? ConfigJson { get; set; }
    public string UpdatedUtc { get; set; } = string.Empty;
}

public sealed class AuditLogEntity
{
    public long Id { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string? DetailJson { get; set; }
    public string CreatedUtc { get; set; } = string.Empty;
}

public sealed class AdminAuthEntity
{
    public int Id { get; set; } = 1;
    public string TotpSecretDpapi { get; set; } = string.Empty;
    public string Issuer { get; set; } = "LightbringerBrowser";
    public string AccountName { get; set; } = "admin";
    public int FailedAttempts { get; set; }
    public string? LockoutUntilUtc { get; set; }
    public string CreatedUtc { get; set; } = string.Empty;
    public string UpdatedUtc { get; set; } = string.Empty;
}

public sealed class AdminRecoveryCodeEntity
{
    public long Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public string? UsedUtc { get; set; }
}

public sealed class DailyTaskEntity
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PointsLabel { get; set; } = "+10 LBG";
    public string Platform { get; set; } = "General";
    public string? TargetUrl { get; set; }
    public string RefreshDate { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int SortOrder { get; set; }
    public string UpdatedUtc { get; set; } = string.Empty;
}

public sealed class AdminAnnouncementEntity
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string VersionTag { get; set; } = "1.0.0";
    public string? LinkUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public string CreatedUtc { get; set; } = string.Empty;
}
