using System.Collections.Generic;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Enigma.Backup.Desktop.Tests.TestSupport;

/// <summary>
/// A <see cref="MainWindowViewModel"/> wired to fakes, with each of them to hand.
/// </summary>
/// <remarks>
/// This is the whole desktop layer minus Avalonia: real view models, fake seams. Everything the
/// window can do can be driven from here, and nothing opens.
/// </remarks>
internal sealed class Harness
{
    /// <summary>Creates a harness whose store starts empty.</summary>
    public Harness()
    {
        Runs = new RunCoordinator(RunDialog, Dispatcher, RunLog);
        Catalog = new ProfileCatalog(Profiles, Dialogs, NullLogger<ProfileCatalog>.Instance);
        BackupPage = new BackupPageViewModel(new BackupRunner(Backups, new BackupCheck(Verifications, AppSettings, CheckLog), Dialogs, Runs), CreateEditor, Catalog, ProfileDialogs);
        VerifyRestorePage = new VerifyRestorePageViewModel(
            new RestoreRunner(Restores, Verifications, Dialogs, Runs),
            new VerificationRunner(Verifications, Dialogs, Runs),
            FilePicker,
            Runs);
        ProfilesPage = new ProfilesPageViewModel(
            Catalog,
            new ProfileFormFactory(Catalog, CreateEditor, Dialogs, Lifetime),
            new ProfileOperations(Catalog, FilePicker, Dialogs, Lifetime),
            ProfileDialogs);
        SettingsPage = new SettingsPageViewModel(AppSettings, Themes, Launcher, Dialogs);
        Shell = new MainWindowViewModel(BackupPage, VerifyRestorePage, ProfilesPage, SettingsPage);
    }

    /// <summary>The in-memory profile store.</summary>
    public FakeProfileStore Profiles { get; } = new();

    /// <summary>The scripted backup service.</summary>
    public FakeBackupService Backups { get; } = new();

    /// <summary>The scripted restore service.</summary>
    public FakeRestoreService Restores { get; } = new();

    /// <summary>The scripted verification service.</summary>
    public FakeVerificationService Verifications { get; } = new();

    /// <summary>The scripted file and folder pickers.</summary>
    public FakeFilePicker FilePicker { get; } = new();

    /// <summary>The scripted dialogs.</summary>
    public FakeDialogService Dialogs { get; } = new();

    /// <summary>The scripted dialogs that show profiles.</summary>
    public FakeProfileDialogs ProfileDialogs { get; } = new();

    /// <summary>The app's lifetime, which a test ends to see what closing the app stops.</summary>
    public FakeAppLifetime Lifetime { get; } = new();

    /// <summary>The run dialog, recording every run it was shown.</summary>
    public FakeRunDialog RunDialog { get; } = new();

    /// <summary>What the runs wrote to the log.</summary>
    public RecordingLogger<RunCoordinator> RunLog { get; } = new();

    /// <summary>What the check after a backup wrote to the log.</summary>
    public RecordingLogger<BackupCheck> CheckLog { get; } = new();

    /// <summary>The dispatcher that runs everything inline.</summary>
    public ImmediateUiDispatcher Dispatcher { get; } = new();

    /// <summary>The Backup page's one-off backup.</summary>
    public ProfileEditorViewModel BackupEditor => BackupPage.Single;

    /// <summary>The profile the Backup page shows, read-only, when it backs up a profile.</summary>
    public ProfileEditorViewModel FromProfileEditor => BackupPage.FromProfile;

    /// <summary>The profiles every page lists, over <see cref="Profiles"/>.</summary>
    public ProfileCatalog Catalog { get; }

    /// <summary>The one coordinator every page runs through.</summary>
    public RunCoordinator Runs { get; }

    /// <summary>The Backup page, around <see cref="BackupEditor"/>.</summary>
    public BackupPageViewModel BackupPage { get; }

    /// <summary>The Verify &amp; Restore page.</summary>
    public VerifyRestorePageViewModel VerifyRestorePage { get; }

    /// <summary>The Profiles page, whose forms are scripted by <see cref="ProfileDialogs"/>.</summary>
    public ProfilesPageViewModel ProfilesPage { get; }

    /// <summary>The preferences file.</summary>
    public FakeAppSettingsStore AppSettings { get; } = new();

    /// <summary>The theme the app is painted in.</summary>
    public FakeThemeSwitcher Themes { get; } = new();

    /// <summary>The desktop's folder opener.</summary>
    public FakeShellLauncher Launcher { get; } = new();

    /// <summary>The Settings page.</summary>
    public SettingsPageViewModel SettingsPage { get; }

    /// <summary>The window, holding every page.</summary>
    public MainWindowViewModel Shell { get; }

    public static BackupProfile Profile(
        string name = "Documents",
        IList<string>? inputs = null,
        string outputDirectory = "/backups",
        CompressionAlgorithm compression = CompressionAlgorithm.Zstd,
        bool encrypt = false,
        IList<string>? excludeGlobs = null) =>
        new()
        {
            Name = name,
            Inputs = inputs ?? ["/home/jo/Documents"],
            OutputDirectory = outputDirectory,
            Compression = compression,
            Encrypt = encrypt,
            ExcludeGlobs = excludeGlobs ?? [],
        };

    /// <summary>Puts the Backup page's one-off editor in a state a backup can run from.</summary>
    /// <param name="encrypt">Whether the profile encrypts, which decides if a password is prompted for.</param>
    public void FillEditor(bool encrypt = false)
    {
        BackupEditor.Inputs.AddPaths(["/home/jo/Documents"]);
        BackupEditor.OutputDirectory = "/backups";
        BackupEditor.Encrypt = encrypt;
    }

    /// <summary>Makes an editor as the app does, for a test that needs one without a page.</summary>
    public ProfileEditorViewModel CreateEditor() => new(FilePicker, Dialogs);
}
