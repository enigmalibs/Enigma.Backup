using System;
using System.Collections.Generic;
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

    /// <summary>A UI thread that has not got round to anything yet.</summary>
    private sealed class QueueingDispatcher : IUiDispatcher
    {
        public List<Action> Posted { get; } = [];

        public void Post(Action action) => Posted.Add(action);

        public Task<T> InvokeAsync<T>(Func<Task<T>> operation) => operation();
    }
}
