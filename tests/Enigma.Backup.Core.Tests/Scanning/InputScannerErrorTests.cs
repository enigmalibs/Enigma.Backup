using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Scans;

namespace Enigma.Backup.Core.Tests.Scanning;

/// <summary>
/// Inputs that are missing or cannot be read, and the answers to that.
/// </summary>
public sealed class InputScannerErrorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ScanAsync_MissingInputAnsweredWithSkip_IsRecordedAndTheRestIsScanned()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        ScriptedErrorHandler handler = new(BackupErrorDecision.Skip());

        ScanResult result = await ScanAsync(Profile(temp.Resolve("gone"), temp.Resolve("data")), handler);

        Assert.Equal(new[] { "data", "data/a.txt" }, ArchivePaths(result));
        Assert.Equal(temp.Resolve("gone"), Assert.Single(result.Skipped).Path);
        Assert.Equal(BackupErrorKind.MissingInput, Assert.Single(handler.Errors).Kind);
    }

    [Fact]
    public async Task ScanAsync_MissingInputAnsweredWithAbort_StopsTheRun()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/a.txt");
        ScriptedErrorHandler handler = new(BackupErrorDecision.Abort());

        BackupAbortedException exception = await Assert.ThrowsAsync<BackupAbortedException>(
            () => Scanner.ScanAsync(Profile(temp.Resolve("gone"), temp.Resolve("data")), handler, Token));

        BackupError? error = exception.Error;
        Assert.NotNull(error);
        Assert.Equal(BackupErrorKind.MissingInput, error.Kind);
        Assert.Equal(temp.Resolve("gone"), error.Path);
    }

    [Fact]
    public async Task ScanAsync_MissingInputAnsweredWithRetry_AsksAgain()
    {
        using TempDirectory temp = new();
        ScriptedErrorHandler handler = new(BackupErrorDecision.Skip(), BackupErrorDecision.Retry());

        ScanResult result = await ScanAsync(Profile(temp.Resolve("gone")), handler);

        Assert.Equal(2, handler.Errors.Count);
        Assert.Single(result.Skipped);
    }

    [Fact]
    public async Task ScanAsync_ApplyToAll_AsksOnceAndSkipsEveryFurtherFailure()
    {
        using TempDirectory temp = new();

        // The fallback would abort the run, so reaching it at all fails this test.
        ScriptedErrorHandler handler = new(BackupErrorDecision.Abort(), BackupErrorDecision.Skip(applyToAll: true));

        ScanResult result = await ScanAsync(
            Profile(temp.Resolve("gone-one"), temp.Resolve("gone-two"), temp.Resolve("gone-three")),
            handler);

        Assert.Single(handler.Errors);
        Assert.Equal(3, result.Skipped.Count);
        Assert.Empty(result.Entries);
    }

    [Fact]
    public async Task ScanAsync_ApplyToAllIsNeverHonouredForRetry()
    {
        using TempDirectory temp = new();
        ScriptedErrorHandler handler = new(
            BackupErrorDecision.Skip(),
            new BackupErrorDecision(BackupErrorAction.Retry, ApplyToAll: true));

        ScanResult result = await ScanAsync(Profile(temp.Resolve("gone")), handler);

        // Had "retry, apply to all" stuck, the scan would never have asked a second time — or stopped.
        Assert.Equal(2, handler.Errors.Count);
        Assert.Single(result.Skipped);
    }

    [Fact]
    public async Task ScanAsync_UnreadableDirectoryAnsweredWithSkip_IsRecordedAndTheRestIsScanned()
    {
        using TempDirectory temp = new();
        temp.WriteFile("data/readable/a.txt");
        string locked = temp.CreateDirectory("data/locked");
        temp.WriteFile("data/locked/secret.txt");
        MakeUnreadableOrSkip(locked);

        try
        {
            ScriptedErrorHandler handler = new(BackupErrorDecision.Skip());

            ScanResult result = await ScanAsync(Profile(temp.Resolve("data")), handler);

            Assert.Equal(new[] { "data", "data/locked", "data/readable", "data/readable/a.txt" }, ArchivePaths(result));
            Assert.Equal(locked, Assert.Single(result.Skipped).Path);
            Assert.Equal(BackupErrorKind.AccessDenied, Assert.Single(handler.Errors).Kind);
        }
        finally
        {
            RestoreAccess(locked);
        }
    }

    [Fact]
    public async Task ScanAsync_UnreadableDirectoryAnsweredWithAbort_StopsTheRun()
    {
        using TempDirectory temp = new();
        string locked = temp.CreateDirectory("data/locked");
        MakeUnreadableOrSkip(locked);

        try
        {
            ScriptedErrorHandler handler = new(BackupErrorDecision.Abort());

            BackupAbortedException exception = await Assert.ThrowsAsync<BackupAbortedException>(
                () => Scanner.ScanAsync(Profile(temp.Resolve("data")), handler, Token));

            BackupError? error = exception.Error;
            Assert.NotNull(error);
            Assert.Equal(locked, error.Path);
        }
        finally
        {
            RestoreAccess(locked);
        }
    }

    /// <summary>
    /// Takes every permission off a directory, skipping the test when that does not actually make it
    /// unreadable — which is the case on Windows, and for a privileged user anywhere.
    /// </summary>
    private static void MakeUnreadableOrSkip(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Directory access is governed by ACLs on Windows, not by a file mode.");
            return;
        }

        try
        {
            File.SetUnixFileMode(path, UnixFileMode.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Skip($"Directory permissions cannot be removed here: {exception.Message}");
            return;
        }

        try
        {
            _ = new DirectoryInfo(path).GetFileSystemInfos();
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }

        RestoreAccess(path);
        Assert.Skip("The directory is still readable after removing its permissions (running as a privileged user?).");
    }

    private static void RestoreAccess(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Nothing to restore, or nothing that can be: the temp directory cleanup copes either way.
        }
    }
}
