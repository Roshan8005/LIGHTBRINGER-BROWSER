using Lightbringer.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Entity Framework Core DbContext for Lightbringer Browser's SQLite database.
/// </summary>
public sealed class LightbringerDbContext : DbContext
{
    public LightbringerDbContext(DbContextOptions<LightbringerDbContext> options)
        : base(options)
    {
    }

    public DbSet<ProfileEntity> Profiles => Set<ProfileEntity>();
    public DbSet<WorkspaceEntity> Workspaces => Set<WorkspaceEntity>();
    public DbSet<TabGroupEntity> TabGroups => Set<TabGroupEntity>();
    public DbSet<SessionEntity> Sessions => Set<SessionEntity>();
    public DbSet<SessionTabEntity> SessionTabs => Set<SessionTabEntity>();
    public DbSet<BookmarkFolderEntity> BookmarkFolders => Set<BookmarkFolderEntity>();
    public DbSet<BookmarkEntity> Bookmarks => Set<BookmarkEntity>();
    public DbSet<HistoryEntryEntity> HistoryEntries => Set<HistoryEntryEntity>();
    public DbSet<DownloadEntity> Downloads => Set<DownloadEntity>();
    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
    public DbSet<SettingEntity> Settings => Set<SettingEntity>();
    public DbSet<FeatureFlagEntity> FeatureFlags => Set<FeatureFlagEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();
    public DbSet<AdminAuthEntity> AdminAuth => Set<AdminAuthEntity>();
    public DbSet<AdminRecoveryCodeEntity> AdminRecoveryCodes => Set<AdminRecoveryCodeEntity>();
    public DbSet<DailyTaskEntity> DailyTasks => Set<DailyTaskEntity>();
    public DbSet<AdminAnnouncementEntity> AdminAnnouncements => Set<AdminAnnouncementEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProfileEntity>(e =>
        {
            e.ToTable("profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Icon).HasColumnName("icon").HasDefaultValue("globe").IsRequired();
            e.Property(x => x.AccentColor).HasColumnName("accent_color").HasDefaultValue("#0f2b4c").IsRequired();
            e.Property(x => x.DataFolder).HasColumnName("data_folder").IsRequired();
            e.HasIndex(x => x.DataFolder).IsUnique();
            e.Property(x => x.ProxyUrl).HasColumnName("proxy_url");
            e.Property(x => x.IsDefault).HasColumnName("is_default").HasDefaultValue(false);
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        });

        modelBuilder.Entity<WorkspaceEntity>(e =>
        {
            e.ToTable("workspaces");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.IsArchived).HasColumnName("is_archived").HasDefaultValue(false);
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Workspaces)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TabGroupEntity>(e =>
        {
            e.ToTable("tab_groups");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.WorkspaceId).HasColumnName("workspace_id").IsRequired();
            e.Property(x => x.Title).HasColumnName("title").IsRequired();
            e.Property(x => x.ColorHex).HasColumnName("color_hex").HasDefaultValue("#d97706").IsRequired();
            e.Property(x => x.IsCollapsed).HasColumnName("is_collapsed").HasDefaultValue(false);

            e.HasOne(x => x.Workspace)
                .WithMany(w => w.TabGroups)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SessionEntity>(e =>
        {
            e.ToTable("sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.WindowBounds).HasColumnName("window_bounds");
            e.Property(x => x.SavedUtc).HasColumnName("saved_utc").IsRequired();
            e.Property(x => x.IsCleanExit).HasColumnName("is_clean_exit").HasDefaultValue(false);

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Sessions)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SessionTabEntity>(e =>
        {
            e.ToTable("session_tabs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SessionId).HasColumnName("session_id").IsRequired();
            e.Property(x => x.WorkspaceId).HasColumnName("workspace_id").IsRequired();
            e.Property(x => x.TabGroupId).HasColumnName("tab_group_id");
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.Title).HasColumnName("title").HasDefaultValue("").IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order").IsRequired();
            e.Property(x => x.IsPinned).HasColumnName("is_pinned").HasDefaultValue(false);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(false);

            e.HasOne(x => x.Session)
                .WithMany(s => s.Tabs)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Workspace)
                .WithMany(w => w.SessionTabs)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.TabGroup)
                .WithMany(g => g.SessionTabs)
                .HasForeignKey(x => x.TabGroupId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BookmarkFolderEntity>(e =>
        {
            e.ToTable("bookmark_folders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);

            e.HasOne(x => x.Profile)
                .WithMany(p => p.BookmarkFolders)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Parent)
                .WithMany(p => p.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookmarkEntity>(e =>
        {
            e.ToTable("bookmarks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.FolderId).HasColumnName("folder_id");
            e.Property(x => x.Title).HasColumnName("title").IsRequired();
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Bookmarks)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Folder)
                .WithMany(f => f.Bookmarks)
                .HasForeignKey(x => x.FolderId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HistoryEntryEntity>(e =>
        {
            e.ToTable("history_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.Title).HasColumnName("title").HasDefaultValue("").IsRequired();
            e.Property(x => x.VisitedUtc).HasColumnName("visited_utc").IsRequired();
            e.Property(x => x.VisitCount).HasColumnName("visit_count").HasDefaultValue(1);
            e.HasIndex(x => new { x.ProfileId, x.VisitedUtc }).HasDatabaseName("idx_history_profile_time");

            e.HasOne(x => x.Profile)
                .WithMany(p => p.HistoryEntries)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DownloadEntity>(e =>
        {
            e.ToTable("downloads");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.TargetPath).HasColumnName("target_path").IsRequired();
            e.Property(x => x.TotalBytes).HasColumnName("total_bytes");
            e.Property(x => x.ReceivedBytes).HasColumnName("received_bytes").HasDefaultValue(0L);
            e.Property(x => x.State).HasColumnName("state").IsRequired();
            e.Property(x => x.StartedUtc).HasColumnName("started_utc").IsRequired();
            e.Property(x => x.CompletedUtc).HasColumnName("completed_utc");

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Downloads)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PermissionEntity>(e =>
        {
            e.ToTable("permissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProfileId).HasColumnName("profile_id").IsRequired();
            e.Property(x => x.Origin).HasColumnName("origin").IsRequired();
            e.Property(x => x.PermissionKind).HasColumnName("permission_kind").IsRequired();
            e.Property(x => x.Decision).HasColumnName("decision").IsRequired();
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
            e.HasIndex(x => new { x.ProfileId, x.Origin, x.PermissionKind }).IsUnique();

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Permissions)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SettingEntity>(e =>
        {
            e.ToTable("settings");
            e.HasKey(x => new { x.ScopeKey, x.SettingKey });
            e.Property(x => x.ScopeKey).HasColumnName("scope_key");
            e.Property(x => x.SettingKey).HasColumnName("setting_key");
            e.Property(x => x.ValueJson).HasColumnName("value_json").IsRequired();
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        });

        modelBuilder.Entity<FeatureFlagEntity>(e =>
        {
            e.ToTable("feature_flags");
            e.HasKey(x => x.FeatureId);
            e.Property(x => x.FeatureId).HasColumnName("feature_id");
            e.Property(x => x.Enabled).HasColumnName("enabled").HasDefaultValue(false);
            e.Property(x => x.EditionMin).HasColumnName("edition_min").HasDefaultValue("Free").IsRequired();
            e.Property(x => x.ConfigJson).HasColumnName("config_json");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        });

        modelBuilder.Entity<AuditLogEntity>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Actor).HasColumnName("actor").IsRequired();
            e.Property(x => x.Action).HasColumnName("action").IsRequired();
            e.Property(x => x.Target).HasColumnName("target").IsRequired();
            e.Property(x => x.DetailJson).HasColumnName("detail_json");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
        });

        modelBuilder.Entity<AdminAuthEntity>(e =>
        {
            e.ToTable("admin_auth");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TotpSecretDpapi).HasColumnName("totp_secret_dpapi").IsRequired();
            e.Property(x => x.Issuer).HasColumnName("issuer").HasDefaultValue("LightbringerBrowser").IsRequired();
            e.Property(x => x.AccountName).HasColumnName("account_name").HasDefaultValue("admin").IsRequired();
            e.Property(x => x.FailedAttempts).HasColumnName("failed_attempts").HasDefaultValue(0);
            e.Property(x => x.LockoutUntilUtc).HasColumnName("lockout_until_utc");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        });

        modelBuilder.Entity<AdminRecoveryCodeEntity>(e =>
        {
            e.ToTable("admin_recovery_codes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.CodeHash).HasColumnName("code_hash").IsRequired();
            e.Property(x => x.UsedUtc).HasColumnName("used_utc");
        });

        modelBuilder.Entity<DailyTaskEntity>(e =>
        {
            e.ToTable("daily_tasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title").IsRequired();
            e.Property(x => x.Description).HasColumnName("description").IsRequired();
            e.Property(x => x.PointsLabel).HasColumnName("points_label").IsRequired();
            e.Property(x => x.Platform).HasColumnName("platform").IsRequired();
            e.Property(x => x.TargetUrl).HasColumnName("target_url");
            e.Property(x => x.RefreshDate).HasColumnName("refresh_date").IsRequired();
            e.Property(x => x.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(true);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        });

        modelBuilder.Entity<AdminAnnouncementEntity>(e =>
        {
            e.ToTable("admin_announcements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Title).HasColumnName("title").IsRequired();
            e.Property(x => x.Message).HasColumnName("message").IsRequired();
            e.Property(x => x.VersionTag).HasColumnName("version_tag").IsRequired();
            e.Property(x => x.LinkUrl).HasColumnName("link_url");
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
        });
    }

    public void EnsureAdminSchemaUpgraded()
    {
        Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS admin_auth (
                id INTEGER NOT NULL PRIMARY KEY,
                totp_secret_dpapi TEXT NOT NULL,
                issuer TEXT NOT NULL DEFAULT 'LightbringerBrowser',
                account_name TEXT NOT NULL DEFAULT 'admin',
                failed_attempts INTEGER NOT NULL DEFAULT 0,
                lockout_until_utc TEXT NULL,
                created_utc TEXT NOT NULL,
                updated_utc TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS admin_recovery_codes (
                id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                code_hash TEXT NOT NULL,
                used_utc TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS daily_tasks (
                id TEXT NOT NULL PRIMARY KEY,
                title TEXT NOT NULL,
                description TEXT NOT NULL,
                points_label TEXT NOT NULL,
                platform TEXT NOT NULL,
                target_url TEXT NULL,
                refresh_date TEXT NOT NULL,
                is_enabled INTEGER NOT NULL DEFAULT 1,
                sort_order INTEGER NOT NULL DEFAULT 0,
                updated_utc TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS admin_announcements (
                id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                title TEXT NOT NULL,
                message TEXT NOT NULL,
                version_tag TEXT NOT NULL,
                link_url TEXT NULL,
                is_active INTEGER NOT NULL DEFAULT 1,
                created_utc TEXT NOT NULL
            );
            """);
    }
}
