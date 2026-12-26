using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Errors;

/// <summary>What Skip, Retry and Abort do, wherever in a run they are answered.</summary>
public sealed class ErrorDecisionPolicyTests
{
    private static readonly BackupError Error = new(
        BackupErrorKind.ReadFailed,
        "/docs/a.txt",
        "'/docs/a.txt' could not be read: it is in use.",
        new IOException("it is in use"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AskToRetryAsync_OnRetry_SaysSoAndRecordsNothing()
    {
        ErrorDecisionPolicy policy = new(new ScriptedErrorHandler(BackupErrorDecision.Retry()));
        List<SkippedEntry> skipped = [];

        Assert.True(await policy.AskToRetryAsync(Error, skipped, Token));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task AskToRetryAsync_OnSkip_ListsTheEntryWithItsReason()
    {
        ErrorDecisionPolicy policy = new(new ScriptedErrorHandler(BackupErrorDecision.Skip()));
        List<SkippedEntry> skipped = [];

        Assert.False(await policy.AskToRetryAsync(Error, skipped, Token));
        Assert.Equal(new SkippedEntry("/docs/a.txt", Error.Message), Assert.Single(skipped));
    }

    [Fact]
    public async Task AskToRetryAsync_OnAbort_ThrowsWithTheErrorItStoppedOn()
    {
        ErrorDecisionPolicy policy = new(new ScriptedErrorHandler(BackupErrorDecision.Abort()));
        List<SkippedEntry> skipped = [];

        BackupAbortedException exception = await Assert.ThrowsAsync<BackupAbortedException>(() =>
            policy.AskToRetryAsync(Error, skipped, Token));

        Assert.Same(Error, exception.Error);
        Assert.Same(Error.Cause, exception.InnerException);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task AskToRetryAsync_OnceToldToSkipEverything_ListsEachEntryWithoutAskingAgain()
    {
        ScriptedErrorHandler handler = new(BackupErrorDecision.Abort(), BackupErrorDecision.Skip(applyToAll: true));
        ErrorDecisionPolicy policy = new(handler);
        List<SkippedEntry> skipped = [];

        Assert.False(await policy.AskToRetryAsync(Error, skipped, Token));
        Assert.False(await policy.AskToRetryAsync(Error with { Path = "/docs/b.txt" }, skipped, Token));

        Assert.Single(handler.Errors);
        Assert.Equal(["/docs/a.txt", "/docs/b.txt"], skipped.ConvertAll(static entry => entry.Path));
    }

    [Fact]
    public async Task AskToRetryAsync_NeverRemembersARetry()
    {
        ScriptedErrorHandler handler = new(
            BackupErrorDecision.Skip(),
            new BackupErrorDecision(BackupErrorAction.Retry, ApplyToAll: true));
        ErrorDecisionPolicy policy = new(handler);
        List<SkippedEntry> skipped = [];

        Assert.True(await policy.AskToRetryAsync(Error, skipped, Token));
        Assert.False(await policy.AskToRetryAsync(Error, skipped, Token));

        Assert.Equal(2, handler.Errors.Count);
    }

    [Fact]
    public async Task AskToRetryAsync_WithoutAnErrorOrAList_Throws()
    {
        ErrorDecisionPolicy policy = new(new ScriptedErrorHandler(BackupErrorDecision.Skip()));

        await Assert.ThrowsAsync<ArgumentNullException>(() => policy.AskToRetryAsync(null!, [], Token));
        await Assert.ThrowsAsync<ArgumentNullException>(() => policy.AskToRetryAsync(Error, null!, Token));
    }
}
