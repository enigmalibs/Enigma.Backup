using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Scans;

namespace Enigma.Backup.Core.Tests.Scanning;

/// <summary>
/// What a scan leaves out because it was told to, or because it is the backup itself.
/// </summary>
public sealed class InputScannerExclusionTests
{
    [Fact]
    public async Task ScanAsync_ExcludeGlobEndingInDoubleStar_PrunesTheDirectoryItNames()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/src/a.cs");
        temp.WriteFile("data/src/bin/Debug/a.dll");
        temp.WriteFile("data/bin/b.dll");

        BackupProfile profile = Profile(temp.Resolve("data"));
        profile.ExcludeGlobs = ["**/bin/**"];

        ScanResult result = await ScanAsync(profile);

        Assert.Equal(new[] { "data", "data/src", "data/src/a.cs" }, ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_ExcludeGlobIsMatchedRelativeToTheInputItWasFoundUnder()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/app.log");
        temp.WriteFile("data/keep.txt");
        temp.WriteFile("data/sub/other.log");

        BackupProfile profile = Profile(temp.Resolve("data"));
        profile.ExcludeGlobs = ["*.log"];

        ScanResult result = await ScanAsync(profile);

        Assert.DoesNotContain("data/app.log", ArchivePaths(result));
        Assert.Contains("data/keep.txt", ArchivePaths(result));
        Assert.Contains("data/sub/other.log", ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_ExcludeGlobCanMatchEverywhereWithARecursivePrefix()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/app.log");
        temp.WriteFile("data/sub/other.log");
        temp.WriteFile("data/keep.txt");

        BackupProfile profile = Profile(temp.Resolve("data"));
        profile.ExcludeGlobs = ["**/*.log"];

        ScanResult result = await ScanAsync(profile);

        Assert.Equal(new[] { "data", "data/keep.txt", "data/sub" }, ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_BlankExcludeGlobsAreIgnored()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");

        BackupProfile profile = Profile(temp.Resolve("data"));
        profile.ExcludeGlobs = ["", "   "];

        ScanResult result = await ScanAsync(profile);

        Assert.Equal(new[] { "data", "data/a.txt" }, ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_OutputDirectoryInsideAnInput_IsLeftOut()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        temp.WriteFile("data/backups/previous.tar.zst");

        BackupProfile profile = Profile(temp.Resolve("data"));
        profile.OutputDirectory = temp.Resolve("data/backups");

        ScanResult result = await ScanAsync(profile);

        Assert.Equal(new[] { "data", "data/a.txt" }, ArchivePaths(result));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.OutputDirectoryExcluded, warning.Kind);
        Assert.Equal(temp.Resolve("data/backups"), warning.Path);
    }

    [Fact]
    public async Task ScanAsync_InputInsideTheOutputDirectory_IsLeftOut()
    {
        using TempDirectory temp = new();
        temp.WriteFile("out/stuff/a.txt");
        temp.WriteFile("data/b.txt");

        BackupProfile profile = Profile(temp.Resolve("out/stuff"), temp.Resolve("data"));
        profile.OutputDirectory = temp.Resolve("out");

        ScanResult result = await ScanAsync(profile);

        Assert.Equal(new[] { "data", "data/b.txt" }, ArchivePaths(result));
        Assert.Equal(ScanWarningKind.OutputDirectoryExcluded, Assert.Single(result.Warnings).Kind);
    }
}
