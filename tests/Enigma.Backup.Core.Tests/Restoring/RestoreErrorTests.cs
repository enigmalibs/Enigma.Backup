using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>What happens to a restore when the destination does not take one of its files or folders.</summary>
public sealed class RestoreErrorTests
{
    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task ASkippedFolder_CostsWhatIsInItAndNothingElse(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a/first.txt", "first");
        temp.WriteFile("source/b/last.txt", "last");
        string archive = await Archives.BackupAsync(temp, compression);
        string inTheWay = temp.WriteFile("restored/source/a", "a file where a folder has to be");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors);

        // The folder, and then the file that belongs in it.
        Assert.Equal([inTheWay, temp.Resolve("restored/source/a/first.txt")], errors.Errors.Select(static error => error.Path));
        Assert.All(errors.Errors, static error => Assert.Equal(BackupErrorKind.WriteFailed, error.Kind));
        Assert.Equal(errors.Errors.Select(static error => new SkippedEntry(error.Path, error.Message)), result.Skipped);
        Assert.Equal(RestoreOutcome.Completed, result.Outcome);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(4, result.BytesRestored);
        Assert.Equal("last", File.ReadAllText(temp.Resolve("restored/source/b/last.txt")));
        Assert.Equal("a file where a folder has to be", File.ReadAllText(inTheWay));
    }

    [Fact]
    public async Task ARetriedFolder_IsRestoredOnceWhatWasInTheWayIsGone()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a/first.txt", "first");
        string archive = await Archives.BackupAsync(temp);
        temp.WriteFile("restored/source/a", "a file where a folder has to be");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort(), BackupErrorDecision.Retry())
        {
            BeforeAnswering = static error => File.Delete(error.Path),
        };

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors);

        Assert.Single(errors.Errors);
        Assert.Empty(result.Skipped);
        Assert.Equal(FileTree.Snapshot(temp.Resolve("source")), FileTree.Snapshot(temp.Resolve("restored/source")));
    }

    [Fact]
    public async Task AFolderThatTakesNoFiles_IsAskedAboutOnceWithApplyToAll()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/locked/a.txt", "a");
        temp.WriteFile("source/locked/b.txt", "b");
        temp.WriteFile("source/open/c.txt", "c");
        string archive = await Archives.BackupAsync(temp);
        string locked = temp.CreateDirectory("restored/source/locked");
        Assert.SkipUnless(AccessDenial.TryLockFolder(locked), "This machine cannot keep this user from writing into a folder.");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort(), BackupErrorDecision.Skip(applyToAll: true));

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors);

        AccessDenial.UnlockFolder(locked);
        Assert.Single(errors.Errors);
        Assert.Equal(["a.txt", "b.txt"], result.Skipped.Select(static entry => Path.GetFileName(entry.Path)));
        Assert.Empty(Directory.GetFiles(locked));
        Assert.Equal("c", File.ReadAllText(temp.Resolve("restored/source/open/c.txt")));
    }

    [Fact]
    public async Task AnAbort_EndsTheRestoreAndKeepsWhatItHasWritten()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "a");
        temp.WriteFile("source/b/c.txt", "c");
        temp.WriteFile("source/d.txt", "d");
        string archive = await Archives.BackupAsync(temp);
        temp.WriteFile("restored/source/b", "a file where a folder has to be");

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Empty(result.Skipped);
        Assert.Equal(2, result.FileCount);
        Assert.Equal(["a.txt", "b", "d.txt"], FileTree.Snapshot(temp.Resolve("restored/source")).Keys);
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task AFullDiskThatIsRetried_LosesNothingOfTheFile(CompressionAlgorithm compression)
    {
        Assert.SkipUnless(OpenFile.CanBreak, "A file can only be broken while it is open on Linux.");

        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        string archive = await Archives.BackupAsync(temp, compression);
        DiskThatFillsUp disk = new(temp.Resolve("restored/source"));
        ScriptedErrorHandler errors = new(BackupErrorDecision.Retry()) { BeforeAnswering = _ => disk.FreeSomeSpace() };

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors, progress: disk);

        Assert.Single(errors.Errors);
        Assert.Empty(result.Skipped);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(FileTree.Snapshot(temp.Resolve("source")), FileTree.Snapshot(temp.Resolve("restored/source")));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task AFullDiskThatIsSkipped_LeavesNothingOfTheFileAndRestoresTheNext(CompressionAlgorithm compression)
    {
        Assert.SkipUnless(OpenFile.CanBreak, "A file can only be broken while it is open on Linux.");

        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        temp.WriteFile("source/small.txt", "small");
        string archive = await Archives.BackupAsync(temp, compression);
        DiskThatFillsUp disk = new(temp.Resolve("restored/source"));
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors, progress: disk);

        Assert.Equal(temp.Resolve("restored/source/big.bin"), Assert.Single(result.Skipped).Path);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(5, result.BytesRestored);
        Assert.Equal(["small.txt"], FileTree.Snapshot(temp.Resolve("restored/source")).Keys);
    }

    [Fact]
    public async Task ASkippedFileThatCannotBeDeleted_IsListedAsALeftover()
    {
        Assert.SkipUnless(OpenFile.CanBreak, "A file can only be broken while it is open on Linux.");

        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        string archive = await Archives.BackupAsync(temp);
        string folder = temp.CreateDirectory("restored/source");
        DiskThatFillsUp disk = new(folder);
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip())
        {
            BeforeAnswering = _ => Assert.SkipUnless(AccessDenial.TryLockFolder(folder), "This machine cannot keep this user from deleting a file."),
        };

        RestoreResult result = await Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors, progress: disk);

        AccessDenial.UnlockFolder(folder);
        string leftover = Assert.Single(Directory.GetFiles(folder));
        Assert.Equal([temp.Resolve("restored/source/big.bin"), leftover], result.Skipped.Select(static entry => entry.Path));
    }

    [Fact]
    public async Task ADamagedArchive_IsNeverAskedAbout()
    {
        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        string archive = await Archives.BackupAsync(temp);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());

        await Assert.ThrowsAsync<ArchiveFormatException>(() => Archives.RestoreAsync(archive, temp.Resolve("restored"), errors: errors));

        Assert.Empty(errors.Errors);
    }

    /// <summary>Breaks the first file a restore writes into a folder, once part of it is there.</summary>
    /// <param name="folder">The folder the restore writes into.</param>
    private sealed class DiskThatFillsUp(string folder) : IProgress<RestoreProgress>
    {
        private readonly List<Action> _repairs = [];
        private bool _full;

        public void Report(RestoreProgress value)
        {
            if (!_full && value.BytesRestored > 0)
            {
                _full = true;
                _repairs.Add(OpenFile.Break(Assert.Single(Directory.GetFiles(folder))));
            }
        }

        public void FreeSomeSpace() => _repairs.ForEach(static repair => repair());
    }
}
