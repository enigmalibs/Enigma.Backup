using System.Collections.Generic;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Services;

/// <summary>What closing the run dialog means while a run is going, and once it is over.</summary>
public sealed class ShownRunTests
{
    private readonly List<string> _titles = [];
    private readonly ShownRun _shown;
    private int _closes;

    public ShownRunTests()
    {
        _shown = new ShownRun(run => _titles.Add(run.DialogTitle), () => _closes++);
    }

    [Fact]
    public void WhileTheRunIsGoing_EveryCloseIsUndone()
    {
        RunViewModel run = Show("Backing up");

        Assert.True(_shown.MustReopen());
        Assert.True(_shown.MustReopen());

        // Cancel closes the dialog too, and the run is still stopping behind it.
        run.CancelCommand.Execute(null);

        Assert.True(run.IsCancelling);
        Assert.True(_shown.MustReopen());
    }

    [Fact]
    public void OnceTheRunIsOver_TheDialogStaysClosed()
    {
        RunViewModel run = Show("Backing up");

        run.Finish(RunSummary.FromBackup(Results.Backup()));

        Assert.False(_shown.MustReopen());
        Assert.False(_shown.MustReopen());
    }

    [Fact]
    public void TheDialog_FollowsTheRunFromItsStartToItsOutcome()
    {
        RunViewModel run = Show("Backing up");
        Assert.Equal(["Backing up"], _titles);

        run.Finish(RunSummary.Failed("backup", "the disk is full."));

        Assert.Equal("Something went wrong", _titles[^1]);
    }

    [Fact]
    public void Enter_ClosesOnlyARunThatIsOver()
    {
        RunViewModel run = Show("Backing up");

        run.CloseCommand.Execute(null);
        Assert.Equal(0, _closes);

        run.Finish(RunSummary.FromBackup(Results.Backup()));
        run.CloseCommand.Execute(null);

        Assert.Equal(1, _closes);
    }

    [Fact]
    public void ARunThatIsNoLongerShown_ChangesNothing()
    {
        RunViewModel first = Show("Backing up");
        first.Finish(RunSummary.FromBackup(Results.Backup()));
        Assert.False(_shown.MustReopen());

        RunViewModel second = Show("Restoring");
        int before = _titles.Count;

        first.CloseCommand.Execute(null);
        first.Finish(RunSummary.Failed("backup", "too late."));

        Assert.Equal(before, _titles.Count);
        Assert.Equal(0, _closes);
        Assert.True(second.IsRunning);
        Assert.True(_shown.MustReopen());
    }

    private RunViewModel Show(string title)
    {
        RunViewModel run = new(title, static () => { });
        _shown.Show(run);

        return run;
    }
}
