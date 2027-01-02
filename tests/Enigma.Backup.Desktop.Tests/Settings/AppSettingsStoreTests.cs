using System;
using System.IO;
using Enigma.Backup.Core;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Settings;

/// <summary>
/// The preferences file: what it round-trips, and everything it refuses to fail on.
/// </summary>
/// <remarks>
/// The failure cases are the point. A theme choice is the least important thing this app stores, so
/// none of the ways it can be unreadable — absent, truncated, hand-edited to nonsense, written by a
/// build that is not this one — may be able to stop the app from opening. Every one of them has to
/// come back as "follow the system".
/// </remarks>
public sealed class AppSettingsStoreTests
{
    [Fact]
    public void AChoiceSurvivesBeingWrittenAndReadBack()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);

        store.Save(new AppSettings { Theme = AppTheme.Dark, CheckAfterBackup = true });

        AppSettings read = Store(temp).Load();
        Assert.Equal(AppTheme.Dark, read.Theme);
        Assert.True(read.CheckAfterBackup);
    }

    [Fact]
    public void TheFileIsReadableJsonNamingTheTheme()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);

        store.Save(new AppSettings { Theme = AppTheme.Light });

        string json = File.ReadAllText(store.FilePath);

        // Written as a name, not an ordinal: the file is meant to be readable, and hand-editable.
        Assert.Contains("\"theme\": \"Light\"", json, StringComparison.Ordinal);
        Assert.Contains("\"formatVersion\": 1", json, StringComparison.Ordinal);
    }

    [Fact]
    public void SavingCreatesTheFolderAndLeavesNoTemporaryFileBehind()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = new(Path.Combine(temp.Path, "nested", "deeper", "settings.json"), NullLogger<AppSettingsStore>.Instance);

        store.Save(new AppSettings { Theme = AppTheme.Dark });

        Assert.True(File.Exists(store.FilePath));
        Assert.False(File.Exists(store.FilePath + ".tmp"));
    }

    [Fact]
    public void AMissingFileReadsAsFollowingTheSystem_AndWritesNothing()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);

        Assert.Equal(AppTheme.System, store.Load().Theme);
        Assert.False(File.Exists(store.FilePath));
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("\"a string\"")]
    [InlineData("{\"formatVersion\": 1, \"theme\": \"Aubergine\"}")]
    [InlineData("{\"formatVersion\": 1, \"theme\": null}")]
    [InlineData("{\"theme\": \"Dark\"}")]
    [InlineData("{\"formatVersion\": 2, \"theme\": \"Dark\"}")]
    [InlineData("{\"formatVersion\": \"one\", \"theme\": \"Dark\"}")]
    public void AFileThisBuildCannotReadFallsBackToFollowingTheSystem(string contents)
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);

        File.WriteAllText(store.FilePath, contents);

        AppSettings settings = store.Load();

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.Equal(AppSettings.CurrentFormatVersion, settings.FormatVersion);
    }

    /// <remarks>
    /// The choice in it is a good one, so only the file's length can have refused it.
    /// </remarks>
    [Fact]
    public void AFileFarTooLargeToBeTheSettingsIsNotRead_AndIsLogged()
    {
        using TempDirectory temp = new();
        RecordingLogger<AppSettingsStore> logger = new();
        AppSettingsStore store = new(temp.Combine("settings.json"), logger);
        File.WriteAllText(store.FilePath, "{\"formatVersion\": 1, \"theme\": \"Dark\"}".PadRight((int)FileInfoExtensions.MaximumWholeReadLength + 1));

        Assert.Equal(AppTheme.System, store.Load().Theme);
        Assert.Contains("too large", Assert.Single(logger.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACorruptFileIsNotRewrittenByReadingIt()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);

        File.WriteAllText(store.FilePath, "{ truncated");
        store.Load();

        // Loading is a read: whatever the user has in there is still theirs to fix.
        Assert.Equal("{ truncated", File.ReadAllText(store.FilePath));
    }

    /// <remarks>Every version before 1.9.0 wrote a file without it.</remarks>
    [Fact]
    public void AFileThatDoesNotSayWhetherToCheckBackupsReadsAsNo()
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);
        File.WriteAllText(store.FilePath, """{ "formatVersion": 1, "theme": "Dark" }""");

        AppSettings read = store.Load();

        Assert.Equal(AppTheme.Dark, read.Theme);
        Assert.False(read.CheckAfterBackup);
    }

    [Fact]
    public void TheShellSettingsSurviveBeingWrittenAndReadBack()
    {
        using TempDirectory temp = new();
        AppSettings written = new()
        {
            Shell = new ShellSettings
            {
                NavigationBarSide = NavigationBarSide.Bottom,
                NavigationBarDisplay = NavigationBarDisplay.LargeIconWithTitleBelow,
                ShowIcon = false,
                ShowTitle = false,
                ShowThemeButton = false,
                ShowAboutButton = false,
                ShowSettingsButton = false,
                CornerRadius = 3,
            },
        };

        Store(temp).Save(written);

        Assert.Equivalent(written, Store(temp).Load(), strict: true);
    }

    /// <remarks>Every version before 1.10.0 wrote the first; the others are what a hand can make of it.</remarks>
    [Theory]
    [InlineData("""{ "formatVersion": 1, "theme": "Dark", "checkAfterBackup": true }""")]
    [InlineData("""{ "formatVersion": 1, "theme": "Dark", "checkAfterBackup": true, "shell": null }""")]
    [InlineData("""{ "formatVersion": 1, "theme": "Dark", "checkAfterBackup": true, "shell": {} }""")]
    [InlineData("""{ "formatVersion": 1, "theme": "Dark", "checkAfterBackup": true, "shell": { "navigationBarSide": 9, "navigationBarDisplay": -1 } }""")]
    public void AFileWithoutUsableShellSettingsGetsTheirDefaults_AndKeepsTheRest(string contents)
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);
        File.WriteAllText(store.FilePath, contents);

        Assert.Equivalent(new AppSettings { Theme = AppTheme.Dark, CheckAfterBackup = true }, store.Load(), strict: true);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(16, 16)]
    [InlineData(int.MaxValue, 16)]
    public void ACornerRadiusIsBroughtIntoItsRange(int written, int expected)
    {
        using TempDirectory temp = new();
        AppSettingsStore store = Store(temp);
        File.WriteAllText(store.FilePath, $$"""{ "formatVersion": 1, "shell": { "cornerRadius": {{written}} } }""");

        Assert.Equal(expected, store.Load().Shell.CornerRadius);
    }

    [Fact]
    public void TheDefaultWindow_HasEverythingInItsTitleBarAndSmallIconsOnItsLeft()
    {
        ShellSettings settings = new AppSettings().Shell;

        Assert.Equal(NavigationBarSide.Left, settings.NavigationBarSide);
        Assert.Equal(NavigationBarDisplay.SmallIconWithTooltip, settings.NavigationBarDisplay);
        Assert.True(settings.ShowIcon && settings.ShowTitle);
        Assert.True(settings.ShowThemeButton && settings.ShowAboutButton && settings.ShowSettingsButton);
        Assert.Equal(8, settings.CornerRadius);
    }

    [Fact]
    public void AWriteThatCannotHappenIsNotThrown_AndLastsUntilTheAppCloses()
    {
        using TempDirectory temp = new();

        // The parent of the settings file is itself a file, so neither the folder nor the write can
        // be made — the closest thing to a read-only configuration folder that is portable.
        string blocker = temp.WriteFile("blocked", "in the way");
        AppSettingsStore store = new(Path.Combine(blocker, "settings.json"), NullLogger<AppSettingsStore>.Instance);

        store.Save(new AppSettings { CheckAfterBackup = true });

        Assert.False(File.Exists(store.FilePath));
        Assert.True(store.Load().CheckAfterBackup);
    }

    /// <remarks>
    /// Both are resolved from <c>ApplicationData</c> independently, so this is what pins the decision
    /// that the app's own preferences sit beside the profiles rather than in a folder of their own.
    /// </remarks>
    [Fact]
    public void TheDefaultFileSitsBesideTheProfileFolder()
    {
        Assert.Equal(
            Path.GetDirectoryName(ProfileStore.DefaultDirectory),
            Path.GetDirectoryName(AppSettingsStore.DefaultPath));

        Assert.Equal("settings.json", Path.GetFileName(AppSettingsStore.DefaultPath));
    }

    private static AppSettingsStore Store(TempDirectory temp) =>
        new(Path.Combine(temp.Path, "settings.json"), NullLogger<AppSettingsStore>.Instance);
}
