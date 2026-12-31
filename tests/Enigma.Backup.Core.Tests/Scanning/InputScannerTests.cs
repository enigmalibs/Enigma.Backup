using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Scans;

namespace Enigma.Backup.Core.Tests.Scanning;

/// <summary>
/// What a scan finds, and the names it gives it.
/// </summary>
public sealed class InputScannerTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ScanAsync_WithNoInputs_ReturnsAnEmptyResult()
    {
        ScanResult result = await ScanAsync(new BackupProfile { Name = "empty" });

        Assert.Empty(result.Entries);
        Assert.Empty(result.Warnings);
        Assert.Empty(result.Skipped);
        Assert.Equal(0, result.TotalBytes);
    }

    [Fact]
    public async Task ScanAsync_DirectoryInput_EmitsEveryEntryUnderTheDirectoryNameInWalkOrder()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt", "aaa");
        temp.WriteFile("data/sub/b.txt", "bb");
        temp.CreateDirectory("data/empty");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        Assert.Equal(
            new[] { "data", "data/a.txt", "data/empty", "data/sub", "data/sub/b.txt" },
            ArchivePaths(result));
        Assert.Equal(2, result.FileCount);
        Assert.Equal(3, result.DirectoryCount);
        Assert.Equal(5, result.TotalBytes);
    }

    [Fact]
    public async Task ScanAsync_KeepsEmptyDirectoriesSoTheySurviveARoundTrip()
    {
        using TempDirectory temp = new();
        temp.CreateDirectory("data/nothing/in/here");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        Assert.Equal(new[] { "data", "data/nothing", "data/nothing/in", "data/nothing/in/here" }, ArchivePaths(result));
        Assert.All(result.Entries, entry => Assert.Equal(ScanEntryKind.Directory, entry.Kind));
    }

    [Fact]
    public async Task ScanAsync_FileInput_EmitsASingleEntryNamedAfterTheFile()
    {
        using TempDirectory temp = new();
        string file = temp.WriteFile("notes.txt", "hello");

        ScanResult result = await ScanAsync(Profile(file));

        ScanEntry entry = Assert.Single(result.Entries);
        Assert.Equal(ScanEntryKind.File, entry.Kind);
        Assert.Equal("notes.txt", entry.ArchivePath);
        Assert.Equal(file, entry.SourcePath);
        Assert.Equal(5, entry.Length);
        Assert.Equal(TimeSpan.Zero, entry.LastWriteTime.Offset);
        Assert.InRange(entry.LastWriteTime, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddMinutes(5));
    }

    [Fact]
    public async Task ScanAsync_IncludesHiddenFiles()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/.hidden", "secret");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        Assert.Contains("data/.hidden", ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_ListsTheSameInputTwice_KeepsItOnceAndWarns()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        string root = temp.Resolve("data");

        ScanResult result = await ScanAsync(Profile(root, root + Path.DirectorySeparatorChar));

        Assert.Equal(new[] { "data", "data/a.txt" }, ArchivePaths(result));
        Assert.Equal(ScanWarningKind.DuplicateInput, Assert.Single(result.Warnings).Kind);
    }

    [Fact]
    public async Task ScanAsync_NestedInputListedAfterItsParent_IsMergedIntoIt()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/sub/a.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data"), temp.Resolve("data/sub")));

        Assert.Equal(new[] { "data", "data/sub", "data/sub/a.txt" }, ArchivePaths(result));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.NestedInputMerged, warning.Kind);
        Assert.Equal(temp.Resolve("data/sub"), warning.Path);
    }

    [Fact]
    public async Task ScanAsync_NestedInputListedBeforeItsParent_IsStillMergedIntoIt()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/sub/a.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data/sub"), temp.Resolve("data")));

        Assert.Equal(new[] { "data", "data/sub", "data/sub/a.txt" }, ArchivePaths(result));
        Assert.Equal(ScanWarningKind.NestedInputMerged, Assert.Single(result.Warnings).Kind);
    }

    [Fact]
    public async Task ScanAsync_SiblingPathsWithACommonPrefix_AreNotTreatedAsNested()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        temp.WriteFile("database/b.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data"), temp.Resolve("database")));

        Assert.Empty(result.Warnings);
        Assert.Equal(new[] { "data", "data/a.txt", "database", "database/b.txt" }, ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_TwoInputsSharingATopLevelName_GivesTheSecondANumberedName()
    {
        using TempDirectory temp = new();
        temp.WriteFile("one/photos/a.txt");
        temp.WriteFile("two/photos/b.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("one/photos"), temp.Resolve("two/photos")));

        Assert.Equal(new[] { "photos", "photos/a.txt", "photos_2", "photos_2/b.txt" }, ArchivePaths(result));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.RootNameDisambiguated, warning.Kind);
        Assert.Equal(temp.Resolve("two/photos"), warning.Path);
    }

    [Fact]
    public async Task ScanAsync_ThreeInputsSharingATopLevelName_KeepNumberingUp()
    {
        using TempDirectory temp = new();
        temp.WriteFile("one/photos/a.txt");
        temp.WriteFile("two/photos/b.txt");
        temp.WriteFile("three/photos/c.txt");

        ScanResult result = await ScanAsync(
            Profile(temp.Resolve("one/photos"), temp.Resolve("two/photos"), temp.Resolve("three/photos")));

        Assert.Equal(new[] { "photos", "photos_2", "photos_3" }, ArchivePaths(result).Where(path => !path.Contains('/')).ToArray());
    }

    [Fact]
    public async Task ScanAsync_TwoFileInputsSharingAName_AreNumberedBeforeTheExtension()
    {
        using TempDirectory temp = new();
        temp.WriteFile("one/config.json", "1");
        temp.WriteFile("two/config.json", "2");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("one/config.json"), temp.Resolve("two/config.json")));

        Assert.Equal(new[] { "config.json", "config_2.json" }, ArchivePaths(result));
    }

    [Fact]
    public async Task ScanAsync_TopLevelNameThatWindowsCouldNotRestore_IsMadePortableAndWarnedAbout()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The offending characters cannot be used in a Windows directory name.");

        using TempDirectory temp = new();
        temp.WriteFile("re:port/a.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("re:port")));

        Assert.Equal(new[] { "re_port", "re_port/a.txt" }, ArchivePaths(result));
        Assert.Equal(ScanWarningKind.RootNameSanitized, Assert.Single(result.Warnings).Kind);
    }

    [Theory]
    [InlineData("a:b.txt")]
    [InlineData(@"a\b.txt")]
    [InlineData("a\nb.txt")]
    [InlineData("what?.txt")]
    [InlineData("ends with a dot.")]
    [InlineData("ends with a space ")]
    [InlineData("con.txt")]
    public async Task ScanAsync_NameThatWindowsCouldNotRestore_IsKeptAndWarnedAbout(string name)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows cannot hold these names.");

        using TempDirectory temp = new();
        temp.WriteFile("data/fine.txt");
        string file = temp.WriteFile($"data/{name}");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        Assert.Contains($"data/{name}", ArchivePaths(result));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.NameNotPortable, warning.Kind);
        Assert.Equal(file, warning.Path);
        Assert.StartsWith($"'{file}' has a name Windows cannot hold", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ScanAsync_SeveralNamesThatWindowsCouldNotRestore_AreOneWarning()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows cannot hold these names.");

        using TempDirectory temp = new();
        temp.WriteFile("data/12:30/a:b.txt");
        temp.WriteFile("data/12:30/fine.txt");

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(temp.Resolve("data/12:30"), warning.Path);
        Assert.StartsWith("2 files and folders, starting with", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ScanAsync_DirectorySymbolicLink_IsNotFollowedAndIsWarnedAbout()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/real/x.txt");
        CreateDirectoryLinkOrSkip(temp.Resolve("data/link"), temp.Resolve("data/real"));

        ScanResult result = await ScanAsync(Profile(temp.Resolve("data")));

        Assert.Equal(new[] { "data", "data/real", "data/real/x.txt" }, ArchivePaths(result));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.SymbolicLinkSkipped, warning.Kind);
        Assert.Equal(temp.Resolve("data/link"), warning.Path);
    }

    [Fact]
    public async Task ScanAsync_DirectorySymbolicLinkAsAnInput_IsNotFollowedEither()
    {
        using TempDirectory temp = new();
        temp.WriteFile("real/x.txt");
        CreateDirectoryLinkOrSkip(temp.Resolve("link"), temp.Resolve("real"));

        ScanResult result = await ScanAsync(Profile(temp.Resolve("link")));

        Assert.Empty(result.Entries);
        Assert.Equal(ScanWarningKind.SymbolicLinkSkipped, Assert.Single(result.Warnings).Kind);
    }

    [Fact]
    public async Task ScanAsync_HonoursCancellation()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Scanner.ScanAsync(Profile(temp.Resolve("data")), new ScriptedErrorHandler(BackupErrorDecision.Skip()), cancellation.Token));
    }

    [Fact]
    public async Task ScanAsync_RejectsMissingArguments()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => Scanner.ScanAsync(null!, new ScriptedErrorHandler(BackupErrorDecision.Skip()), Token));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Scanner.ScanAsync(new BackupProfile(), null!, Token));
    }

    private static void CreateDirectoryLinkOrSkip(string linkPath, string targetPath)
    {
        try
        {
            Directory.CreateSymbolicLink(linkPath, targetPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            Assert.Skip($"Symbolic links cannot be created here: {exception.Message}");
        }
    }
}
