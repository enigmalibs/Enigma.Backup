using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.BackupRun;

namespace Enigma.Backup.Core.Tests.Backups;

/// <summary>
/// What a backup that is cancelled, or that cannot write its archive, leaves behind.
/// </summary>
public sealed class StoppedBackupTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RunAsync_CancelledWhileTheDiskIsWaitedFor_LeavesNothingBehind()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        using CancellationTokenSource cancellation = new();
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase == BackupPhase.Finishing)
            {
                cancellation.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, Strict(), progress, cancellation.Token));

        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    [Fact]
    public async Task RunAsync_WhenItFails_LeavesAChecksumFileItDidNotWrite()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string leftover = temp.WriteFile("out/Documents_2026-07-31_234506.tar.zst.sha256", "of an archive that was moved away");
        using CancellationTokenSource cancellation = new();
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase == BackupPhase.Archiving)
            {
                cancellation.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, Strict(), progress, cancellation.Token));

        Assert.Equal([leftover], Directory.GetFiles(temp.Resolve("out")));
        Assert.Equal("of an archive that was moved away", await File.ReadAllTextAsync(leftover, Token));
    }

    [Fact]
    public async Task RunAsync_WhenCancelled_ThrowsAndLeavesNothingBehind()
    {
        using TempDirectory temp = new();
        for (int index = 0; index < 20; index++)
        {
            temp.WriteFile($"source/file-{index:00}.txt", new string('x', 1024));
        }

        using CancellationTokenSource cancellation = new();
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase == BackupPhase.Archiving && report.FilesProcessed == 3)
            {
                cancellation.Cancel();
            }
        });

        BackupProfile profile = Profile(temp);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Pipeline.Backup(Clock()).RunAsync(profile, password: null, Strict(), progress, cancellation.Token));

        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_WhenThePartialArchiveCannotBeDeleted_SaysWhereItIs(bool diskFillsUp)
    {
        using TempDirectory temp = new();
        WriteNoise(temp, "source/a.bin");
        string output = temp.CreateDirectory("out");
        using CancellationTokenSource cancellation = new();
        string? archive = null;

        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (archive is not null || report.Phase != BackupPhase.Archiving)
            {
                return;
            }

            archive = Assert.Single(Directory.GetFiles(output));

            if (!AccessDenial.TryLockFolder(output) || (diskFillsUp && !OpenFile.CanBreak))
            {
                Assert.Skip("This machine cannot keep this user from deleting a file.");
            }

            if (diskFillsUp)
            {
                OpenFile.Break(archive);
            }
            else
            {
                cancellation.Cancel();
            }
        });

        try
        {
            Task<BackupResult> run = Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, Strict(), progress, cancellation.Token);
            Exception exception = diskFillsUp
                ? await Assert.ThrowsAsync<BackupFailedException>(() => run)
                : await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

            Assert.Equal(archive, exception.LeftoverFile);
            Assert.True(File.Exists(archive));
        }
        finally
        {
            AccessDenial.UnlockFolder(output);
        }
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task RunAsync_WhenTheDiskFillsUp_NamesTheArchiveAndNotTheFileInFlight(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string path = WriteNoise(temp, "source/innocent.bin");

        BackupFailedException exception = await FailAsync(
            temp,
            compression,
            report => report.CurrentPath == path ? Assert.Single(Directory.GetFiles(temp.Resolve("out"))) : null);

        Assert.StartsWith($"The archive '{temp.Resolve("out/Documents_2026-07-31_234506")}", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("innocent.bin", exception.Message, StringComparison.Ordinal);
        Assert.NotNull(exception.InnerException);
        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    [Fact]
    public async Task RunAsync_WhenTheOutputFolderCannotBeMade_SaysSo()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        temp.WriteFile("out", "a file where the folder should be");

        BackupFailedException exception = await Assert.ThrowsAsync<BackupFailedException>(() => RunAsync(temp));

        Assert.StartsWith($"The output folder '{temp.Resolve("out")}' could not be created", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>Runs a backup during which one open file stops working, and returns the failure.</summary>
    /// <param name="temp">Where the run reads and writes.</param>
    /// <param name="compression">The archive to write.</param>
    /// <param name="fileToBreak">The open file to break at this point of the run, or null to go on.</param>
    private static async Task<BackupFailedException> FailAsync(
        TempDirectory temp,
        CompressionAlgorithm compression,
        Func<BackupProgress, string?> fileToBreak)
    {
        if (!OpenFile.CanBreak)
        {
            Assert.Skip("A file can only be broken while it is open on Linux.");
        }

        bool broken = false;
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (!broken && fileToBreak(report) is string path)
            {
                broken = true;
                OpenFile.Break(path);
            }
        });

        BackupProfile profile = Profile(temp);
        profile.Compression = compression;

        return await Assert.ThrowsAsync<BackupFailedException>(() =>
            Pipeline.Backup(Clock()).RunAsync(profile, password: null, Strict(), progress, Token));
    }
}
