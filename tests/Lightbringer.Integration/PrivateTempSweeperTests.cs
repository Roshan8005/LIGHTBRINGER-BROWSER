using System.IO;
using Lightbringer.Storage;
using Xunit;

namespace Lightbringer.Integration;

public sealed class PrivateTempSweeperTests : IDisposable
{
    private readonly string _tempRoot;

    public PrivateTempSweeperTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LightbringerSweeperTests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void SweepOrphanedFolders_DeletesAllSubdirectories()
    {
        var orphan1 = Path.Combine(_tempRoot, Guid.NewGuid().ToString("N"));
        var orphan2 = Path.Combine(_tempRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(orphan1);
        Directory.CreateDirectory(orphan2);
        File.WriteAllText(Path.Combine(orphan1, "cookie.tmp"), "data");

        var swept = PrivateTempSweeper.SweepOrphanedFolders(_tempRoot);

        Assert.Equal(2, swept);
        Assert.Empty(Directory.GetDirectories(_tempRoot));
    }

    [Fact]
    public void SweepOrphanedFolders_ReturnsZeroWhenMissing()
    {
        var swept = PrivateTempSweeper.SweepOrphanedFolders(Path.Combine(_tempRoot, "nonexistent"));
        Assert.Equal(0, swept);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}
