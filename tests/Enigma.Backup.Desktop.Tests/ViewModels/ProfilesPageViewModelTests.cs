using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The profile bar: what it lists, what it loads, and what it writes.</summary>
public sealed class ProfilesPageViewModelTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Status_SaysNothingIsLoaded_BeforeAnythingIs()
    {
        Harness harness = new();

        Assert.Equal("No profile loaded.", harness.ProfilesPage.ProfileStatus);
    }

    [Fact]
    public async Task Status_MarksUnsavedEdits()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        Assert.Equal("Saved.", harness.ProfilesPage.ProfileStatus);

        harness.ProfileEditor.Encrypt = true;

        Assert.Equal("Unsaved changes.", harness.ProfilesPage.ProfileStatus);
    }

    [Fact]
    public async Task Refresh_ListsEveryProfileInOrderAndOpensOntoTheFirst()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Photos", inputs: ["/pics"]));
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        string[] expected = ["Documents", "Photos"];

        Assert.Equal(expected, harness.ProfilesPage.ProfileNames);
        Assert.Equal("Documents", harness.ProfilesPage.SelectedProfileName);
        Assert.Equal("/docs", Assert.Single(harness.ProfileEditor.Inputs).Path);
        Assert.False(harness.ProfileEditor.IsDirty);
    }

    [Fact]
    public async Task Refresh_LeavesTheEditorEmptyWhenTheStoreIs()
    {
        Harness harness = new();

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.Empty(harness.ProfilesPage.ProfileNames);
        Assert.Null(harness.ProfilesPage.SelectedProfileName);
        Assert.Empty(harness.Dialogs.Messages);
    }

    [Fact]
    public async Task Refresh_LeavesOutAProfileItCannotRead_AndSaysSo()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Broken"));
        harness.Profiles.Unreadable.Add("Broken");

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.DoesNotContain("Broken", harness.ProfilesPage.ProfileNames);
        Assert.Contains("Documents", harness.ProfilesPage.ProfileNames);

        (string _, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);
        Assert.Equal(MessageSeverity.Warning, severity);
        Assert.Contains("Broken", message, System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task SelectingAProfile_ShowsIt()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));
        harness.Profiles.Seed(Harness.Profile("Photos", inputs: ["/pics"], compression: CompressionAlgorithm.Gzip));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.ProfilesPage.SelectedProfileName = "Photos";

        Assert.Equal("/pics", Assert.Single(harness.ProfileEditor.Inputs).Path);
        Assert.Equal(CompressionAlgorithm.Gzip, harness.ProfileEditor.SelectedCompression.Value);
        Assert.False(harness.ProfileEditor.IsDirty);
    }

    [Fact]
    public void RenameDeleteAndExport_NeedAStoredProfile()
    {
        Harness harness = new();

        Assert.False(harness.ProfilesPage.RenameProfileCommand.CanExecute(null));
        Assert.False(harness.ProfilesPage.DeleteProfileCommand.CanExecute(null));
        Assert.False(harness.ProfilesPage.ExportProfileCommand.CanExecute(null));

        Assert.True(harness.ProfilesPage.NewProfileCommand.CanExecute(null));
        Assert.True(harness.ProfilesPage.SaveProfileCommand.CanExecute(null));
        Assert.True(harness.ProfilesPage.SaveProfileAsCommand.CanExecute(null));
        Assert.True(harness.ProfilesPage.ImportProfileCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_AsksForANameWhenThereIsNoProfileYet()
    {
        Harness harness = new();
        harness.FillProfileEditor();
        harness.Dialogs.ProfileNames.Enqueue("Documents");

        await harness.ProfilesPage.SaveProfileCommand.ExecuteAsync(null);

        Assert.True(harness.Profiles.Contains("Documents"));
        Assert.Equal("Documents", harness.ProfilesPage.SelectedProfileName);
        Assert.False(harness.ProfileEditor.IsDirty);
        Assert.Equal("/backups", harness.Profiles.Stored("Documents").OutputDirectory);
    }

    [Fact]
    public async Task Save_WritesNothingWhenTheNamePromptIsCancelled()
    {
        Harness harness = new();
        harness.FillProfileEditor();

        await harness.ProfilesPage.SaveProfileCommand.ExecuteAsync(null);

        Assert.Equal(0, harness.Profiles.Count);
        Assert.True(harness.ProfileEditor.IsDirty);
    }

    [Fact]
    public async Task Save_OverwritesTheSelectedProfileWithoutAsking()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.ProfileEditor.Encrypt = true;
        await harness.ProfilesPage.SaveProfileCommand.ExecuteAsync(null);

        Assert.Empty(harness.Dialogs.ProfileNameRequests);
        Assert.True(harness.Profiles.Stored("Documents").Encrypt);
        Assert.False(harness.ProfileEditor.IsDirty);
    }

    [Fact]
    public async Task SaveAs_TreatsEveryExistingNameAsTaken()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Photos"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.ProfileNames.Enqueue("Documents copy");
        await harness.ProfilesPage.SaveProfileAsCommand.ExecuteAsync(null);

        ProfileNameRequest request = Assert.Single(harness.Dialogs.ProfileNameRequests);
        string[] expected = ["Documents", "Photos"];

        Assert.Equal(expected, request.TakenNames.Order(System.StringComparer.Ordinal));
        Assert.Equal("Documents", request.InitialName);
        Assert.True(harness.Profiles.Contains("Documents copy"));
        Assert.Equal("Documents copy", harness.ProfilesPage.SelectedProfileName);
    }

    [Fact]
    public async Task Rename_LeavesTheProfilesOwnNameAvailable()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Photos"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.ProfileNames.Enqueue("Papers");
        await harness.ProfilesPage.RenameProfileCommand.ExecuteAsync(null);

        ProfileNameRequest request = Assert.Single(harness.Dialogs.ProfileNameRequests);

        Assert.Equal("Photos", Assert.Single(request.TakenNames));
        Assert.False(harness.Profiles.Contains("Documents"));
        Assert.True(harness.Profiles.Contains("Papers"));
        Assert.Equal("Papers", harness.ProfilesPage.SelectedProfileName);
    }

    [Fact]
    public async Task Rename_DoesNothingWhenTheNameIsUnchanged()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.ProfileNames.Enqueue("Documents");
        await harness.ProfilesPage.RenameProfileCommand.ExecuteAsync(null);

        Assert.DoesNotContain(harness.Profiles.Calls, call => call.StartsWith("Rename", System.StringComparison.Ordinal));
    }

    [Fact]
    public async Task Delete_AsksFirstAndKeepsTheProfileWhenTheAnswerIsNo()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        (string _, string _, string confirmLabel) = Assert.Single(harness.Dialogs.ConfirmationRequests);

        Assert.Equal("Delete", confirmLabel);
        Assert.True(harness.Profiles.Contains("Documents"));
        Assert.Equal("Documents", harness.ProfilesPage.SelectedProfileName);
    }

    [Fact]
    public async Task Delete_RemovesTheProfileAndEmptiesTheEditor()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.Confirmations.Enqueue(true);
        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        Assert.False(harness.Profiles.Contains("Documents"));
        Assert.Null(harness.ProfilesPage.SelectedProfileName);
        Assert.Empty(harness.ProfilesPage.ProfileNames);
        Assert.Empty(harness.ProfileEditor.Inputs);
    }

    [Fact]
    public async Task Import_StoresTheProfileAndOpensOntoIt()
    {
        Harness harness = new();
        harness.FilePicker.ProfileImports.Enqueue(Path.Combine("elsewhere", "Photos.json"));
        harness.Profiles.ImportResult = Harness.Profile("Photos", inputs: ["/pics"]);

        await harness.ProfilesPage.ImportProfileCommand.ExecuteAsync(null);

        Assert.True(harness.Profiles.Contains("Photos"));
        Assert.Equal("Photos", harness.ProfilesPage.SelectedProfileName);
        Assert.Equal("/pics", Assert.Single(harness.ProfileEditor.Inputs).Path);
    }

    [Fact]
    public async Task Import_DoesNothingWhenThePickerIsDismissed()
    {
        Harness harness = new();

        await harness.ProfilesPage.ImportProfileCommand.ExecuteAsync(null);

        Assert.Empty(harness.Profiles.Calls);
    }

    [Fact]
    public async Task Export_OffersTheProfilesNameAsTheFileName()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.FilePicker.ProfileExports.Enqueue(Path.Combine("elsewhere", "Documents.json"));
        await harness.ProfilesPage.ExportProfileCommand.ExecuteAsync(null);

        Assert.Equal("Documents.json", Assert.Single(harness.FilePicker.ExportSuggestions));
        Assert.Contains(harness.Profiles.Calls, call => call.StartsWith("Export:Documents", System.StringComparison.Ordinal));
    }

    [Fact]
    public async Task AStoreFailure_IsReportedAndChangesNothing()
    {
        Harness harness = new();
        harness.FillProfileEditor();
        harness.Dialogs.ProfileNames.Enqueue("Documents");
        harness.Profiles.FailNextWrite = new IOException("No space left on device", 28);

        await harness.ProfilesPage.SaveProfileCommand.ExecuteAsync(null);

        (string title, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);

        Assert.Equal("The profile could not be saved", title);
        Assert.Equal("There is no space left on the disk.", message);
        Assert.Equal(MessageSeverity.Error, severity);
        Assert.Equal(0, harness.Profiles.Count);
        Assert.Null(harness.ProfilesPage.SelectedProfileName);
    }

    /// <remarks>
    /// Closing the app is not a failure of the store: whatever it was still doing stops, and nothing is
    /// said to a user who has already left.
    /// </remarks>
    [Fact]
    public async Task ClosingTheApp_StopsEveryCallToTheStore_WithoutAWord()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.ProfileNames.Enqueue("Papers");
        harness.Dialogs.Confirmations.Enqueue(true);
        harness.FilePicker.ProfileImports.Enqueue("/downloads/Photos.json");
        harness.FilePicker.ProfileExports.Enqueue("/exports/Documents.json");
        harness.Profiles.Calls.Clear();
        string status = harness.ProfilesPage.StatusText;

        harness.Lifetime.StopApplication();

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        await harness.ProfilesPage.SaveProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.RenameProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.ExportProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.ImportProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        // Each was asked for with the token, and gave up on it.
        Assert.Equal(
            ["List", "Save:Documents", "Rename:Documents->Papers", "Export:Documents->/exports/Documents.json", "Import:/downloads/Photos.json", "Delete:Documents"],
            harness.Profiles.Calls);
        Assert.True(harness.Profiles.Contains("Documents"));
        Assert.Equal(["Documents"], harness.ProfilesPage.ProfileNames);
        Assert.Equal(status, harness.ProfilesPage.StatusText);
        Assert.Empty(harness.Dialogs.Messages);
    }

    [Fact]
    public async Task NewProfile_ClearsTheSelectionAndTheEditor()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.ProfilesPage.NewProfileCommand.Execute(null);

        Assert.Null(harness.ProfilesPage.SelectedProfileName);
        Assert.Empty(harness.ProfileEditor.Inputs);
        Assert.True(harness.Profiles.Contains("Documents"));
        Assert.Contains("Documents", harness.ProfilesPage.ProfileNames);
    }

    [Fact]
    public void DroppedPaths_LandInTheInputsAndAreCounted()
    {
        Harness harness = new();

        harness.ProfilesPage.AddDroppedInputs(["/a", "/b"]);

        Assert.Equal(2, harness.ProfileEditor.Inputs.Count);
        Assert.Equal("Added 2 inputs.", harness.ProfilesPage.StatusText);

        harness.ProfilesPage.AddDroppedInputs(["/a"]);

        Assert.Equal(2, harness.ProfileEditor.Inputs.Count);
        Assert.Equal("Nothing was added — those paths are already in the profile.", harness.ProfilesPage.StatusText);
    }

    [Fact]
    public async Task AddPattern_AsksForOneAndPutsItInTheInputs()
    {
        Harness harness = new();
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));

        await harness.ProfileEditor.AddPatternCommand.ExecuteAsync(null);

        InputItem only = Assert.Single(harness.ProfileEditor.Inputs);
        Assert.True(only.IsPattern);
        Assert.Equal("/var/log ▸ *.log", only.Display);
    }

    [Fact]
    public async Task AddPattern_AddsNothingWhenThePromptIsCancelled()
    {
        Harness harness = new();

        await harness.ProfileEditor.AddPatternCommand.ExecuteAsync(null);

        Assert.Equal(1, harness.Dialogs.PatternRequests);
        Assert.Empty(harness.ProfileEditor.Inputs);
    }

    [Fact]
    public async Task AddPattern_AddsAPatternTheProfileAlreadyHasOnlyOnce()
    {
        Harness harness = new();
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));
        harness.Dialogs.Patterns.Enqueue(new PatternInput("/var/log", "*.log"));

        await harness.ProfileEditor.AddPatternCommand.ExecuteAsync(null);
        await harness.ProfileEditor.AddPatternCommand.ExecuteAsync(null);

        Assert.Single(harness.ProfileEditor.Inputs);
        Assert.Equal(2, harness.Dialogs.PatternRequests);
    }

    /// <remarks>
    /// The catalog is shared: a profile can leave it through a reload this page did not start. The
    /// selection goes with it, and the editor is left as it was — nothing asked for it to be thrown away.
    /// </remarks>
    [Fact]
    public async Task AProfileThatLeavesTheStore_IsDeselected_AndTheEditorIsKept()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.ProfileEditor.AddInputs(["/more"]);

        await harness.Profiles.DeleteAsync("Documents", Token);
        await harness.Catalog.ReloadAsync(Token);

        Assert.Null(harness.ProfilesPage.SelectedProfileName);
        Assert.Equal(2, harness.ProfileEditor.Inputs.Count);
        Assert.Equal("Not saved as a profile yet.", harness.ProfilesPage.ProfileStatus);
    }
}
