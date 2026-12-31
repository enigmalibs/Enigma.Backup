using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.ViewModels;
using Microsoft.Extensions.Hosting;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// Makes the form a profile is created, edited or copied in: what it starts with, the names it refuses, and
/// where it saves to.
/// </summary>
/// <remarks>Closing the app stops a save the store is still at, so that one that has stalled holds nothing up.</remarks>
public sealed class ProfileFormFactory
{
    private readonly ProfileCatalog _catalog;
    private readonly Func<ProfileEditorViewModel> _createEditor;
    private readonly IDialogService _dialogs;
    private readonly CancellationToken _closing;

    /// <summary>Creates the factory.</summary>
    /// <param name="catalog">The profiles every page lists, which a form saves to.</param>
    /// <param name="createEditor">Makes a form's editor: the working copy of the profile.</param>
    /// <param name="dialogs">Asks before a form's changes are discarded.</param>
    /// <param name="lifetime">Says when the app closes.</param>
    public ProfileFormFactory(
        ProfileCatalog catalog,
        Func<ProfileEditorViewModel> createEditor,
        IDialogService dialogs,
        IHostApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(createEditor);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(lifetime);

        _catalog = catalog;
        _createEditor = createEditor;
        _dialogs = dialogs;
        _closing = lifetime.ApplicationStopping;
    }

    /// <summary>An empty form.</summary>
    public ProfileFormViewModel CreateNew() => Create("New profile", string.Empty, _catalog.Names, new BackupProfile(), Save);

    /// <summary>A form on a profile, where its name can be changed too.</summary>
    /// <param name="name">The profile's name.</param>
    /// <returns>The form, or <see langword="null"/> when there is no such profile any more.</returns>
    public ProfileFormViewModel? CreateForEditing(string name)
    {
        if (!_catalog.TryGet(name, out BackupProfile? profile))
        {
            return null;
        }

        // Its own name is not taken: a profile keeps it unless the user changes it.
        IEnumerable<string> others = _catalog.Names.Where(other => !string.Equals(other, name, StringComparison.OrdinalIgnoreCase));

        return Create($"Edit '{name}'", name, others, profile, edited => _catalog.UpdateAsync(name, edited, _closing));
    }

    /// <summary>A form on a copy of a profile, under a name that is not taken.</summary>
    /// <param name="name">The name of the profile to copy.</param>
    /// <returns>The form, or <see langword="null"/> when there is no such profile any more.</returns>
    public ProfileFormViewModel? CreateForCopy(string name) =>
        _catalog.TryGet(name, out BackupProfile? profile)
            ? Create($"Duplicate '{name}'", NameForACopyOf(name), _catalog.Names, profile, Save)
            : null;

    private Task<bool> Save(BackupProfile profile) => _catalog.SaveAsync(profile, _closing);

    private ProfileFormViewModel Create(
        string title,
        string name,
        IEnumerable<string> takenNames,
        BackupProfile profile,
        Func<BackupProfile, Task<bool>> save)
    {
        ProfileEditorViewModel editor = _createEditor();
        editor.LoadFrom(profile);

        return new ProfileFormViewModel(title, name, takenNames, editor, _dialogs, save);
    }

    /// <summary>The name a copy starts with: "… copy", then "… copy 2" and so on, whichever is free.</summary>
    private string NameForACopyOf(string name)
    {
        for (int number = 1; ; number++)
        {
            string suffix = number == 1 ? " copy" : $" copy {number}";

            // A name already as long as names get has to give up its end, or its copy could not be saved.
            string copy = name[..Math.Min(name.Length, ProfileName.MaxLength - suffix.Length)].TrimEnd() + suffix;

            if (!_catalog.Contains(copy))
            {
                return copy;
            }
        }
    }
}
