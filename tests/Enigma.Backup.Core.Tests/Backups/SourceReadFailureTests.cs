using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Backups;

/// <summary>A file that stops being readable half-way: a bad sector, or a drive that was pulled out.</summary>
public sealed class SourceReadFailureTests
{
    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task Skip_CostsTheRestOfThatFileAndNothingElse(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "before it");
        string failing = Archives.WriteLargeFile(temp, "source/failing.bin");
        temp.WriteFile("source/z.txt", "after it");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());

        BackupResult result = await BackupAsync(temp, errors, compression, failing);
        await Archives.RestoreAsync(result.OutputPath, temp.Resolve("restored"));

        Assert.Equal(BackupErrorKind.ReadFailed, Assert.Single(errors.Errors).Kind);
        SkippedEntry skipped = Assert.Single(result.Skipped);
        Assert.Equal(failing, skipped.Path);
        Assert.Contains("holds a damaged copy", skipped.Reason, StringComparison.Ordinal);
        Assert.Empty(result.Warnings);
        Assert.Equal(2, result.FileCount);
        Assert.Equal("before it", File.ReadAllText(temp.Resolve("restored/source/a.txt")));
        Assert.Equal("after it", File.ReadAllText(temp.Resolve("restored/source/z.txt")));

        byte[] original = File.ReadAllBytes(failing);
        byte[] damaged = File.ReadAllBytes(temp.Resolve("restored/source/failing.bin"));
        int whole = original.AsSpan().CommonPrefixLength(damaged);
        Assert.Equal(original.Length, damaged.Length);
        Assert.InRange(whole, 1024 * 1024, original.Length - 1);
        Assert.True(damaged.AsSpan(whole).IndexOfAnyExcept((byte)0) < 0, "Something other than zeros fills the rest.");
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task Retry_GoesOnWhereItStopped(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string failing = Archives.WriteLargeFile(temp, "source/failing.bin");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort(), BackupErrorDecision.Retry());

        BackupResult result = await BackupAsync(temp, errors, compression, failing);
        await Archives.RestoreAsync(result.OutputPath, temp.Resolve("restored"));

        Assert.Single(errors.Errors);
        Assert.Empty(result.Skipped);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(FileTree.Snapshot(temp.Resolve("source")), FileTree.Snapshot(temp.Resolve("restored/source")));
    }

    [Fact]
    public async Task Retry_AsksAgainWhenTheFileIsStillGone()
    {
        using TempDirectory temp = new();
        string failing = Archives.WriteLargeFile(temp, "source/failing.bin");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip(), BackupErrorDecision.Retry())
        {
            BeforeAnswering = _ => File.Delete(failing),
        };

        BackupResult result = await BackupAsync(temp, errors, CompressionAlgorithm.Zstd, failing);

        Assert.Equal([BackupErrorKind.ReadFailed, BackupErrorKind.MissingInput], errors.Errors.Select(static error => error.Kind));
        Assert.Equal(failing, Assert.Single(result.Skipped).Path);
    }

    [Fact]
    public async Task Retry_OfAFileThatIsShorterNow_PadsItLikeAnyOtherThatShrank()
    {
        using TempDirectory temp = new();
        string failing = Archives.WriteLargeFile(temp, "source/failing.bin");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Retry()) { BeforeAnswering = _ => File.WriteAllText(failing, "short") };

        BackupResult result = await BackupAsync(temp, errors, CompressionAlgorithm.Zstd, failing);

        Assert.Empty(result.Skipped);
        Assert.Equal(BackupWarningKind.SourceShrankWhileReading, Assert.Single(result.Warnings).Kind);
    }

    [Fact]
    public async Task SkipForAll_IsNotAskedAgain()
    {
        using TempDirectory temp = new();
        string first = Archives.WriteLargeFile(temp, "source/first.bin");
        string second = Archives.WriteLargeFile(temp, "source/second.bin");
        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort(), BackupErrorDecision.Skip(applyToAll: true));

        BackupResult result = await BackupAsync(temp, errors, CompressionAlgorithm.Zstd, first, second);

        Assert.Single(errors.Errors);
        Assert.Equal([first, second], result.Skipped.Select(static entry => entry.Path));
        Assert.Equal(0, result.FileCount);
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task Abort_NamesTheFileAndLeavesNothingBehind(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string failing = Archives.WriteLargeFile(temp, "source/failing.bin");

        BackupAbortedException exception = await Assert.ThrowsAsync<BackupAbortedException>(() =>
            BackupAsync(temp, new ScriptedErrorHandler(BackupErrorDecision.Abort()), compression, failing));

        Assert.Contains($"'{failing}' became unreadable", exception.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    /// <summary>Backs up <c>source</c>, and breaks some of its files once more than a megabyte of each has been read.</summary>
    private static Task<BackupResult> BackupAsync(
        TempDirectory temp,
        IBackupErrorHandler errors,
        CompressionAlgorithm compression,
        params string[] failing)
    {
        Assert.SkipUnless(OpenFile.CanBreak, "A file can only be broken while it is open on Linux.");

        string? current = null;
        long startedAt = 0;
        int broken = 0;
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.CurrentPath != current)
            {
                current = report.CurrentPath;
                startedAt = report.BytesProcessed;
            }
            else if (broken < failing.Length && current == failing[broken] && report.BytesProcessed - startedAt > 1024 * 1024)
            {
                OpenFile.Break(failing[broken++]);
            }
        });

        return Pipeline.Backup().RunAsync(
            Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source")),
            password: null,
            errors,
            progress,
            TestContext.Current.CancellationToken);
    }
}
