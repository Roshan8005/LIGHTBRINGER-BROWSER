using Microsoft.Data.Sqlite;

namespace Lightbringer.Storage;

/// <summary>
/// Creates timestamped SQLite backups before schema checks/migrations and verifies integrity.
/// </summary>
public static class DatabaseBackupService
{
    public static string? CreatePreMigrationBackup(string databasePath, int maxRetainedBackups = 5)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        if (!File.Exists(databasePath))
        {
            return null;
        }

        var dir = Path.GetDirectoryName(databasePath)!;
        var fileName = Path.GetFileName(databasePath);
        var backupPath = Path.Combine(dir, $"{fileName}.bak-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}");

        using (var source = new SqliteConnection($"Data Source={databasePath}"))
        using (var dest = new SqliteConnection($"Data Source={backupPath}"))
        {
            source.Open();
            dest.Open();
            source.BackupDatabase(dest);
        }

        // Verify integrity of the backup copy
        using (var checkConn = new SqliteConnection($"Data Source={backupPath}"))
        {
            checkConn.Open();
            using var cmd = checkConn.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            var result = (string?)cmd.ExecuteScalar();
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"SQLite backup integrity check failed: {result}");
            }
        }

        SqliteConnection.ClearAllPools();

        // Prune older backups beyond retention limit
        var existingBackups = Directory.GetFiles(dir, $"{fileName}.bak-*")
            .OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)
            .Skip(maxRetainedBackups);
        foreach (var old in existingBackups)
        {
            try
            {
                File.Delete(old);
            }
            catch (IOException)
            {
            }
        }

        return backupPath;
    }
}
