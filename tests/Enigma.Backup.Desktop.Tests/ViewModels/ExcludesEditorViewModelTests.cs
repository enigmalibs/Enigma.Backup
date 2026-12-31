using System;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The exclude patterns, and the switch that shows them.</summary>
public sealed class ExcludesEditorViewModelTests
{
    [Fact]
    public void Add_TrimsTheTypedPatternAndClearsTheBox()
    {
        ExcludesEditorViewModel excludes = new();
        excludes.NewGlob = "  *.log  ";

        excludes.AddCommand.Execute(null);

        string only = Assert.Single(excludes.Globs);
        Assert.Equal("*.log", only);
        Assert.Equal(string.Empty, excludes.NewGlob);
    }

    [Fact]
    public void Add_IsDisabledWhileTheBoxIsBlank()
    {
        ExcludesEditorViewModel excludes = new();

        Assert.False(excludes.AddCommand.CanExecute(null));

        excludes.NewGlob = "   ";
        Assert.False(excludes.AddCommand.CanExecute(null));

        excludes.NewGlob = "*.log";
        Assert.True(excludes.AddCommand.CanExecute(null));
    }

    [Fact]
    public void Add_DoesNotListTheSamePatternTwice()
    {
        ExcludesEditorViewModel excludes = new();

        excludes.NewGlob = "*.log";
        excludes.AddCommand.Execute(null);
        excludes.NewGlob = "*.log";
        excludes.AddCommand.Execute(null);

        Assert.Single(excludes.Globs);
    }

    [Fact]
    public void ThePatterns_AreHiddenUntilAskedFor_AndShownForAProfileThatHasSome()
    {
        ExcludesEditorViewModel excludes = new();
        Assert.False(excludes.IsShown);

        excludes.LoadFrom(Harness.Profile(excludeGlobs: ["*.tmp"]));
        Assert.True(excludes.IsShown);

        excludes.LoadFrom(Harness.Profile());
        Assert.False(excludes.IsShown);

        excludes.IsShown = true;
        excludes.LoadFrom(new BackupProfile());
        Assert.False(excludes.IsShown);
    }

    [Fact]
    public void TheCard_CountsThePatternsThatApply()
    {
        ExcludesEditorViewModel excludes = new();
        int announced = 0;
        excludes.PropertyChanged += (_, e) => announced += e.PropertyName == nameof(ExcludesEditorViewModel.Description) ? 1 : 0;
        Assert.StartsWith("Leave files and folders out", excludes.Description, StringComparison.Ordinal);

        excludes.NewGlob = "*.log";
        excludes.AddCommand.Execute(null);
        Assert.StartsWith("1 pattern leaves ", excludes.Description, StringComparison.Ordinal);

        excludes.SelectedGlob = "*.log";
        excludes.RemoveCommand.Execute(null);
        Assert.StartsWith("Leave files and folders out", excludes.Description, StringComparison.Ordinal);
        Assert.Equal(2, announced);
    }

    [Fact]
    public void Remove_NeedsASelection()
    {
        ExcludesEditorViewModel excludes = new();
        excludes.NewGlob = "*.log";
        excludes.AddCommand.Execute(null);
        Assert.False(excludes.RemoveCommand.CanExecute(null));

        excludes.SelectedGlob = "*.log";
        Assert.True(excludes.RemoveCommand.CanExecute(null));

        excludes.RemoveCommand.Execute(null);

        Assert.Empty(excludes.Globs);
        Assert.Null(excludes.SelectedGlob);
    }
}
