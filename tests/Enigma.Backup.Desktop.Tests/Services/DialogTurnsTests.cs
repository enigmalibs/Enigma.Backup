using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.Services;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Services;

/// <summary>One dialog at a time on the question host, whatever asks for them.</summary>
public sealed class DialogTurnsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ADialogAskedForWhileAnotherIsOpen_WaitsUntilItHasClosed()
    {
        DialogTurns turns = new();
        TaskCompletionSource<string> question = new();
        List<string> shown = [];

        Task<string> first = turns.TakeAsync(() => Show(shown, "question", question.Task), NotStopped, Token);
        Task<string> second = turns.TakeAsync(() => Show(shown, "error", Task.FromResult("closed")), NotStopped, Token);

        Assert.Equal(["question"], shown);
        Assert.False(second.IsCompleted);

        question.SetResult("skip");

        Assert.Equal("skip", await first);
        Assert.Equal("closed", await second);
        Assert.Equal(["question", "error"], shown);
    }

    [Fact]
    public async Task ADialogThatFails_GivesItsTurnBack()
    {
        DialogTurns turns = new();

        await Assert.ThrowsAsync<InvalidOperationException>(() => turns.TakeAsync<string>(
            static () => throw new InvalidOperationException("no host"), NotStopped, Token));

        Assert.Equal("next", await turns.TakeAsync(static () => Task.FromResult("next"), NotStopped, Token));
    }

    [Fact]
    public async Task ARunStoppedBeforeItAsks_IsAnsweredWithoutADialog()
    {
        DialogTurns turns = new();

        string answer = await turns.TakeAsync(
            static () => throw new InvalidOperationException("must not be shown"),
            static () => "abort",
            new CancellationToken(canceled: true));

        Assert.Equal("abort", answer);
    }

    [Fact]
    public async Task ARunStoppedWhileItsQuestionWaits_IsAnsweredWithoutADialogAndKeepsNoTurn()
    {
        DialogTurns turns = new();
        TaskCompletionSource<string> open = new();
        using CancellationTokenSource run = new();

        Task<string> first = turns.TakeAsync(() => open.Task, NotStopped, Token);
        Task<string> waiting = turns.TakeAsync(
            static () => throw new InvalidOperationException("must not be shown"),
            static () => "abort",
            run.Token);

        await run.CancelAsync();
        Assert.Equal("abort", await waiting);

        open.SetResult("closed");
        await first;
        Assert.Equal("next", await turns.TakeAsync(static () => Task.FromResult("next"), NotStopped, Token));
    }

    private static Task<string> Show(List<string> shown, string name, Task<string> answer)
    {
        shown.Add(name);

        return answer;
    }

    private static string NotStopped() => throw new InvalidOperationException("This one was not stopped.");
}
