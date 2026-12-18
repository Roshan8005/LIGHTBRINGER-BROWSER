using System.IO;
using Lightbringer.Core.Entities;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class LightbringerDbContextTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public LightbringerDbContextTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test.db");
    }

    [Fact]
    public async Task Database_EnablesWalAndForeignKeys_AndSupportsProfileCrud()
    {
        var interceptor = new SqlitePragmaConnectionInterceptor();
        var options = new DbContextOptionsBuilder<LightbringerDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .AddInterceptors(interceptor)
            .Options;

        await using (var db = new LightbringerDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();

            var conn = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync();

            await using var walCmd = conn.CreateCommand();
            walCmd.CommandText = "PRAGMA journal_mode;";
            var journalMode = (string?)await walCmd.ExecuteScalarAsync();
            Assert.Equal("wal", journalMode, ignoreCase: true);

            await using var fkCmd = conn.CreateCommand();
            fkCmd.CommandText = "PRAGMA foreign_keys;";
            var fkEnabled = Convert.ToInt64(await fkCmd.ExecuteScalarAsync());
            Assert.Equal(1L, fkEnabled);

            var now = DateTimeOffset.UtcNow.ToString("O");
            var profile = new ProfileEntity
            {
                Id = "default",
                Name = "Default",
                DataFolder = Path.Combine(_tempDir, "profiles", "default"),
                IsDefault = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            db.Profiles.Add(profile);
            db.Workspaces.Add(new WorkspaceEntity
            {
                Id = "ws-1",
                ProfileId = "default",
                Name = "Main",
                CreatedUtc = now
            });
            await db.SaveChangesAsync();
        }

        await using (var verifyDb = new LightbringerDbContext(options))
        {
            var profile = await verifyDb.Profiles
                .Include(p => p.Workspaces)
                .SingleAsync(p => p.Id == "default");
            Assert.Single(profile.Workspaces);
            Assert.Equal("Main", profile.Workspaces.First().Name);
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            catch (IOException)
            {
                // Ignore transient file locks during test cleanup
            }
        }
    }
}
