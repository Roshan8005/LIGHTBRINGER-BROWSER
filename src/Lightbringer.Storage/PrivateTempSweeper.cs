namespace Lightbringer.Storage;

/// <summary>
/// Sweeps orphaned private browsing temporary folders on startup and exit.
/// </summary>
public static class PrivateTempSweeper
{
    public static int SweepOrphanedFolders(string privateTempRootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(privateTempRootDirectory);

        if (!Directory.Exists(privateTempRootDirectory))
        {
            return 0;
        }

        var sweptCount = 0;
        foreach (var dir in Directory.EnumerateDirectories(privateTempRootDirectory))
        {
            try
            {
                Directory.Delete(dir, recursive: true);
                sweptCount++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Best-effort cleanup; locked folders from active processes are skipped.
            }
        }

        return sweptCount;
    }
}
