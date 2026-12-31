using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The list of files, folders and patterns to back up.</summary>
public sealed class InputsEditorViewModelTests
{
    [Fact]
    public void AddPaths_IgnoresPathsTheListAlreadyLists()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.Equal(1, inputs.AddPaths(["/home/jo/Documents"]));
        Assert.Equal(0, inputs.AddPaths(["/home/jo/Documents"]));

        InputItem only = Assert.Single(inputs.Items);
        Assert.Equal("/home/jo/Documents", only.Path);
        Assert.False(only.IsPattern);
    }

    [Fact]
    public void AddPaths_DropsATrailingSeparator_SoOneFolderIsNotListedTwice()
    {
        InputsEditorViewModel inputs = Inputs();
        string folder = Path.Combine(Path.DirectorySeparatorChar.ToString(), "home", "jo", "Documents");

        inputs.AddPaths([folder + Path.DirectorySeparatorChar]);
        inputs.AddPaths([folder]);

        InputItem only = Assert.Single(inputs.Items);
        Assert.Equal(folder, only.Path);
    }

    [Fact]
    public void AddPaths_ComparesPathsTheWayTheScanDoes()
    {
        InputsEditorViewModel inputs = Inputs();
        bool caseMatters = PathUtilities.Comparison == StringComparison.Ordinal;

        inputs.AddPaths(["/home/jo/Documents", "/home/jo/DOCUMENTS"]);
        inputs.AddPattern("/home/jo", "logs*");
        inputs.AddPattern("/home/JO", "LOGS*");

        Assert.Equal(caseMatters ? 4 : 2, inputs.Items.Count);
    }

    [Fact]
    public void AddPaths_IgnoresBlanks()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.Equal(0, inputs.AddPaths(["", "   "]));
        Assert.Empty(inputs.Items);
    }

    [Fact]
    public void Remove_NeedsASelection()
    {
        InputsEditorViewModel inputs = Inputs();
        inputs.AddPaths(["/a"]);
        Assert.False(inputs.RemoveCommand.CanExecute(null));

        inputs.SelectedItem = inputs.Items[0];
        Assert.True(inputs.RemoveCommand.CanExecute(null));

        inputs.RemoveCommand.Execute(null);

        Assert.Empty(inputs.Items);
        Assert.Null(inputs.SelectedItem);
    }

    [Fact]
    public void Clear_NeedsSomethingToClear()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.False(inputs.ClearCommand.CanExecute(null));

        inputs.AddPaths(["/a", "/b"]);
        Assert.True(inputs.ClearCommand.CanExecute(null));

        inputs.ClearCommand.Execute(null);
        Assert.Empty(inputs.Items);
    }

    [Fact]
    public async Task AddFiles_AddsWhateverThePickerReturned()
    {
        FakeFilePicker picker = new();
        picker.InputFiles.Enqueue(["/a", "/b"]);
        InputsEditorViewModel inputs = new(picker, new FakeDialogService());

        await inputs.AddFilesCommand.ExecuteAsync(null);

        Assert.Equal(2, inputs.Items.Count);
    }

    [Fact]
    public void AddPattern_AddsARowThatReadsAsThePair()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.True(inputs.AddPattern("/var/log", "*.log"));

        InputItem only = Assert.Single(inputs.Items);
        Assert.True(only.IsPattern);
        Assert.Equal("/var/log", only.Path);
        Assert.Equal("*.log", only.Pattern);
        Assert.Equal("/var/log ▸ *.log", only.Display);
        Assert.Contains("*.log", only.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AddPattern_StoresTheGlobWithForwardSeparators()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.True(inputs.AddPattern("/var/log", @"  sub\*.log  "));

        Assert.Equal("sub/*.log", Assert.Single(inputs.Items).Pattern);
    }

    [Fact]
    public void AddPattern_IgnoresAPatternTheListAlreadyLists()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.True(inputs.AddPattern("/var/log", "*.log"));
        Assert.False(inputs.AddPattern("/var/log/", @"*.log"));

        // A different pattern over the same folder is a different rule, so it is a second row.
        Assert.True(inputs.AddPattern("/var/log", "*.txt"));

        Assert.Equal(2, inputs.Items.Count);
    }

    [Fact]
    public void AddPattern_RefusesBlanks()
    {
        InputsEditorViewModel inputs = Inputs();

        Assert.False(inputs.AddPattern("   ", "*.log"));
        Assert.False(inputs.AddPattern("/var/log", "   "));
        Assert.Empty(inputs.Items);
    }

    [Fact]
    public void AFolderCanBeBothAPlainInputAndAPatternsBase()
    {
        InputsEditorViewModel inputs = Inputs();

        inputs.AddPaths(["/var/log"]);
        Assert.True(inputs.AddPattern("/var/log", "*.log"));

        // "All of it" and "the logs in it" are different requests; neither hides the other.
        Assert.Equal(2, inputs.Items.Count);
        Assert.Equal(1, inputs.AddPaths(["/var/log/archive"]));
    }

    [Fact]
    public async Task AddPattern_AsksForOneAndPutsItInTheInputs()
    {
        Harness harness = new();
        InputsEditorViewModel inputs = harness.CreateEditor().Inputs;
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));

        await inputs.AddPatternCommand.ExecuteAsync(null);

        InputItem only = Assert.Single(inputs.Items);
        Assert.True(only.IsPattern);
        Assert.Equal("/var/log ▸ *.log", only.Display);
    }

    [Fact]
    public async Task AddPattern_AddsNothingWhenThePromptIsCancelled()
    {
        Harness harness = new();
        InputsEditorViewModel inputs = harness.CreateEditor().Inputs;

        await inputs.AddPatternCommand.ExecuteAsync(null);

        Assert.Equal(1, harness.Dialogs.PatternRequests);
        Assert.Empty(inputs.Items);
    }

    [Fact]
    public async Task AddPattern_AddsAPatternTheListAlreadyHasOnlyOnce()
    {
        Harness harness = new();
        InputsEditorViewModel inputs = harness.CreateEditor().Inputs;
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));

        await inputs.AddPatternCommand.ExecuteAsync(null);
        await inputs.AddPatternCommand.ExecuteAsync(null);

        Assert.Single(inputs.Items);
        Assert.Equal(2, harness.Dialogs.PatternRequests);
    }

    private static InputsEditorViewModel Inputs() => new(new FakeFilePicker(), new FakeDialogService());
}
