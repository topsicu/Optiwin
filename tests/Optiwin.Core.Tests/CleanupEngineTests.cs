using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;
using Xunit;

namespace Optiwin.Core.Tests;

public class CleanupEngineTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"optiwin-clean-test-{Guid.NewGuid():N}");

    [Fact]
    public async Task ScanAndClean_CalculatesBytesAndSkipsLockedFilesSafely()
    {
        var paths = new AppDataPaths(Path.Combine(_tempRoot, "appdata"));
        var targetDir = Path.Combine(_tempRoot, "junk");
        var subDir = Path.Combine(targetDir, "nested");
        Directory.CreateDirectory(subDir);

        var file1 = Path.Combine(targetDir, "a.tmp");
        var file2 = Path.Combine(subDir, "locked.tmp");
        await File.WriteAllBytesAsync(file1, new byte[1024]);
        await File.WriteAllBytesAsync(file2, new byte[2048]);

        var engine = new CleanupEngine(new AppLogger(paths));
        var target = new CleanupTarget
        {
            Id = "test-junk",
            Name = "Sandboxed Junk",
            Description = "Test target",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths = [targetDir]
        };

        var scan = await engine.ScanAsync([target]);
        Assert.Single(scan);
        Assert.Equal(3072, scan[0].Bytes);
        Assert.Equal(2, scan[0].FileCount);

        // Hold an exclusive lock on file2 to verify graceful skipping
        await using (var lockStream = new FileStream(file2, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var cleanResults = await engine.CleanAsync([target]);
            Assert.Single(cleanResults);
            Assert.Equal(1024, cleanResults[0].FreedBytes);
            Assert.Equal(1, cleanResults[0].DeletedFiles);
            Assert.Equal(1, cleanResults[0].SkippedLockedFiles);
        }

        Assert.False(File.Exists(file1));
        Assert.True(File.Exists(file2));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}
