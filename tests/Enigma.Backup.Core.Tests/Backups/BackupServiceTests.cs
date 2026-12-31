using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Backups;

public sealed class BackupServiceTests
{
    private static readonly DateTimeOffset RunTime = new(2026, 7, 31, 23, 45, 6, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RunAsync_NamesTheArchiveAfterTheProfileAndTheRunTime()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst"), result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task RunAsync_SanitizesAProfileNameThatIsNoUseAsAFileName()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp, profileName: "Home: photos/2026");

        Assert.Equal(temp.Resolve("out/Home_ photos_2026_2026-07-31_234506.tar.zst"), result.OutputPath);
    }

    [Fact]
    public async Task RunAsync_TwiceWithinTheSameSecond_DoesNotOverwriteTheFirstArchive()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult first = await RunAsync(temp);
        BackupResult second = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst"), first.OutputPath);
        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506_2.tar.zst"), second.OutputPath);
        Assert.True(File.Exists(first.OutputPath));
    }

    [Fact]
    public async Task RunAsync_SeveralAtOnceUnderOneName_LeavesEveryoneTheirOwnArchive()
    {
        const int Runs = 4;

        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        using MeetingClock clock = new(RunTime, Runs);

        BackupResult[] results = await Task.WhenAll(Enumerable.Range(0, Runs).Select(_ => Task.Run(
            () => Pipeline.Backup(clock).RunAsync(Profile(temp), password: null, Strict(), progress: null, Token),
            Token)));

        Assert.Equal(Runs, results.Select(static result => result.OutputPath).Distinct().Count());
        Assert.Equal(Runs * 2, Directory.GetFiles(temp.Resolve("out")).Length);

        foreach (BackupResult result in results)
        {
            Assert.Equal(result.Sha256, Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(result.OutputPath, Token))));
        }
    }

    [Fact]
    public async Task RunAsync_GivesTheArchiveItsNameOnlyWhenItIsFinished()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string archive = temp.Resolve("out/Documents_2026-07-31_234506.tar.zst");
        List<(BackupPhase Phase, string Files)> seen = [];
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase != BackupPhase.Scanning)
            {
                seen.Add((report.Phase, string.Join(' ', Directory.GetFiles(temp.Resolve("out")).Order(StringComparer.Ordinal))));
            }
        });

        await RunAsync(temp, progress: progress);

        Assert.Equal(
            [
                (BackupPhase.Archiving, archive + ".partial"),
                (BackupPhase.Finishing, archive + ".partial"),
                (BackupPhase.Completed, $"{archive} {archive}.sha256"),
            ],
            seen.Distinct());
    }

    [Fact]
    public async Task RunAsync_LetsOnlyTheOwnerReadTheArchive_FromItsFirstByteOn()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows gives a file the access rules of its folder.");

        // The skip above is no guard to the compiler.
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        HashSet<UnixFileMode> seen = [];
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase is BackupPhase.Archiving or BackupPhase.Finishing && !OperatingSystem.IsWindows())
            {
                seen.Add(File.GetUnixFileMode(Assert.Single(Directory.GetFiles(temp.Resolve("out")))));
            }
        });

        BackupResult result = await RunAsync(temp, progress: progress);

        seen.Add(File.GetUnixFileMode(result.OutputPath));
        Assert.Equal([UnixFileMode.UserRead | UnixFileMode.UserWrite], seen);
    }

    [Fact]
    public async Task RunAsync_LeavesAnotherRunsUnfinishedArchiveAlone()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string unfinished = temp.WriteFile("out/Documents_2026-07-31_234506.tar.zst.partial", "of a run that is not done, or never will be");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506_2.tar.zst"), result.OutputPath);
        Assert.Equal("of a run that is not done, or never will be", await File.ReadAllTextAsync(unfinished, Token));
    }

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
    public async Task RunAsync_WritesASidecarThatSha256sumCanCheck()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp);

        string expected = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(result.OutputPath, Token)));
        string sidecar = await File.ReadAllTextAsync(result.SidecarPath, Token);

        Assert.Equal(result.OutputPath + ".sha256", result.SidecarPath);
        Assert.Equal(expected, result.Sha256);
        Assert.Equal($"{expected}  {Path.GetFileName(result.OutputPath)}\n", sidecar);
    }

    [Fact]
    public async Task RunAsync_ReportsWhatItArchived()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        temp.WriteFile("source/nested/b.txt", "world!");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(2, result.FileCount);
        Assert.Equal(2, result.DirectoryCount);
        Assert.Equal(11, result.BytesProcessed);
        Assert.Equal(new FileInfo(result.OutputPath).Length, result.ArchiveBytes);
        Assert.Empty(result.Skipped);
        Assert.Empty(result.Warnings);
        Assert.Empty(result.ScanWarnings);
    }

    [Fact]
    public async Task RunAsync_CarriesTheScansWarningsIntoTheSummary()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp, extraInputs: [temp.Resolve("source/a.txt")]);

        ScanWarning warning = Assert.Single(result.ScanWarnings);
        Assert.Equal(ScanWarningKind.NestedInputMerged, warning.Kind);
    }

    [Fact]
    public async Task RunAsync_ReportsProgressThroughEveryPhase()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        temp.WriteFile("source/b.txt", "world");

        List<BackupProgress> reports = [];
        await RunAsync(temp, progress: new SynchronousProgress<BackupProgress>(reports.Add));

        Assert.Equal(BackupPhase.Scanning, reports[0].Phase);
        Assert.Equal(0, reports[0].FileCount);
        Assert.Equal(BackupPhase.Completed, reports[^1].Phase);
        Assert.Equal(1.0, reports[^1].Fraction, precision: 10);
        Assert.Equal(2, reports[^1].FilesProcessed);

        BackupProgress firstFile = reports.First(report => report.Phase == BackupPhase.Archiving);
        Assert.Equal(temp.Resolve("source/a.txt"), firstFile.CurrentPath);
        Assert.Equal(2, firstFile.FileCount);
        Assert.Equal(10, firstFile.TotalBytes);
    }

    [Fact]
    public async Task RunAsync_ReportsProgressWhileASingleLargeFileIsBeingWritten()
    {
        using TempDirectory temp = new();
        Directory.CreateDirectory(temp.Resolve("source"));
        await File.WriteAllBytesAsync(temp.Resolve("source/big.bin"), new byte[4 * 1024 * 1024], Token);

        List<BackupProgress> reports = [];
        await RunAsync(temp, progress: new SynchronousProgress<BackupProgress>(reports.Add));

        // One report per megabyte of content, so the bar moves inside a single big file instead of
        // jumping from 0 to 100 when it finishes.
        List<BackupProgress> during = reports
            .Where(report => report.Phase == BackupPhase.Archiving && report.FilesProcessed == 0 && report.BytesProcessed > 0)
            .ToList();

        Assert.True(during.Count >= 3, $"expected several mid-file reports, got {during.Count}");
        Assert.Equal(during.OrderBy(report => report.BytesProcessed).Select(report => report.BytesProcessed), during.Select(report => report.BytesProcessed));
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

    [Fact]
    public async Task RunAsync_WhenAFoldersModeCannotBeRead_ArchivesItAndWarns()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no mode to read.");
        }

        using TempDirectory temp = new();
        temp.WriteFile("source/a/first.txt", "hello");
        string vanishing = temp.CreateDirectory("source/b");
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase == BackupPhase.Archiving && Directory.Exists(vanishing))
            {
                Directory.Delete(vanishing);
            }
        });

        BackupResult result = await RunAsync(temp, progress: progress);

        BackupWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(BackupWarningKind.ModeUnreadable, warning.Kind);
        Assert.Equal(vanishing, warning.Path);
        Assert.Equal(3, result.DirectoryCount);
    }

    [Fact]
    public async Task RunAsync_WhenAnErrorIsAborted_ThrowsAndLeavesNothingBehind()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string denied = temp.WriteFile("source/denied.txt", "secret");
        if (!AccessDenial.TryDeny(denied))
        {
            Assert.Skip("This user can read the file regardless of its mode, so access cannot be denied.");
        }

        ScriptedErrorHandler handler = new(BackupErrorDecision.Abort());

        BackupAbortedException exception = await Assert.ThrowsAsync<BackupAbortedException>(() =>
            Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, handler, progress: null, Token));

        Assert.Equal(BackupErrorKind.AccessDenied, Assert.Single(handler.Errors).Kind);
        Assert.Equal(denied, exception.Error?.Path);
        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    [Fact]
    public async Task RunAsync_WhenAnErrorIsSkipped_FinishesWithoutTheEntryAndListsIt()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string denied = temp.WriteFile("source/denied.txt", "secret");
        if (!AccessDenial.TryDeny(denied))
        {
            Assert.Skip("This user can read the file regardless of its mode, so access cannot be denied.");
        }

        ScriptedErrorHandler handler = new(BackupErrorDecision.Skip());

        BackupResult result = await Pipeline.Backup(Clock())
            .RunAsync(Profile(temp), password: null, handler, progress: null, Token);

        Assert.Equal(1, result.FileCount);
        SkippedEntry skipped = Assert.Single(result.Skipped);
        Assert.Equal(denied, skipped.Path);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task RunAsync_WhenAnErrorIsRetried_ArchivesTheEntryOnTheSecondAttempt()
    {
        using TempDirectory temp = new();
        string denied = temp.WriteFile("source/denied.txt", "secret");
        if (!AccessDenial.TryDeny(denied))
        {
            Assert.Skip("This user can read the file regardless of its mode, so access cannot be denied.");
        }

        // The user fixes what went wrong and clicks Retry, which is exactly what the handler does here.
        ScriptedErrorHandler handler = new(BackupErrorDecision.Skip(), BackupErrorDecision.Retry())
        {
            BeforeAnswering = error => AccessDenial.Restore(error.Path),
        };

        BackupResult result = await Pipeline.Backup(Clock())
            .RunAsync(Profile(temp), password: null, handler, progress: null, Token);

        Assert.Single(handler.Errors);
        Assert.Equal(1, result.FileCount);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public async Task RunAsync_AppliesAnApplyToAllAnswerAcrossTheScanAndTheWrite()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string denied = temp.WriteFile("source/denied.txt", "secret");
        if (!AccessDenial.TryDeny(denied))
        {
            Assert.Skip("This user can read the file regardless of its mode, so access cannot be denied.");
        }

        // A missing input fails during the scan, the unreadable file during the write: one policy spans
        // both, so "apply to all" is asked exactly once for the whole run.
        ScriptedErrorHandler handler = new(BackupErrorDecision.Abort(), BackupErrorDecision.Skip(applyToAll: true));
        BackupProfile profile = Profile(temp, extraInputs: [temp.Resolve("gone")]);

        BackupResult result = await Pipeline.Backup(Clock())
            .RunAsync(profile, password: null, handler, progress: null, Token);

        Assert.Single(handler.Errors);
        Assert.Equal(2, result.Skipped.Count);
        Assert.Equal(1, result.FileCount);
    }

    [Fact]
    public async Task RunAsync_WhenAFileShrinksMidEntry_PadsItAndWarns()
    {
        using TempDirectory temp = new();
        Directory.CreateDirectory(temp.Resolve("source"));
        string path = temp.Resolve("source/growing.log");
        await File.WriteAllBytesAsync(path, new byte[4 * 1024 * 1024], Token);

        // Truncating the file from inside a mid-file progress report is the deterministic way to make a
        // source change while its entry is being written.
        bool truncated = false;
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (!truncated && report.BytesProcessed > 1024 * 1024)
            {
                truncated = true;
                using FileStream file = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                file.SetLength(1024);
            }
        });

        BackupResult result = await Pipeline.Backup(Clock())
            .RunAsync(Profile(temp), password: null, Strict(), progress, Token);

        BackupWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(BackupWarningKind.SourceShrankWhileReading, warning.Kind);
        Assert.Equal(path, warning.Path);
        Assert.Equal(4 * 1024 * 1024, result.BytesProcessed);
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

    [Fact]
    public async Task RunAsync_WithAnEncryptingProfile_WritesAnEbk1Container()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile profile = Profile(temp);
        profile.Encrypt = true;

        BackupResult result = await Pipeline.Backup(Clock()).RunAsync(profile, "password", Strict(), progress: null, Token);

        // The naming and the bytes have to agree: `.enc` on the end, and the container's marker at the
        // front. Everything the container itself guarantees is covered by the Encryption tests.
        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst.enc"), result.OutputPath);
        Assert.Equal(1, result.FileCount);

        byte[] leading = new byte[4];
        using (FileStream file = File.OpenRead(result.OutputPath))
        {
            Assert.Equal(4, file.ReadAtLeast(leading, 4, throwOnEndOfStream: false));
        }

        Assert.Equal("EBK1"u8.ToArray(), leading);
    }

    [Fact]
    public async Task RunAsync_WithoutAnOutputDirectory_Throws()
    {
        using TempDirectory temp = new();
        BackupProfile profile = Profile(temp);
        profile.OutputDirectory = "   ";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Pipeline.Backup(Clock()).RunAsync(profile, password: null, Strict(), progress: null, Token));
    }

    [Fact]
    public async Task RunAsync_WithoutAProfileOrAHandler_Throws()
    {
        using TempDirectory temp = new();

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Pipeline.Backup(Clock()).RunAsync(null!, password: null, Strict(), progress: null, Token));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, null!, progress: null, Token));
    }

    /// <summary>Writes a file that does not compress, large enough to reach the disk before it is finished.</summary>
    private static string WriteNoise(TempDirectory temp, string relativePath)
    {
        string path = temp.WriteFile(relativePath, string.Empty);
        File.WriteAllBytes(path, RandomNumberGenerator.GetBytes(4 * 1024 * 1024));

        return path;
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

    private static Task<BackupResult> RunAsync(
        TempDirectory temp,
        string profileName = "Documents",
        IProgress<BackupProgress>? progress = null,
        string[]? extraInputs = null) =>
        Pipeline.Backup(Clock()).RunAsync(
            Profile(temp, profileName, extraInputs),
            password: null,
            Strict(),
            progress,
            Token);

    private static BackupProfile Profile(TempDirectory temp, string profileName = "Documents", string[]? extraInputs = null) =>
        Pipeline.Profile(
            profileName,
            temp.Resolve("out"),
            CompressionAlgorithm.Zstd,
            [temp.Resolve("source"), .. extraInputs ?? []]);

    /// <summary>
    /// A clock that holds everyone who asks for the time until all are asking — which a run does in the
    /// moment before it looks for a free name, so all of them look at once.
    /// </summary>
    private sealed class MeetingClock(DateTimeOffset now, int participants) : TimeProvider, IDisposable
    {
        private readonly Barrier _meeting = new(participants);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            _meeting.SignalAndWait(TimeSpan.FromSeconds(10));

            return now;
        }

        public void Dispose() => _meeting.Dispose();
    }

    private static TimeProvider Clock() => new FixedTimeProvider(RunTime);

    private static IBackupErrorHandler Strict() => new ScriptedErrorHandler(BackupErrorDecision.Abort());
}
