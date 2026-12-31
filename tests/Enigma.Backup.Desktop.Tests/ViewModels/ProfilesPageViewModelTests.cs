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

/// <summary>The Profiles page: what it lists, which form each button opens, and what it writes.</summary>
public sealed class ProfilesPageViewModelTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refresh_ListsEveryProfileInOrderAndSelectsTheFirst()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Photos"), Harness.Profile("Documents"));

        Assert.Equal(["Documents", "Photos"], Names(harness));
        Assert.Equal("Documents", Selected(harness));
    }

    [Fact]
    public async Task Refresh_OfAnEmptyStore_SaysThereIsNoProfile()
    {
        Harness harness = await HarnessAsync();

        Assert.Empty(Names(harness));
        Assert.Null(Selected(harness));
        Assert.Equal("There is no profile yet.", harness.ProfilesPage.Profiles.EmptyMessage);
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

        Assert.Equal(["Documents"], Names(harness));

        (string _, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);
        Assert.Equal(MessageSeverity.Warning, severity);
        Assert.Contains("Broken", message, System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhatWorksOnAProfile_NeedsOneSelected()
    {
        Harness harness = new();

        Assert.True(harness.ProfilesPage.NewProfileCommand.CanExecute(null));
        Assert.True(harness.ProfilesPage.ImportProfileCommand.CanExecute(null));
        AssertNeedsAProfile(harness, expected: false);

        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        AssertNeedsAProfile(harness, expected: true);

        // A search that nothing matches leaves nothing to work on, and Enter in it reaches Edit all the same.
        harness.ProfilesPage.Profiles.SearchText = "xyz";
        AssertNeedsAProfile(harness, expected: false);

        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);
        Assert.Empty(harness.ProfileDialogs.Forms);
    }

    [Fact]
    public async Task New_OpensAnEmptyForm_AndSelectsWhatItSaved()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"));
        harness.ProfileDialogs.Save(static form =>
        {
            Assert.Equal("New profile", form.Title);
            Assert.Equal(string.Empty, form.Name);
            Assert.Empty(form.Editor.Inputs.Items);

            form.Name = "documents";
            Assert.False(form.CanSave);

            form.Name = "Photos";
            form.Editor.Inputs.AddPaths(["/pics"]);
            form.Editor.OutputDirectory = "/backups";
        });

        await harness.ProfilesPage.NewProfileCommand.ExecuteAsync(null);

        Assert.Equal("Photos", Selected(harness));
        Assert.Equal("/pics", Assert.Single(harness.Profiles.Stored("Photos").Inputs));
        Assert.Equal("/backups", harness.Profiles.Stored("Photos").OutputDirectory);
    }

    [Fact]
    public async Task AFormLeftWithoutSaving_ChangesNothing()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"), Harness.Profile("Photos"));
        harness.ProfilesPage.Profiles.Show("Photos");
        harness.Profiles.Calls.Clear();

        await harness.ProfilesPage.NewProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.DuplicateProfileCommand.ExecuteAsync(null);

        Assert.Equal(3, harness.ProfileDialogs.Forms.Count);
        Assert.Empty(harness.Profiles.Calls);
        Assert.Equal("Photos", Selected(harness));
    }

    [Fact]
    public async Task Edit_OpensTheSelectedProfile_AndSavesItUnderItsOwnName()
    {
        Harness harness = await HarnessAsync(
            Harness.Profile("Documents"),
            Harness.Profile("Photos", inputs: ["/pics"], compression: CompressionAlgorithm.Gzip));
        harness.ProfilesPage.Profiles.Show("Photos");
        harness.ProfileDialogs.Save(static form =>
        {
            Assert.Equal("Edit 'Photos'", form.Title);
            Assert.Equal("Photos", form.Name);
            Assert.Equal("/pics", Assert.Single(form.Editor.Inputs.Items).Path);
            Assert.Equal(CompressionAlgorithm.Gzip, form.Editor.SelectedCompression.Value);
            Assert.False(form.IsDirty);
            Assert.True(form.CanSave);

            form.Editor.Encrypt = true;
        });

        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);

        Assert.True(harness.Profiles.Stored("Photos").Encrypt);
        Assert.Equal("Photos", Selected(harness));
        Assert.Equal("With a password, asked for at every run", harness.ProfilesPage.Profiles.Selected?.Encryption);
        Assert.DoesNotContain(harness.Profiles.Calls, static call => call.StartsWith("Rename", System.StringComparison.Ordinal));
    }

    [Fact]
    public async Task Edit_CanRename_ButNotToTheNameOfAnotherProfile()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents", inputs: ["/docs"]), Harness.Profile("Photos"));
        harness.ProfileDialogs.Save(static form =>
        {
            form.Name = "photos";
            Assert.False(form.CanSave);

            form.Name = "Papers";
        });

        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);

        Assert.Equal(["Papers", "Photos"], Names(harness));
        Assert.Equal("Papers", Selected(harness));
        Assert.Equal("/docs", Assert.Single(harness.Profiles.Stored("Papers").Inputs));
    }

    [Fact]
    public async Task Edit_KeepsASearchThatStillShowsTheProfile()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"), Harness.Profile("Photos"));
        harness.ProfilesPage.Profiles.SearchText = "pho";
        harness.ProfileDialogs.Save(static form => form.Editor.Encrypt = true);

        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);

        Assert.Equal("pho", harness.ProfilesPage.Profiles.SearchText);
        Assert.Equal("Photos", Selected(harness));
    }

    [Fact]
    public async Task Duplicate_OpensACopy_UnderANameThatIsFree()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents", inputs: ["/docs"]), Harness.Profile("documents COPY"));
        harness.ProfileDialogs.Save(static form =>
        {
            Assert.Equal("Duplicate 'Documents'", form.Title);
            Assert.Equal("Documents copy 2", form.Name);
            Assert.True(form.CanSave);
        });

        await harness.ProfilesPage.DuplicateProfileCommand.ExecuteAsync(null);

        Assert.Equal(3, harness.Profiles.Count);
        Assert.Equal("/docs", Assert.Single(harness.Profiles.Stored("Documents copy 2").Inputs));
        Assert.Equal("Documents copy 2", Selected(harness));
    }

    [Fact]
    public async Task Duplicate_OfAProfileWithTheLongestName_StartsWithANameThatCanBeSaved()
    {
        Harness harness = await HarnessAsync(Harness.Profile(new string('x', ProfileName.MaxLength)));

        await harness.ProfilesPage.DuplicateProfileCommand.ExecuteAsync(null);

        ProfileFormViewModel form = Assert.Single(harness.ProfileDialogs.Forms);
        Assert.EndsWith("x copy", form.Name, System.StringComparison.Ordinal);
        Assert.True(form.CanSave);
    }

    [Fact]
    public async Task Delete_AsksFirstAndKeepsTheProfileWhenTheAnswerIsNo()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"));

        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        (string _, string _, string confirmLabel) = Assert.Single(harness.Dialogs.ConfirmationRequests);

        Assert.Equal("Delete", confirmLabel);
        Assert.True(harness.Profiles.Contains("Documents"));
        Assert.Equal("Documents", Selected(harness));
    }

    [Fact]
    public async Task Delete_RemovesTheProfileAndSelectsItsNeighbour()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"), Harness.Profile("Music"), Harness.Profile("Photos"));
        harness.ProfilesPage.Profiles.Show("Music");
        harness.Dialogs.Confirmations.Enqueue(true);

        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        Assert.False(harness.Profiles.Contains("Music"));
        Assert.Equal(["Documents", "Photos"], Names(harness));
        Assert.Equal("Photos", Selected(harness));
    }

    [Fact]
    public async Task Import_StoresTheProfileAndSelectsIt()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"));
        harness.ProfilesPage.Profiles.SearchText = "doc";
        harness.FilePicker.ProfileImports.Enqueue(Path.Combine("elsewhere", "Photos.json"));
        harness.Profiles.ImportResult = Harness.Profile("Photos", inputs: ["/pics"]);

        await harness.ProfilesPage.ImportProfileCommand.ExecuteAsync(null);

        Assert.True(harness.Profiles.Contains("Photos"));
        Assert.Equal("Photos", Selected(harness));
        Assert.Equal("/pics", harness.ProfilesPage.Profiles.Selected?.Row);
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
        Harness harness = await HarnessAsync(Harness.Profile("Documents"));
        harness.FilePicker.ProfileExports.Enqueue(Path.Combine("elsewhere", "Documents.json"));

        await harness.ProfilesPage.ExportProfileCommand.ExecuteAsync(null);

        Assert.Equal("Documents.json", Assert.Single(harness.FilePicker.ExportSuggestions));
        Assert.Contains(harness.Profiles.Calls, call => call.StartsWith("Export:Documents", System.StringComparison.Ordinal));
    }

    [Fact]
    public async Task AStoreFailure_IsReported_AndTheFormIsNotFinished()
    {
        Harness harness = await HarnessAsync();
        harness.ProfileDialogs.Save(static form => form.Name = "Documents");
        harness.Profiles.FailNextWrite = new IOException("No space left on device", 28);

        await harness.ProfilesPage.NewProfileCommand.ExecuteAsync(null);

        (string title, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);

        Assert.Equal("The profile could not be saved", title);
        Assert.Equal("There is no space left on the disk.", message);
        Assert.Equal(MessageSeverity.Error, severity);
        Assert.False(Assert.Single(harness.ProfileDialogs.Forms).MayClose);
        Assert.Equal(0, harness.Profiles.Count);
    }

    /// <remarks>
    /// Closing the app is not a failure of the store: whatever it was still doing stops, and nothing is
    /// said to a user who has already left.
    /// </remarks>
    [Fact]
    public async Task ClosingTheApp_StopsEveryCallToTheStore_WithoutAWord()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"));
        harness.ProfileDialogs.Save(static form => form.Name = "Papers");
        harness.ProfileDialogs.Save(static form => form.Name = "Photos");
        harness.Dialogs.Confirmations.Enqueue(true);
        harness.FilePicker.ProfileImports.Enqueue("/downloads/Photos.json");
        harness.FilePicker.ProfileExports.Enqueue("/exports/Documents.json");
        harness.Profiles.Calls.Clear();

        harness.Lifetime.StopApplication();

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.NewProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.ExportProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.ImportProfileCommand.ExecuteAsync(null);
        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        // Each was asked for with the token, and gave up on it.
        Assert.Equal(
            ["List", "Save:Documents", "Save:Photos", "Export:Documents->/exports/Documents.json", "Import:/downloads/Photos.json", "Delete:Documents"],
            harness.Profiles.Calls);
        Assert.Equal(["Documents"], Names(harness));
        Assert.Empty(harness.Dialogs.Messages);
    }

    /// <remarks>
    /// The catalog is shared: a profile can leave it through a reload this page did not start.
    /// </remarks>
    [Fact]
    public async Task AProfileThatLeavesTheStore_LeavesTheList()
    {
        Harness harness = await HarnessAsync(Harness.Profile("Documents"), Harness.Profile("Photos"));

        await harness.Profiles.DeleteAsync("Documents", Token);
        await harness.Catalog.ReloadAsync(Token);

        Assert.Equal(["Photos"], Names(harness));
        Assert.Equal("Photos", Selected(harness));
    }

    private static async Task<Harness> HarnessAsync(params BackupProfile[] profiles)
    {
        Harness harness = new();
        foreach (BackupProfile profile in profiles)
        {
            harness.Profiles.Seed(profile);
        }

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        return harness;
    }

    private static string[] Names(Harness harness) => [.. harness.ProfilesPage.Profiles.Items.Select(static item => item.Name)];

    private static string? Selected(Harness harness) => harness.ProfilesPage.Profiles.Selected?.Name;

    private static void AssertNeedsAProfile(Harness harness, bool expected)
    {
        Assert.Equal(expected, harness.ProfilesPage.EditProfileCommand.CanExecute(null));
        Assert.Equal(expected, harness.ProfilesPage.DuplicateProfileCommand.CanExecute(null));
        Assert.Equal(expected, harness.ProfilesPage.DeleteProfileCommand.CanExecute(null));
        Assert.Equal(expected, harness.ProfilesPage.ExportProfileCommand.CanExecute(null));
    }
}
