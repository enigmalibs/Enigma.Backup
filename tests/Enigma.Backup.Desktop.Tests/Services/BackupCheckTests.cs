using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Verification;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Services;

/// <summary>
/// Reading an archive back once it is written: only when asked for, and never at the cost of the backup it
/// follows.
/// </summary>
public sealed class BackupCheckTests
{
    [Fact]
    public async Task ItIsOffUntilTheUserTurnsItOn()
    {
        Harness harness = new();

        RunSummary summary = await BackUpAsync(harness);

        Assert.Equal(0, harness.Verifications.Attempts);
        Assert.True(summary.IsSuccess);
        Assert.DoesNotContain("read back", summary.Headline, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AGoodArchive_IsSaidToHaveBeenReadBack()
    {
        Harness harness = CheckingHarness();
        harness.Dialogs.Passwords.Enqueue("s3cret");

        RunSummary summary = await BackUpAsync(harness, encrypt: true);

        Assert.Equal(1, harness.Verifications.Attempts);
        Assert.Equal("s3cret", harness.Verifications.LastPassword);
        Assert.Single(harness.Dialogs.PasswordRequests);
        Assert.True(summary.IsSuccess);
        Assert.EndsWith("It was read back and is intact.", summary.Headline, StringComparison.Ordinal);
        Assert.Contains(summary.Details, detail => detail.Label == "Check took");
    }

    [Fact]
    public async Task AnArchiveThatDoesNotPass_IsAFailure()
    {
        Harness harness = CheckingHarness();
        harness.Verifications.Behaviour = (archive, _, _, _) => Task.FromResult(
            Results.Verification(archive, VerificationOutcome.HashMismatch, "It does not match its checksum."));

        RunSummary summary = await BackUpAsync(harness);

        Assert.True(summary.IsFailure);
        Assert.Equal("The archive was written, but it did not pass its check. It does not match its checksum.", summary.Headline);
        Assert.Contains(summary.Details, detail => detail.Label == "Archive");
    }

    [Fact]
    public async Task ABackupThatLeftSomethingOut_StaysAWarningWhenItsArchiveIsGood()
    {
        Harness harness = CheckingHarness();
        harness.Backups.Behaviour = (_, _, _, _, _) => Task.FromResult(
            Results.Backup(skipped: [new SkippedEntry("/secret", "'/secret' could not be read.")]));

        RunSummary summary = await BackUpAsync(harness);

        Assert.True(summary.IsWarning);
        Assert.Equal("'/secret' could not be read.", Assert.Single(summary.Skipped));
    }

    [Fact]
    public async Task ACancelledCheck_DoesNotTakeTheArchiveWithIt()
    {
        Harness harness = CheckingHarness();
        harness.Verifications.Behaviour = (_, _, _, token) =>
        {
            harness.RunDialog.Last!.CancelCommand.Execute(null);
            token.ThrowIfCancellationRequested();

            return Task.FromResult(Results.Verification());
        };

        RunSummary summary = await BackUpAsync(harness);

        Assert.True(summary.IsWarning);
        Assert.StartsWith("Backed up", summary.Headline, StringComparison.Ordinal);
        Assert.EndsWith("It was not checked: that was cancelled.", summary.Headline, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACheckThatCannotRead_SaysWhyAndIsLogged()
    {
        Harness harness = CheckingHarness();
        IOException problem = new("The disk is gone.");
        harness.Verifications.Behaviour = (_, _, _, _) => throw problem;

        RunSummary summary = await BackUpAsync(harness);

        Assert.True(summary.IsWarning);
        Assert.StartsWith("Backed up", summary.Headline, StringComparison.Ordinal);
        Assert.EndsWith("It was not checked: The disk or folder could not be accessed. The log has the details.", summary.Headline, StringComparison.Ordinal);
        Assert.Same(problem, Assert.Single(harness.CheckLog.Entries).Exception);
    }

    private static Harness CheckingHarness()
    {
        Harness harness = new();
        harness.AppSettings.Stored = new AppSettings { CheckAfterBackup = true };

        return harness;
    }

    private static async Task<RunSummary> BackUpAsync(Harness harness, bool encrypt = false)
    {
        harness.FillEditor(encrypt);
        await harness.BackupPage.BackupCommand.ExecuteAsync(null);

        return Assert.IsType<RunSummary>(harness.RunDialog.LastSummary);
    }
}
