using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>How an operation running off the UI thread shows its progress on it.</summary>
public sealed class RunContextTests
{
    [Fact]
    public void AReport_ReachesTheRunOnlyThroughTheDispatcher()
    {
        QueueingDispatcher dispatcher = new();
        RunViewModel run = new("Backing up", static () => { });
        RunContext context = new(run, dispatcher);

        IProgress<int> progress = context.CreateProgress<int>(static (shown, percent) =>
            shown.Report("Working…", currentItem: null, percent, isIndeterminate: false));
        progress.Report(40);

        Assert.NotEqual(40, run.Percent);

        Assert.Single(dispatcher.Posted)();

        Assert.Equal(40, run.Percent);
        Assert.Equal("Working…", run.Message);
    }

    [Fact]
    public void ManyReports_WhileTheWindowIsBusyWaitAsOneAndShowTheLatest()
    {
        QueueingDispatcher dispatcher = new();
        List<int> shown = [];
        IProgress<int> progress = new RunContext(new RunViewModel("Backing up", static () => { }), dispatcher)
            .CreateProgress<int>((_, report) => shown.Add(report));

        // A backup of small files reports twice for each of them, far faster than a window can show it.
        foreach (int report in Enumerable.Range(1, 10_000))
        {
            progress.Report(report);
        }

        Assert.Single(dispatcher.Posted)();

        Assert.Equal([10_000], shown);
    }

    [Fact]
    public void AReport_AfterTheLastOneWasShownIsShownToo()
    {
        QueueingDispatcher dispatcher = new();
        List<int> shown = [];
        IProgress<int> progress = new RunContext(new RunViewModel("Backing up", static () => { }), dispatcher)
            .CreateProgress<int>((_, report) => shown.Add(report));

        progress.Report(1);
        dispatcher.Posted[0]();
        progress.Report(2);
        progress.Report(3);
        Assert.Equal(2, dispatcher.Posted.Count);
        dispatcher.Posted[1]();

        Assert.Equal([1, 3], shown);
    }

    [Fact]
    public async Task Reports_FromSeveralThreadsNeverLeaveTheLastOneUnshown()
    {
        QueueingDispatcher dispatcher = new();
        int latest = 0;
        IProgress<int> progress = new RunContext(new RunViewModel("Backing up", static () => { }), dispatcher)
            .CreateProgress<int>((_, report) => latest = report);

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(
            () =>
            {
                for (int report = 1; report <= 5_000; report++)
                {
                    progress.Report(-report);
                }
            },
            TestContext.Current.CancellationToken)));

        progress.Report(7);
        Assert.Single(dispatcher.Posted)();

        Assert.Equal(7, latest);
    }

    /// <summary>A UI thread that has not got round to anything yet.</summary>
    private sealed class QueueingDispatcher : IUiDispatcher
    {
        public List<Action> Posted { get; } = [];

        public void Post(Action action) => throw new InvalidOperationException("Progress has to give way to clicks.");

        public void PostWhenIdle(Action action) => Posted.Add(action);

        public Task<T> InvokeAsync<T>(Func<Task<T>> operation) => operation();
    }
}
