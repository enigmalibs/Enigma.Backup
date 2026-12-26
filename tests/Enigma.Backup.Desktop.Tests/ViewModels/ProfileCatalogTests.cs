using System.Collections.Generic;
using System.Collections.Specialized;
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
/// The profiles every page lists: what a reload reads, what it leaves out, and how little it disturbs a
/// list that is bound to more than one drop-down.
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

    /// <remarks>
    /// The list is bound to a drop-down on more than one page. Rebuilding it from scratch would make
    /// every one of them drop its selection; touching only what changed keeps a selection whose profile
    /// is still there.
    /// </remarks>
    [Fact]
    public async Task Reload_ChangesOnlyTheNamesThatChanged()
    {
        Harness harness = new();
        harness.Profiles.Seed(Harness.Profile("Documents"));
        harness.Profiles.Seed(Harness.Profile("Photos"));
        await harness.Catalog.ReloadAsync(Token);

        List<NotifyCollectionChangedAction> changes = [];
        harness.Catalog.Names.CollectionChanged += (_, e) => changes.Add(e.Action);

        harness.Profiles.Seed(Harness.Profile("Music"));
        await harness.Catalog.ReloadAsync(Token);

        Assert.Equal([NotifyCollectionChangedAction.Add], changes);
        Assert.Equal(["Documents", "Music", "Photos"], harness.Catalog.Names);

        changes.Clear();
        await harness.Profiles.DeleteAsync("Documents", Token);
        await harness.Catalog.ReloadAsync(Token);

        Assert.Equal([NotifyCollectionChangedAction.Remove], changes);
        Assert.Equal(["Music", "Photos"], harness.Catalog.Names);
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
        Assert.True(await harness.Catalog.RenameAsync("Documents", "Papers", Token));
        Assert.Equal(["Papers"], harness.Catalog.Names);
        Assert.Equal(2, reloads);

        Assert.True(await harness.Catalog.ExportAsync("Papers", "/exports/Papers.json", Token));
        Assert.Equal(2, reloads);

        Assert.True(await harness.Catalog.DeleteAsync("Papers", Token));
        Assert.Empty(harness.Catalog.Names);
        Assert.Equal(3, reloads);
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
        await catalog.RenameAsync("Documents", "Photos", Token);
        store.FailNextWrite = new IOException("The disk is full.");
        await catalog.SaveAsync(Harness.Profile("Music"), Token);

        Assert.Equal(
            [
                (LogLevel.Warning, typeof(ProfileFormatException), "The profile Photos could not be read."),
                (LogLevel.Warning, typeof(ProfileAlreadyExistsException), "The profile Documents could not be renamed."),
                (LogLevel.Error, typeof(IOException), "The profile Music could not be saved."),
            ],
            log.Entries.ConvertAll(static entry => (entry.Level, entry.Exception?.GetType(), entry.Message)));
    }
}
