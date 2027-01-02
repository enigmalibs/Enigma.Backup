using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Desktop;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>
/// The Settings page: the theme it opens on, what a choice does, where it says the app's files are, and
/// the About dialog.
/// </summary>
/// <remarks>
/// A theme choice applies and persists in the same step, so the two seams are asserted together — a
/// theme that was painted but not written is a preference that vanishes at the next start, and one that
/// was written but not painted is a click that appears to do nothing. The folder button is asserted
/// against the launcher for the same reason: it has no other observable effect.
/// </remarks>
public sealed class SettingsPageViewModelTests
{
    [Fact]
    public void ItOpensOnTheStoredTheme_AndTouchesNothing()
    {
        FakeAppSettingsStore store = new() { Stored = new AppSettings { Theme = AppTheme.Dark } };
        FakeThemeSwitcher themes = new();

        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        Assert.Equal(AppTheme.Dark, viewModel.SelectedTheme.Value);
        Assert.Equal(1, store.Loads);

        // Opening the dialog is not a change: the app is already in that variant, and rewriting the
        // file for a choice nobody made would be a save the user never asked for.
        Assert.Empty(store.Saves);
        Assert.Empty(themes.Applied);
    }

    [Fact]
    public void ItOpensOnTheSystemThemeWhenNothingIsStored()
    {
        SettingsPageViewModel viewModel = Build();

        Assert.Equal(AppTheme.System, viewModel.SelectedTheme.Value);
        Assert.Equal("System", viewModel.SelectedTheme.Label);
    }

    [Fact]
    public void AChoiceIsAppliedAndPersisted_ExactlyOnce()
    {
        FakeAppSettingsStore store = new();
        FakeThemeSwitcher themes = new();
        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        viewModel.SelectedTheme = ThemeOption.For(AppTheme.Light);

        Assert.Equal(AppTheme.Light, Assert.Single(themes.Applied));
        Assert.Equal(AppTheme.Light, Assert.Single(store.Saves));
        Assert.Equal(AppTheme.Light, store.Stored.Theme);
        Assert.Equal(AppSettings.CurrentFormatVersion, store.Stored.FormatVersion);
    }

    [Fact]
    public void ChoosingTheThemeAlreadyInUseChangesNothing()
    {
        FakeAppSettingsStore store = new() { Stored = new AppSettings { Theme = AppTheme.Dark } };
        FakeThemeSwitcher themes = new();
        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        viewModel.SelectedTheme = ThemeOption.For(AppTheme.Dark);

        Assert.Empty(themes.Applied);
        Assert.Empty(store.Saves);
    }

    [Fact]
    public void EveryFurtherChoiceIsAppliedAndPersistedInTurn()
    {
        FakeAppSettingsStore store = new();
        FakeThemeSwitcher themes = new();
        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        viewModel.SelectedTheme = ThemeOption.For(AppTheme.Dark);
        viewModel.SelectedTheme = ThemeOption.For(AppTheme.Light);

        // And back to where it started: "follow the system" is a value of its own, so returning to it
        // is a change like any other rather than a state nothing can reach again.
        viewModel.SelectedTheme = ThemeOption.For(AppTheme.System);

        AppTheme[] expected = [AppTheme.Dark, AppTheme.Light, AppTheme.System];

        Assert.Equal(expected, themes.Applied);
        Assert.Equal(expected, store.Saves);
        Assert.Equal(AppTheme.System, store.Stored.Theme);
    }

    /// <summary>The title bar's theme button, from each choice and with the system painting either variant.</summary>
    [Theory]
    [InlineData(AppTheme.Light, false, AppTheme.Dark)]
    [InlineData(AppTheme.Light, true, AppTheme.Dark)]
    [InlineData(AppTheme.Dark, false, AppTheme.Light)]
    [InlineData(AppTheme.Dark, true, AppTheme.Light)]
    [InlineData(AppTheme.System, false, AppTheme.Dark)]
    [InlineData(AppTheme.System, true, AppTheme.Light)]
    public void SwitchingTheTheme_ChoosesTheOneThatIsNotOnScreen(AppTheme stored, bool systemIsDark, AppTheme expected)
    {
        FakeAppSettingsStore store = new() { Stored = new AppSettings { Theme = stored } };
        FakeThemeSwitcher themes = new() { SystemIsDark = systemIsDark };

        // As App does before the window is shown.
        themes.Apply(stored);
        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        viewModel.SwitchThemeCommand.Execute(null);

        Assert.Equal(expected, viewModel.SelectedTheme.Value);
        Assert.Equal([stored, expected], themes.Applied);
        Assert.Equal(expected, Assert.Single(store.Saves));
        Assert.Equal(expected == AppTheme.Dark, viewModel.IsDark);
    }

    [Fact]
    public void WhatTheThemeButtonSays_FollowsTheSystemToo()
    {
        FakeThemeSwitcher themes = new();
        SettingsPageViewModel viewModel = new(new FakeAppSettingsStore(), themes, new FakeShellLauncher(), new FakeDialogService());
        List<string?> raised = [];
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        Assert.Equal("Switch to the dark theme", viewModel.SwitchThemeText);

        themes.SystemIsDark = true;

        Assert.True(viewModel.IsDark);
        Assert.Equal("Switch to the light theme", viewModel.SwitchThemeText);
        Assert.Equal([nameof(SettingsPageViewModel.IsDark), nameof(SettingsPageViewModel.SwitchThemeText)], raised);
    }

