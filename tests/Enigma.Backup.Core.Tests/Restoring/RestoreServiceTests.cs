using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Archives;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// What a restore writes, and what it refuses to.
/// </summary>
public sealed class RestoreServiceTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RestoreAsync_CreatesTheDestinationAndEveryParentDirectory()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/nested/deep/a.txt", "hello");
        string archive = await BackupAsync(temp);

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored/not/there/yet"));

        Assert.Equal(RestoreOutcome.Completed, result.Outcome);
        Assert.Equal("hello", await File.ReadAllTextAsync(temp.Resolve("restored/not/there/yet/source/nested/deep/a.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_WritesFilesThatAreNotThereWithoutAsking()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        temp.WriteFile("restored/source/other.txt", "already here");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Abort());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Empty(handler.Conflicts);
        Assert.Equal(1, result.FileCount);
        Assert.Equal("already here", await File.ReadAllTextAsync(temp.Resolve("restored/source/other.txt"), Token));
        Assert.Equal("from the archive", await File.ReadAllTextAsync(temp.Resolve("restored/source/a.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_StripsALeadingSeparatorSoAnAbsoluteEntryLandsInTheDestination()
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("out/hand-made.tar.gz");
        await WriteTarballAsync(archive, (TarEntryType.RegularFile, "/etc/config.conf", "not yours"));

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"));

        // What tar itself does with an absolute member name: drop the leading slash and stay inside the
        // directory that was asked for.
        Assert.Equal(1, result.FileCount);
        Assert.Equal("not yours", await File.ReadAllTextAsync(temp.Resolve("restored/etc/config.conf"), Token));
    }

    [Theory]
    [InlineData("../escaped.txt")]
    [InlineData("source/../../escaped.txt")]
    [InlineData("source/./a.txt")]
    public async Task RestoreAsync_LeavesOutAnEntryThatWouldNotLandInTheDestination(string entryName)
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("out/hand-made.tar.gz");
        await WriteTarballAsync(
            archive,
            (TarEntryType.RegularFile, entryName, "gotcha"),
            (TarEntryType.RegularFile, "source/after.txt", "hello"));

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"));

        SkippedEntry skipped = Assert.Single(result.Skipped);
        Assert.Equal(entryName, skipped.Path);
        Assert.Contains("inside the destination folder", skipped.Reason, StringComparison.Ordinal);
        Assert.False(File.Exists(temp.Resolve("escaped.txt")));
        Assert.Equal(
            [temp.Resolve("restored/source/after.txt")],
            Directory.GetFiles(temp.Resolve("restored"), "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task RestoreAsync_ReportsAnEntryTypeItDoesNotWrite()
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("out/hand-made.tar.gz");
        await WriteTarballAsync(
            archive,
            (TarEntryType.RegularFile, "source/a.txt", "hello"),
            (TarEntryType.SymbolicLink, "source/link.txt", null));

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(1, result.FileCount);
        Assert.Equal("source/link.txt", Assert.Single(result.Skipped).Path);
        Assert.False(File.Exists(temp.Resolve("restored/source/link.txt")));
    }

    [Fact]
    public async Task RestoreAsync_OfAnEncryptedArchive_AsksForThePassword()
    {
        using TempDirectory temp = new();
        string encrypted = temp.Resolve("out/backup.tar.zst.enc");
        Directory.CreateDirectory(temp.Resolve("out"));
        await File.WriteAllBytesAsync(encrypted, [.. "EBK1"u8, 1, 1, 0, 0], Token);

        // The password is demanded from the marker alone, before the header is even parsed — the
        // container tests cover what happens once one is given.
        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(encrypted, temp.Resolve("restored")));

        Assert.Equal(EncryptedArchiveProblem.PasswordRequired, exception.Problem);
    }

    [Fact]
    public async Task RestoreAsync_ReportsProgressThatOnlyMovesForward()
    {
        using TempDirectory temp = new();
        for (int index = 0; index < 5; index++)
        {
            temp.WriteFile($"source/file-{index}.txt", new string('x', 200 * 1024));
        }

        string archive = await BackupAsync(temp);
        List<RestoreProgress> reports = [];

        RestoreResult result = await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            new SynchronousProgress<RestoreProgress>(reports.Add),
            Token);

        Assert.Equal(5, result.FileCount);
        Assert.Equal(5, reports[^1].FilesRestored);
        Assert.All(reports, report => Assert.InRange(report.Fraction, 0, 1));
        Assert.Equal(
            reports.Select(report => report.BytesRestored).OrderBy(bytes => bytes),
            reports.Select(report => report.BytesRestored));
    }

    [Fact]
    public async Task RestoreAsync_WithoutAnArchiveOrADestinationOrAHandler_Throws()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string archive = await BackupAsync(temp);

        await Assert.ThrowsAsync<ArgumentException>(() => RestoreAsync(" ", temp.Resolve("restored")));
        await Assert.ThrowsAsync<ArgumentException>(() => RestoreAsync(archive, " "));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            null!,
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            null!,
            progress: null,
            Token));
    }

    [Fact]
    public async Task RestoreAsync_OfAnArchiveThatIsNotThere_Throws()
    {
        using TempDirectory temp = new();

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            RestoreAsync(temp.Resolve("out/nothing.tar.zst"), temp.Resolve("restored")));
    }

    [Fact]
    public async Task RestoreAsync_RestoresAFileWhoseNameIsAsLongAsTheFileSystemAllows()
    {
        using TempDirectory temp = new();
        string name = new('n', OperatingSystem.IsWindows() ? 100 : 255);
        temp.WriteFile($"source/{name}", "hello");
        string archive = await BackupAsync(temp);

        await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal("hello", await File.ReadAllTextAsync(temp.Resolve($"restored/source/{name}"), Token));
    }
}
