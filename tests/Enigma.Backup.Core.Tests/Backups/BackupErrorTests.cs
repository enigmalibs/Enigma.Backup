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
/// Files and folders that cannot be read as they should be, and the answers to that.
/// </summary>
public sealed class BackupErrorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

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
}
