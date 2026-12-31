using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Restoring;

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
    public async Task RestoreAsync_WhenAConflictIsSkipped_KeepsTheFileOnDiskAndListsIt()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/a.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Skip());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Equal(0, result.FileCount);
        Assert.Equal(existing, Assert.Single(result.Skipped).Path);
        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsOverwritten_ReplacesTheFile()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/a.txt", "mine, and much longer than the archived one");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Overwrite());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        RestoreConflict conflict = Assert.Single(handler.Conflicts);
        Assert.Equal("source/a.txt", conflict.ArchivePath);
        Assert.Equal(16, conflict.ArchiveLength);
        Assert.True(conflict.ExistingLength > conflict.ArchiveLength);
        Assert.Equal(1, result.FileCount);
        Assert.Equal("from the archive", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsAborted_StopsAndKeepsWhatItHadAlreadyWritten()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "first");
        temp.WriteFile("source/b.txt", "second");
        temp.WriteFile("source/c.txt", "third");
        string archive = await BackupAsync(temp);
        temp.WriteFile("restored/source/b.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Abort());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Equal(1, result.FileCount);
        Assert.True(File.Exists(temp.Resolve("restored/source/a.txt")));
        Assert.False(File.Exists(temp.Resolve("restored/source/c.txt")));
        Assert.Equal("mine", await File.ReadAllTextAsync(temp.Resolve("restored/source/b.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_WithApplyToAll_AsksAboutTheFirstConflictOnly()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        temp.WriteFile("source/b.txt", "from the archive");
        string archive = await BackupAsync(temp);
        temp.WriteFile("restored/source/a.txt", "mine");
        temp.WriteFile("restored/source/b.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Abort(), RestoreConflictDecision.Overwrite(applyToAll: true));
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Single(handler.Conflicts);
        Assert.Equal(2, result.FileCount);
        Assert.Equal("from the archive", await File.ReadAllTextAsync(temp.Resolve("restored/source/b.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_DoesNotWriteAFileOverADirectory()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        temp.CreateDirectory("restored/source/a.txt");

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(0, result.FileCount);
        Assert.Contains("is a directory", Assert.Single(result.Skipped).Reason, StringComparison.Ordinal);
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
    public async Task RestoreAsync_OfSomethingThatIsNotAnArchive_SaysSo()
    {
        using TempDirectory temp = new();
        string notAnArchive = temp.WriteFile("out/notes.txt", "just some text, definitely not an archive");

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(notAnArchive, temp.Resolve("restored")));

        Assert.Contains("not an Enigma Backup archive", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestoreAsync_OfAFileTooSmallToIdentify_SaysSo()
    {
        using TempDirectory temp = new();
        string tiny = temp.WriteFile("out/tiny.bin", "ab");

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(tiny, temp.Resolve("restored")));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task RestoreAsync_OfATruncatedArchive_SaysItIsIncomplete(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        for (int index = 0; index < 40; index++)
        {
            temp.WriteFile($"source/file-{index:00}.txt", new string((char)('a' + (index % 26)), 4096));
        }

        string archive = await BackupAsync(temp, compression);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Contains("damaged or incomplete", exception.Message, StringComparison.Ordinal);
    }

    /// <remarks>
    /// The last bytes of a gzip file are its checksum and its length, and those of a Zstandard frame close it.
    /// Every file is whole by then, but nothing says so any more.
    /// </remarks>
    [Theory]
    [InlineData(CompressionAlgorithm.Zstd, 1)]
    [InlineData(CompressionAlgorithm.Gzip, 1)]
    [InlineData(CompressionAlgorithm.Gzip, 8)]
    [InlineData(CompressionAlgorithm.Gzip, 9)]
    public async Task RestoreAsync_OfAnArchiveThatOnlyLacksItsEnd_SaysItIsIncomplete(CompressionAlgorithm compression, int missing)
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string archive = await BackupAsync(temp, compression);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length - missing);
        }

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Contains("damaged or incomplete", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestoreAsync_OfATarCutShortInsideAWholeGzipStream_LeavesNothingUnderTheFilesName()
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("out/hand-made.tar.gz");
        await WriteTarballAsync(archive, (TarEntryType.RegularFile, "source/a.txt", new string('a', 4096)));
        MemoryStream tar = new();
        await using (GZipStream whole = new(File.OpenRead(archive), CompressionMode.Decompress))
        {
            await whole.CopyToAsync(tar, Token);
        }

        await using (GZipStream cut = new(File.Create(archive), CompressionLevel.Fastest))
        {
            // The headers take 1.5 KiB, so this ends inside the file. The gzip stream itself is flawless.
            await cut.WriteAsync(tar.GetBuffer().AsMemory(0, 3 * 1024), Token);
        }

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Empty(Directory.GetFiles(temp.Resolve("restored"), "*", SearchOption.AllDirectories));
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

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task RestoreAsync_CancelledInTheMiddleOfAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/large.bin", "mine");

        await CancelMidFileAsync(archive, temp.Resolve("restored"));

        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task RestoreAsync_WhenTheDiskFillsUpInTheMiddleOfAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        if (!OpenFile.CanBreak)
        {
            Assert.Skip("A file can only be broken while it is open on Linux.");
        }

        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/big.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/big.bin", "the version on disk");
        string folder = Path.GetDirectoryName(existing)!;
        bool broken = false;

        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (!broken && report.BytesRestored > 0)
            {
                broken = true;
                OpenFile.Break(Assert.Single(Directory.GetFiles(folder), file => file != existing));
            }
        });

        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort());

        RestoreResult result = await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()),
            errors,
            progress,
            Token);

        // An archive that is fine must not be called damaged because the disk is full.
        BackupError error = Assert.Single(errors.Errors);
        Assert.Equal(BackupErrorKind.WriteFailed, error.Kind);
        Assert.Equal(existing, error.Path);
        Assert.DoesNotContain("damaged", error.Message, StringComparison.Ordinal);
        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Equal([existing], Directory.GetFiles(folder));
        Assert.Equal("the version on disk", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_CancelledInTheMiddleOfANewFile_LeavesNothingUnderItsName()
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp);

        await CancelMidFileAsync(archive, temp.Resolve("restored"));

        Assert.Empty(Directory.GetFiles(temp.Resolve("restored"), "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task RestoreAsync_OfAnArchiveCutShortInsideAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/large.bin", "mine");
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(
            archive,
            temp.Resolve("restored"),
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite())));

        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsOverwritten_StampsTheReplacementAndLeavesNothingBeside()
    {
        using TempDirectory temp = new();
        DateTime modified = new(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        string source = temp.WriteFile("source/run.sh", "from the archive");
        File.SetLastWriteTimeUtc(source, modified);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(source, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/run.sh", "mine");

        await RestoreAsync(archive, temp.Resolve("restored"), new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()));

        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
        Assert.Equal(modified, File.GetLastWriteTimeUtc(existing));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(existing));
        }
    }

    [Fact]
    public async Task RestoreAsync_WhileAFileIsBeingWritten_LetsOnlyItsOwnerReadIt()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no such modes.");

            return;
        }

        const UnixFileMode archived = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        File.SetUnixFileMode(temp.Resolve("source/large.bin"), archived);
        string archive = await BackupAsync(temp);
        string folder = temp.CreateDirectory("restored/source");
        UnixFileMode? during = null;

        await CancelMidFileAsync(
            archive,
            temp.Resolve("restored"),
            () => during = new FileInfo(Assert.Single(Directory.GetFiles(folder))).UnixFileMode);
        await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, during);
        Assert.Equal(archived, File.GetUnixFileMode(temp.Resolve("restored/source/large.bin")));
    }

    /// <remarks>
    /// A zip carries no modes, so nothing would widen a file that was made private: it would stay so.
    /// </remarks>
    [Fact]
    public async Task RestoreAsync_OfAZip_GivesAFileTheModeOfAnyNewFile()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no such modes.");

            return;
        }

        using TempDirectory temp = new();
        File.SetUnixFileMode(temp.WriteFile("source/a.txt", "hello"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string archive = await BackupAsync(temp, CompressionAlgorithm.Zip);

        await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(
            File.GetUnixFileMode(temp.WriteFile("new.txt", "new")),
            File.GetUnixFileMode(temp.Resolve("restored/source/a.txt")));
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

    [Fact]
    public async Task RestoreAsync_WhenTheDestinationRefusesAMode_WarnsOnceAndRestoresEverything()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("No mode is refused to this user here.");
        }

        using TempDirectory temp = new();
        temp.CreateDirectory("source/a");
        temp.CreateDirectory("source/b");
        temp.WriteFile("source/c/last.txt", "hello");
        string archive = await BackupAsync(temp);
        string[] foreign = [temp.Resolve("restored/source/a"), temp.Resolve("restored/source/b")];

        // A folder's mode goes on at the very end. By then these two lead to one that belongs to the system,
        // which refuses the mode as a drive that cannot store it would.
        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (report.CurrentPath?.EndsWith("last.txt", StringComparison.Ordinal) == true && report.FilesRestored == 0)
            {
                foreach (string folder in foreign)
                {
                    Directory.Delete(folder);
                    Directory.CreateSymbolicLink(folder, "/proc");
                }
            }
        });

        RestoreResult result = await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress,
            Token);

        RestoreWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(RestoreWarningKind.ModeNotApplied, warning.Kind);
        Assert.Equal(2, warning.Count);
        Assert.Contains(warning.Path, foreign);
        Assert.StartsWith($"The permissions of 2 files and folders, starting with '{warning.Path}',", warning.Message, StringComparison.Ordinal);
        Assert.Equal(1, result.FileCount);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public async Task RestoreAsync_WithNothingRefused_HasNoWarnings()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        RestoreResult result = await RestoreAsync(await BackupAsync(temp), temp.Resolve("restored"));

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public async Task RestoreAsync_WhenTheUnfinishedFileCannotBeDeleted_SaysWhereItIs()
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/big.bin");
        string archive = await BackupAsync(temp);
        string folder = temp.CreateDirectory("restored/source");

        try
        {
            OperationCanceledException exception = await CancelMidFileAsync(archive, temp.Resolve("restored"), () =>
            {
                if (!AccessDenial.TryLockFolder(folder))
                {
                    Assert.Skip("This machine cannot keep this user from deleting a file.");
                }
            });

            Assert.Equal(Assert.Single(Directory.GetFiles(folder)), exception.LeftoverFile);
        }
        finally
        {
            AccessDenial.UnlockFolder(folder);
        }
    }

    private static async Task<string> BackupAsync(TempDirectory temp, CompressionAlgorithm compression = CompressionAlgorithm.Zstd)
    {
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source"));
        BackupResult result = await Pipeline.Backup()
            .RunAsync(profile, password: null, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress: null, Token);

        return result.OutputPath;
    }

    private static Task<RestoreResult> RestoreAsync(string archive, string destination, IRestoreConflictHandler? handler = null) =>
        Pipeline.Restore().RestoreAsync(
            archive,
            destination,
            password: null,
            handler ?? new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

    /// <summary>Writes a file that no compression shrinks and that takes several progress reports to restore.</summary>
    private static void WriteLargeFile(TempDirectory temp, string relativePath)
    {
        byte[] contents = new byte[4 * 1024 * 1024];
        new Random(20261226).NextBytes(contents);
        File.WriteAllBytes(temp.WriteFile(relativePath), contents);
    }

    /// <summary>Restores an archive holding one large file, and cancels once part of it has been written.</summary>
    private static async Task<OperationCanceledException> CancelMidFileAsync(string archive, string destination, Action? beforeCancelling = null)
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token);
        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (report.BytesRestored > 0 && report.FilesRestored == 0 && !cancellation.IsCancellationRequested)
            {
                beforeCancelling?.Invoke();
                cancellation.Cancel();
            }
        });

        return await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Pipeline.Restore().RestoreAsync(
            archive,
            destination,
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress,
            cancellation.Token));
    }

    /// <summary>
    /// Writes a tarball by hand, so a restore can be given the entries a well-behaved backup would
    /// never produce.
    /// </summary>
    private static async Task WriteTarballAsync(string path, params (TarEntryType Type, string Name, string? Content)[] entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using FileStream file = File.Create(path);
        await using (GZipStream gzip = new(file, CompressionLevel.Fastest, leaveOpen: true))
        {
            await using TarWriter tar = new(gzip, TarEntryFormat.Pax, leaveOpen: true);

            foreach ((TarEntryType type, string name, string? content) in entries)
            {
                PaxTarEntry entry = new(type, name);

                if (type == TarEntryType.SymbolicLink)
                {
                    entry.LinkName = "a.txt";
                }
                else if (content is not null)
                {
                    entry.DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
                }

                await tar.WriteEntryAsync(entry, Token);
            }
        }
    }
}
