using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>
/// The Backup page backing up a saved profile: which mode it opens in, what it says the profile backs
/// up, what it hands the core, and how it follows the store.
/// </summary>
public sealed class BackupPageViewModelProfileModeTests
{
    [Fact]
    public async Task ThePage_OpensOnAOneOff_WhenThereIsNoProfile()
    {
        Harness harness = new();

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.False(harness.BackupPage.UseProfile);
        Assert.True(harness.BackupPage.IsSingleMode);
        Assert.False(harness.BackupPage.HasProfiles);
        Assert.Same(harness.BackupEditor, harness.BackupPage.ActiveEditor);
        Assert.True(harness.BackupPage.IsOutputEditable);
    }

    [Fact]
    public async Task ThePage_OpensOnTheFirstProfile_WhenThereAreSome()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Photos", inputs: ["/pics"]));
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.True(harness.BackupPage.UseProfile);
        Assert.Equal("Documents", harness.BackupPage.SelectedProfileName);
        Assert.Same(harness.FromProfileEditor, harness.BackupPage.ActiveEditor);
        Assert.False(harness.BackupPage.IsOutputEditable);
        Assert.Equal("/docs", Assert.Single(harness.FromProfileEditor.Inputs.Items).Path);
    }

    [Fact]
    public async Task AModeTheUserChose_IsKept_WhenTheStoreLoads()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.BackupPage.UseProfile = true;
        harness.BackupPage.IsSingleMode = true;

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.False(harness.BackupPage.UseProfile);
    }

    [Fact]
    public async Task TheSummary_ListsPathsPatternsAndExcludes()
    {
        Harness harness = new();
        BackupProfile profile = Harness.Profile("Documents", inputs: ["/docs", "/notes"], excludeGlobs: ["**/bin/**", "*.tmp"]);
        profile.PatternInputs = [new PatternInput("/var/log", "*.log")];
        harness.Profiles.Seed(profile);

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.Equal("Backs up 3 items, as last saved:", harness.BackupPage.Summary?.Lead);
        Assert.Equal(["/docs", "/notes", "*.log in /var/log"], harness.BackupPage.Summary?.Items);
        Assert.Equal("Leaves out **/bin/**, *.tmp", harness.BackupPage.Summary?.Excludes);
    }

    [Fact]
    public async Task TheSummary_OfAnEmptyProfile_SaysSo_AndBackUpWaits()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Empty", inputs: []));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.Equal("This profile backs up nothing yet.", harness.BackupPage.Summary?.Lead);
        Assert.Equal([], harness.BackupPage.Summary?.Items);
        Assert.Null(harness.BackupPage.Summary?.Excludes);
        Assert.False(harness.BackupPage.BackupCommand.CanExecute(null));
        Assert.Equal("This profile backs up nothing yet — add to it on the Profiles page.", harness.BackupPage.MissingForBackup);
    }

    [Fact]
    public void ProfileMode_WithoutAnyProfile_SaysWhereToMakeOne()
    {
        Harness harness = new();

        harness.BackupPage.UseProfile = true;

        Assert.False(harness.BackupPage.BackupCommand.CanExecute(null));
        Assert.Equal("Create a profile on the Profiles page first.", harness.BackupPage.MissingForBackup);
        Assert.Null(harness.BackupPage.Summary);
    }

    [Fact]
    public async Task ProfileMode_WithNothingChosen_AsksForAChoice()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        harness.BackupPage.SelectedProfileName = null;

        Assert.False(harness.BackupPage.BackupCommand.CanExecute(null));
        Assert.Equal("Choose the profile to back up.", harness.BackupPage.MissingForBackup);
        Assert.Empty(harness.FromProfileEditor.Inputs.Items);
        Assert.Equal(string.Empty, harness.FromProfileEditor.OutputDirectory);
    }

    [Fact]
    public async Task AProfileWithoutAnOutputFolder_SaysWhereToSetOne()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", outputDirectory: string.Empty));

        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.False(harness.BackupPage.BackupCommand.CanExecute(null));
        Assert.Equal("This profile has no output folder — choose one on the Profiles page.", harness.BackupPage.MissingForBackup);
    }

    [Fact]
    public async Task ABackup_HandsTheCoreTheProfileAsSaved_UnderItsName()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"], compression: CompressionAlgorithm.Gzip, excludeGlobs: ["*.tmp"]));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        // An edit on the Profiles page that was not saved is not what a profile backup runs.
        harness.ProfileDialogs.Edits.Enqueue(static form =>
        {
            form.Editor.Inputs.AddPaths(["/unsaved"]);

            return Task.CompletedTask;
        });
        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);

        Assert.True(harness.BackupPage.BackupCommand.CanExecute(null));
        await harness.BackupPage.BackupCommand.ExecuteAsync(null);

        BackupProfile sent = Assert.IsType<BackupProfile>(harness.Backups.LastProfile);

        Assert.Equal("Documents", sent.Name);
        Assert.Equal("/docs", Assert.Single(sent.Inputs));
        Assert.Equal(CompressionAlgorithm.Gzip, sent.Compression);
        Assert.Equal("*.tmp", Assert.Single(sent.ExcludeGlobs));
        Assert.Equal("/backups", sent.OutputDirectory);
        Assert.True(harness.RunDialog.LastSummary?.IsSuccess);
    }

    [Fact]
    public async Task ABackupOfAnEncryptingProfile_AsksForThePasswordInItsName()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", encrypt: true));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.Dialogs.Passwords.Enqueue("s3cret");

        await harness.BackupPage.BackupCommand.ExecuteAsync(null);

        (PasswordPurpose purpose, string subject) = Assert.Single(harness.Dialogs.PasswordRequests);

        Assert.Equal(PasswordPurpose.ProtectNewArchive, purpose);
        Assert.Equal("Documents", subject);
        Assert.Equal("s3cret", harness.Backups.LastPassword);
    }

    [Fact]
    public async Task SwitchingBack_ToAOneOff_RunsTheOneOff()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.FillEditor();

        harness.BackupPage.IsSingleMode = true;
        await harness.BackupPage.BackupCommand.ExecuteAsync(null);

        Assert.Equal(BackupPageViewModel.OneOffName, harness.Backups.LastProfile?.Name);
        Assert.Same(harness.BackupEditor, harness.BackupPage.ActiveEditor);
    }

    [Fact]
    public async Task AReload_ShowsTheChosenProfileAsItWasJustSaved()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        harness.ProfileDialogs.Save(static form => form.Editor.Inputs.AddPaths(["/more"]));
        await harness.ProfilesPage.EditProfileCommand.ExecuteAsync(null);

        Assert.Equal("Documents", harness.BackupPage.SelectedProfileName);
        Assert.Equal(2, harness.FromProfileEditor.Inputs.Items.Count);
        Assert.Equal("Backs up 2 items, as last saved:", harness.BackupPage.Summary?.Lead);
    }

    [Fact]
    public async Task AReload_LetsGoOfAProfileThatIsGone()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Photos"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        Assert.Equal("Documents", harness.BackupPage.SelectedProfileName);

        harness.Dialogs.Confirmations.Enqueue(true);
        await harness.ProfilesPage.DeleteProfileCommand.ExecuteAsync(null);

        Assert.Null(harness.BackupPage.SelectedProfileName);
        Assert.Null(harness.BackupPage.Summary);
        Assert.Equal(["Photos"], harness.Catalog.Names);
        Assert.False(harness.BackupPage.BackupCommand.CanExecute(null));
    }

    [Fact]
    public async Task Choosing_OpensOnTheCurrentProfile_AndShowsTheChosenOne()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Music"));
        harness.Profiles.Seed(Harness.Profile("Photos", inputs: ["/pics"]));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.BackupPage.SelectedProfileName = "Music";
        harness.ProfileDialogs.Choices.Enqueue(chooser =>
        {
            Assert.Equal("Music", chooser.Profiles.Selected?.Name);

            chooser.Profiles.SearchText = "pics";
            chooser.ChooseCommand.Execute(null);
        });

        await harness.BackupPage.ChooseProfileCommand.ExecuteAsync(null);

        Assert.Single(harness.ProfileDialogs.Choosers);
        Assert.Equal("Photos", harness.BackupPage.SelectedProfileName);
        Assert.Equal("Photos", harness.BackupPage.Summary?.Name);
        Assert.Equal("/pics", Assert.Single(harness.FromProfileEditor.Inputs.Items).Path);
    }

    [Fact]
    public async Task CancellingTheChoice_ChangesNothing()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Photos"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);
        harness.ProfileDialogs.Choices.Enqueue(static chooser => chooser.Profiles.Show("Photos"));

        await harness.BackupPage.ChooseProfileCommand.ExecuteAsync(null);

        Assert.Single(harness.ProfileDialogs.Choosers);
        Assert.Equal("Documents", harness.BackupPage.SelectedProfileName);
    }

    [Fact]
    public async Task ThereIsAChoice_OnceThereIsAProfile()
    {
        Harness harness = new();
        int changes = 0;
        harness.BackupPage.ChooseProfileCommand.CanExecuteChanged += (_, _) => changes++;
        Assert.False(harness.BackupPage.ChooseProfileCommand.CanExecute(null));

        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.ProfilesPage.RefreshProfilesCommand.ExecuteAsync(null);

        Assert.True(harness.BackupPage.ChooseProfileCommand.CanExecute(null));
        Assert.NotEqual(0, changes);
    }

    [Fact]
    public void ThePage_KeepsAnEditorForEachJob()
    {
        Harness harness = new();

        Assert.NotSame(harness.BackupPage.Single, harness.BackupPage.FromProfile);
    }
}
