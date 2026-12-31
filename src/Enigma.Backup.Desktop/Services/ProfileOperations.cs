using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.ViewModels;
using Microsoft.Extensions.Hosting;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// What is done to a saved profile without editing it: deleted once confirmed, imported from a file, exported
/// to one.
/// </summary>
/// <remarks>Closing the app stops whatever the store is still doing, so that one that has stalled holds nothing up.</remarks>
public sealed class ProfileOperations
{
    private readonly ProfileCatalog _catalog;
    private readonly IFilePicker _filePicker;
    private readonly IDialogService _dialogs;
    private readonly CancellationToken _closing;

    /// <summary>Creates the operations.</summary>
    /// <param name="catalog">The profiles every page lists.</param>
    /// <param name="filePicker">Chooses the file a profile is imported from or exported to.</param>
    /// <param name="dialogs">Asks before a profile is deleted.</param>
    /// <param name="lifetime">Says when the app closes.</param>
    public ProfileOperations(ProfileCatalog catalog, IFilePicker filePicker, IDialogService dialogs, IHostApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(lifetime);

        _catalog = catalog;
        _filePicker = filePicker;
        _dialogs = dialogs;
        _closing = lifetime.ApplicationStopping;
    }

    /// <summary>Reads the store again.</summary>
    public Task ReloadAsync() => _catalog.ReloadAsync(_closing);

    /// <summary>Deletes a profile, after confirming it.</summary>
    /// <param name="name">The profile's name.</param>
    public async Task DeleteAsync(string name)
    {
        bool confirmed = await _dialogs.ConfirmAsync(
            "Delete the profile",
            $"Delete the profile '{name}'? The archives it has already produced are left where they are.",
            "Delete");

        if (confirmed)
        {
            await _catalog.DeleteAsync(name, _closing);
        }
    }

    /// <summary>Copies a profile file, chosen by the user, into the store.</summary>
    /// <returns>The name it was stored under, or <see langword="null"/> when nothing was imported.</returns>
    public async Task<string?> ImportAsync() =>
        await _filePicker.PickProfileToImportAsync() is string path
            ? await _catalog.ImportAsync(path, _closing)
            : null;

    /// <summary>Writes a profile, as last saved, to a file chosen by the user.</summary>
    /// <param name="name">The profile's name.</param>
    public async Task ExportAsync(string name)
    {
        if (await _filePicker.PickProfileExportPathAsync($"{name}.json") is string path)
        {
            await _catalog.ExportAsync(name, path, _closing);
        }
    }
}