    [Fact]
    public void TheCheckAfterABackupIsOff_AndTurningItOnIsPersistedAtOnce()
    {
        FakeAppSettingsStore store = new() { Stored = new AppSettings { Theme = AppTheme.Dark } };
        FakeThemeSwitcher themes = new();
        SettingsPageViewModel viewModel = new(store, themes, new FakeShellLauncher(), new FakeDialogService());

        Assert.False(viewModel.CheckAfterBackup);

        viewModel.CheckAfterBackup = true;

        Assert.True(store.Stored.CheckAfterBackup);
        Assert.Equal(AppTheme.Dark, Assert.Single(store.Saves));
        Assert.Empty(themes.Applied);
    }

    /// <summary>The page and its shell section write one file: neither may undo what the other wrote.</summary>
    [Fact]
    public void TheShellSettingsAreWrittenWithTheOthers()
    {
        FakeAppSettingsStore store = new();
        SettingsPageViewModel viewModel = new(store, new FakeThemeSwitcher(), new FakeShellLauncher(), new FakeDialogService());

        viewModel.SelectedTheme = ThemeOption.For(AppTheme.Dark);
        viewModel.Shell.ShowTitle = false;
        viewModel.CheckAfterBackup = true;

        Assert.Equal(3, store.Saves.Count);
        Assert.Equal(AppTheme.Dark, store.Stored.Theme);
        Assert.False(store.Stored.Shell.ShowTitle);
        Assert.True(store.Stored.CheckAfterBackup);
    }

    [Fact]
    public void ItOpensOnTheStoredCheckAfterABackup_AndTouchesNothing()
    {
        FakeAppSettingsStore store = new() { Stored = new AppSettings { CheckAfterBackup = true } };

        SettingsPageViewModel viewModel = new(store, new FakeThemeSwitcher(), new FakeShellLauncher(), new FakeDialogService());

        Assert.True(viewModel.CheckAfterBackup);
        Assert.Empty(store.Saves);
    }

    [Fact]
    public void TheDropDownOffersTheThreeThemesInOrder()
    {
        SettingsPageViewModel viewModel = Build();

        AppTheme[] expected = [AppTheme.System, AppTheme.Light, AppTheme.Dark];

        Assert.Equal(expected, viewModel.ThemeOptions.Select(static option => option.Value));
        Assert.All(viewModel.ThemeOptions, static option => Assert.NotEmpty(option.Description));
    }

    /// <remarks>
    /// The folder, not the file: settings.json is not much use without the profiles beside it, and the
    /// folder is what the Open button opens.
    /// </remarks>
    [Fact]
    public void ItNamesTheFolderTheAppsFilesAreKeptIn()
    {
        FakeAppSettingsStore store = new();
        SettingsPageViewModel viewModel = new(store, new FakeThemeSwitcher(), new FakeShellLauncher(), new FakeDialogService());

        Assert.Equal(Path.GetDirectoryName(store.FilePath), viewModel.StorageFolder);
        Assert.Contains(viewModel.StorageFolder, viewModel.StorageDescription, StringComparison.Ordinal);

        // The sentence the old note carried, kept: deleting that one file is the documented way back to
        // "follow the system".
        Assert.Contains("settings.json", viewModel.StorageDescription, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenFolderShowsTheStorageFolderOnTheDesktop()
    {
        using TempDirectory temp = new();

        string folder = temp.Combine("Enigma.Backup");
        Directory.CreateDirectory(folder);

        FakeShellLauncher launcher = new();
        SettingsPageViewModel viewModel = Build(launcher, Path.Combine(folder, "settings.json"));

        await viewModel.OpenStorageFolderCommand.ExecuteAsync(null);

        Assert.Equal(folder, Assert.Single(launcher.Folders));
    }

    /// <remarks>
    /// A fresh install has written neither a profile nor a preference, so the folder does not exist yet.
    /// Making it is the launcher's part: the page asks for it all the same, and touches no file itself.
    /// </remarks>
    [Fact]
    public async Task OpenFolderLeavesMakingTheFolderToTheLauncher()
    {
        using TempDirectory temp = new();

        string folder = temp.Combine("fresh", "Enigma.Backup");
        Assert.False(Directory.Exists(folder));

        FakeShellLauncher launcher = new();
        SettingsPageViewModel viewModel = Build(launcher, Path.Combine(folder, "settings.json"));

        await viewModel.OpenStorageFolderCommand.ExecuteAsync(null);

        Assert.False(Directory.Exists(folder));
        Assert.Equal(folder, Assert.Single(launcher.Folders));
    }

    /// <remarks>Both ways in, the page's card and the title bar's button, are this one command.</remarks>
    [Fact]
    public async Task AboutOpensFromThisPage()
    {
        FakeDialogService dialogs = new();
        SettingsPageViewModel viewModel = new(new FakeAppSettingsStore(), new FakeThemeSwitcher(), new FakeShellLauncher(), dialogs);

        Assert.True(viewModel.OpenAboutCommand.CanExecute(null));

        await viewModel.OpenAboutCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.AboutRequests);
    }

    [Fact]
    public void TheAboutCardShowsTheRunningVersion()
    {
        SettingsPageViewModel viewModel = Build();

        Assert.Equal(AppInfo.Version, viewModel.Version);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.Version));
    }

    /// <summary>A view model over fakes, optionally pointed at a settings file of the test's choosing.</summary>
    /// <param name="launcher">The launcher to record against, when the test cares.</param>
    /// <param name="settingsFilePath">The store's file, when the test needs a real folder behind it.</param>
    private static SettingsPageViewModel Build(FakeShellLauncher? launcher = null, string? settingsFilePath = null) =>
        new(
            settingsFilePath is null ? new FakeAppSettingsStore() : new FakeAppSettingsStore { FilePath = settingsFilePath },
            new FakeThemeSwitcher(),
            launcher ?? new FakeShellLauncher(),
            new FakeDialogService());
}
