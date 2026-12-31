using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>
/// The profiles every page lists: what a reload reads, what it leaves out, and what a change leaves behind.
/// </summary>
public sealed class ProfileCatalogTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reload_ListsEveryProfileInNameOrder_AndKeepsWhatEachHolds()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("photos", inputs: ["/pics"]));
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/docs"]));
        harness.Profiles.Seed(Harness.Profile("archive", inputs: ["/old"]));
        int reloads = 0;
        harness.Catalog.Reloaded += (_, _) => reloads++;

        Assert.True(await harness.Catalog.ReloadAsync(Token));

        Assert.Equal(["archive", "Documents", "photos"], harness.Catalog.Names);
        Assert.True(harness.Catalog.TryGet("DOCUMENTS", out BackupProfile? documents));
        Assert.Equal("/docs", Assert.Single(documents.Inputs));
        Assert.True(harness.Catalog.Contains("photos"));
        Assert.False(harness.Catalog.Contains("missing"));
        Assert.Equal(1, reloads);
    }

    [Fact]
    public async Task Reload_LeavesOutAProfileItCannotRead_AndSaysSo()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Broken"));
        harness.Profiles.Unreadable.Add("Broken");

        Assert.True(await harness.Catalog.ReloadAsync(Token));

        Assert.Equal(["Documents"], harness.Catalog.Names);
        (string _, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);
        Assert.Equal(MessageSeverity.Warning, severity);
        Assert.Contains("'Broken'", message, System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reload_OfAStoreThatCannotBeListed_ChangesNothing_AndSaysSo()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.Catalog.ReloadAsync(Token);
        int reloads = 0;
        harness.Catalog.Reloaded += (_, _) => reloads++;

        harness.Profiles.FailNextList = new IOException("The disk went away.");

        Assert.False(await harness.Catalog.ReloadAsync(Token));

        Assert.Equal(["Documents"], harness.Catalog.Names);
        Assert.True(harness.Catalog.Contains("Documents"));
        Assert.Equal(0, reloads);
        (string _, string message, MessageSeverity severity) = Assert.Single(harness.Dialogs.Messages);
        Assert.Equal(MessageSeverity.Error, severity);
        Assert.DoesNotContain("The disk went away.", message, System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reload_TreatsANameChangedOnlyInCaseAsTheNewName()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("docs"));
        await harness.Catalog.ReloadAsync(Token);

        await harness.Profiles.RenameAsync("docs", "Docs", Token);
        await harness.Catalog.ReloadAsync(Token);

        Assert.Equal(["Docs"], harness.Catalog.Names);
    }

    [Fact]
    public async Task AChange_ReloadsTheListForEveryPage_ButAnExportDoesNot()
    {
        Harness harness = new();
        int reloads = 0;
        harness.Catalog.Reloaded += (_, _) => reloads++;

        Assert.True(await harness.Catalog.SaveAsync(Harness.Profile("Documents"), Token));
        Assert.True(await harness.Catalog.UpdateAsync("Documents", Harness.Profile("Papers"), Token));
        Assert.Equal(["Papers"], harness.Catalog.Names);
        Assert.Equal(2, reloads);

        Assert.True(await harness.Catalog.ExportAsync("Papers", "/exports/Papers.json", Token));
        Assert.Equal(2, reloads);

        Assert.True(await harness.Catalog.DeleteAsync("Papers", Token));
        Assert.Empty(harness.Catalog.Names);
        Assert.Equal(3, reloads);
    }

    [Fact]
    public async Task AnUpdate_WritesWhatTheProfileHolds_ThenItsNewName_AndReloadsOnce()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/old"]));
        await harness.Catalog.ReloadAsync(Token);
        harness.Profiles.Calls.Clear();
        int reloads = 0;
        harness.Catalog.Reloaded += (_, _) => reloads++;

        Assert.True(await harness.Catalog.UpdateAsync("Documents", Harness.Profile("Papers", inputs: ["/new"]), Token));

        Assert.Equal(["Save:Documents", "Rename:Documents->Papers", "List", "Load:Papers"], harness.Profiles.Calls);
        Assert.Equal("/new", Assert.Single(harness.Profiles.Stored("Papers").Inputs));
        Assert.Equal(1, harness.Profiles.Count);
        Assert.Equal(1, reloads);
    }

    [Fact]
    public async Task AnUpdateUnderTheSameName_RenamesNothing_ButANameChangedInCaseIsANewOne()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("documents"));
        await harness.Catalog.ReloadAsync(Token);
        harness.Profiles.Calls.Clear();

        Assert.True(await harness.Catalog.UpdateAsync("documents", Harness.Profile("documents"), Token));
        Assert.Equal(["Save:documents", "List", "Load:documents"], harness.Profiles.Calls);

        Assert.True(await harness.Catalog.UpdateAsync("documents", Harness.Profile("Documents"), Token));
        Assert.Equal(["Documents"], harness.Catalog.Names);
    }

    /// <remarks>
    /// The one state between the two steps. The profile is whole, under the name the caller still has, so the
    /// same change can be tried again.
    /// </remarks>
    [Fact]
    public async Task AnUpdateWhoseNameIsRefused_KeepsWhatItSaved_UnderTheOldName()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents", inputs: ["/old"]));
        harness.Profiles.Seed(Harness.Profile("Photos", inputs: ["/pics"]));
        await harness.Catalog.ReloadAsync(Token);

        Assert.False(await harness.Catalog.UpdateAsync("Documents", Harness.Profile("Photos", inputs: ["/new"]), Token));

        Assert.Equal("The profile could not be renamed", Assert.Single(harness.Dialogs.Messages).Title);
        Assert.Equal(["Documents", "Photos"], harness.Catalog.Names);
        Assert.True(harness.Catalog.TryGet("Documents", out BackupProfile? documents));
        Assert.Equal("/new", Assert.Single(documents.Inputs));
        Assert.Equal("/pics", Assert.Single(harness.Profiles.Stored("Photos").Inputs));
    }

    [Fact]
    public async Task AChangeTheStoreRefuses_IsSaidAndReportedAsNotMade()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        await harness.Catalog.ReloadAsync(Token);
        int reloads = 0;
        harness.Catalog.Reloaded += (_, _) => reloads++;

        harness.Profiles.FailNextWrite = new IOException("The disk is full.");

        Assert.False(await harness.Catalog.SaveAsync(Harness.Profile("Photos"), Token));
        Assert.Null(await harness.Catalog.ImportAsync("/downloads/notes.txt", Token));

        Assert.Equal(0, reloads);
        Assert.Equal(["Documents"], harness.Catalog.Names);
        Assert.Equal(["The profile could not be saved", "The profile could not be imported"], harness.Dialogs.Messages.ConvertAll(static shown => shown.Title));
    }

    /// <remarks>
    /// The log is read after the fact, by somebody who was not there: it has to say which profile, and an
    /// error in it has to be one.
    /// </remarks>
    [Fact]
    public async Task WhatFails_IsLoggedWithItsProfile_AndAsAnErrorOnlyWhenItIsOne()
    {
        FakeProfileStore store = new();
        store.Seed(Harness.Profile("Documents"));
        store.Seed(Harness.Profile("Photos"));
        store.Unreadable.Add("Photos");
        RecordingLogger<ProfileCatalog> log = new();
        ProfileCatalog catalog = new(store, new FakeDialogService(), log);

        await catalog.ReloadAsync(Token);
        await catalog.UpdateAsync("Documents", Harness.Profile("Photos"), Token);
        store.FailNextWrite = new IOException("The disk is full.");
        await catalog.SaveAsync(Harness.Profile("Music"), Token);

        Assert.Equal(
            [
                (LogLevel.Warning, typeof(ProfileFormatException), "The profile Photos could not be read."),
                (LogLevel.Information, null, "Saved the profile Documents."),
                (LogLevel.Warning, typeof(ProfileAlreadyExistsException), "The profile Documents could not be renamed."),
                (LogLevel.Warning, typeof(ProfileFormatException), "The profile Photos could not be read."),
                (LogLevel.Error, typeof(IOException), "The profile Music could not be saved."),
            ],
            log.Entries.ConvertAll(static entry => (entry.Level, entry.Exception?.GetType(), entry.Message)));
    }
}
