using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Microsoft.Extensions.Hosting;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The Profiles page: the saved profiles, and what can be done to them — New…, Edit…, Duplicate…, Delete…,
/// Import… and Export….
/// </summary>
/// <remarks>
/// <para>
/// Nothing here knows about Avalonia. Files are chosen through <see cref="IFilePicker"/>, questions are asked
/// through <see cref="IDialogService"/> and a profile is edited through <see cref="IProfileDialogs"/>, which is
/// why a test can make, rename and import a profile without a window ever existing.
/// </para>
/// <para>
/// The page shows profiles as last saved. One is changed in a form of its own, and written only when the user
/// saves that. The store is read and written through the shared <see cref="ProfileCatalog"/>, so the other
/// pages show what was just written.
/// </para>
/// </remarks>
public sealed class ProfilesPageViewModel : ObservableObject
{
    private readonly ProfileCatalog _catalog;
    private readonly Func<ProfileEditorViewModel> _createEditor;
    private readonly IFilePicker _filePicker;
    private readonly IDialogService _dialogs;
    private readonly IProfileDialogs _profileDialogs;

    /// <summary>Cancelled as the app closes, so that a store that has stalled holds nothing up.</summary>
    private readonly CancellationToken _closing;

    /// <summary>The form on screen, or <see langword="null"/> when there is none.</summary>
    private ProfileFormViewModel? _form;

    /// <summary>Creates the page's view model.</summary>
    /// <param name="catalog">The profiles every page lists, which this one changes.</param>
    /// <param name="createEditor">Makes the editor of a form: the working copy of the profile being edited.</param>
    /// <param name="filePicker">Chooses the file a profile is imported from or exported to.</param>
    /// <param name="dialogs">Asks for confirmations.</param>
    /// <param name="profileDialogs">Shows the form a profile is edited in.</param>
    /// <param name="lifetime">Says when the app closes, which stops whatever the store is still doing.</param>
    public ProfilesPageViewModel(
        ProfileCatalog catalog,
        Func<ProfileEditorViewModel> createEditor,
        IFilePicker filePicker,
        IDialogService dialogs,
        IProfileDialogs profileDialogs,
        IHostApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(createEditor);
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(profileDialogs);
        ArgumentNullException.ThrowIfNull(lifetime);

        _catalog = catalog;
        _createEditor = createEditor;
        _filePicker = filePicker;
        _dialogs = dialogs;
        _profileDialogs = profileDialogs;
        _closing = lifetime.ApplicationStopping;

        Profiles = new ProfileListViewModel(catalog);

        RefreshProfilesCommand = new AsyncRelayCommand(() => _catalog.ReloadAsync(_closing));
        NewProfileCommand = new AsyncRelayCommand(OnNewProfileAsync);
        EditProfileCommand = new AsyncRelayCommand(OnEditProfileAsync, () => HasSelectedProfile);
        DuplicateProfileCommand = new AsyncRelayCommand(OnDuplicateProfileAsync, () => HasSelectedProfile);
        DeleteProfileCommand = new AsyncRelayCommand(OnDeleteProfileAsync, () => HasSelectedProfile);
        ImportProfileCommand = new AsyncRelayCommand(OnImportProfileAsync);
        ExportProfileCommand = new AsyncRelayCommand(OnExportProfileAsync, () => HasSelectedProfile);

        Profiles.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ProfileListViewModel.Selected))
            {
                EditProfileCommand.NotifyCanExecuteChanged();
                DuplicateProfileCommand.NotifyCanExecuteChanged();
                DeleteProfileCommand.NotifyCanExecuteChanged();
                ExportProfileCommand.NotifyCanExecuteChanged();
            }
        };
        _catalog.Reloaded += (_, _) => Profiles.Reload();
    }

    /// <summary>The saved profiles; the selected one is what the page's buttons work on.</summary>
    public ProfileListViewModel Profiles { get; }

    /// <summary>Whether a drop has somewhere to land: only a form that is open has a list to add to.</summary>
    public bool AcceptsDrops => _form is not null;

    /// <summary>Re-reads the profile store; run once when the window opens.</summary>
    public AsyncRelayCommand RefreshProfilesCommand { get; }

    /// <summary>Opens an empty form.</summary>
    public AsyncRelayCommand NewProfileCommand { get; }

    /// <summary>Opens the selected profile in a form, where its name can be changed too.</summary>
    public AsyncRelayCommand EditProfileCommand { get; }

    /// <summary>Opens a form on a copy of the selected profile, under a name that is not taken.</summary>
    public AsyncRelayCommand DuplicateProfileCommand { get; }

    /// <summary>Deletes the selected profile, after confirming it.</summary>
    public AsyncRelayCommand DeleteProfileCommand { get; }

    /// <summary>Copies a profile file from anywhere on disk into the store.</summary>
    public AsyncRelayCommand ImportProfileCommand { get; }

    /// <summary>Writes the selected profile out to a file anywhere on disk.</summary>
    public AsyncRelayCommand ExportProfileCommand { get; }

    private bool HasSelectedProfile => Profiles.Selected is not null;

    /// <summary>
    /// Adds paths dropped onto the window to the profile in the form — the drag-and-drop half of "add file /
    /// add folder". Without a form there is no profile to add to, and nothing happens.
    /// </summary>
    /// <param name="paths">The dropped paths.</param>
    public void AddDroppedInputs(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        _form?.Editor.AddInputs(paths);
    }

    private Task OnNewProfileAsync() =>
        ShowFormAsync("New profile", string.Empty, _catalog.Names, new BackupProfile(), Save);

    private async Task OnEditProfileAsync()
    {
        if (Profiles.Selected?.Name is string name && _catalog.TryGet(name, out BackupProfile? profile))
        {
            // Its own name is not taken: a profile keeps it unless the user changes it.
            IEnumerable<string> others = _catalog.Names.Where(other => !string.Equals(other, name, StringComparison.OrdinalIgnoreCase));

            await ShowFormAsync($"Edit '{name}'", name, others, profile, edited => _catalog.UpdateAsync(name, edited, _closing));
        }
    }

    private async Task OnDuplicateProfileAsync()
    {
        if (Profiles.Selected?.Name is string name && _catalog.TryGet(name, out BackupProfile? profile))
        {
            await ShowFormAsync($"Duplicate '{name}'", NameForACopyOf(name), _catalog.Names, profile, Save);
        }
    }

    private Task<bool> Save(BackupProfile profile) => _catalog.SaveAsync(profile, _closing);

    /// <summary>Shows a form until it is finished, then selects the profile it saved, if it did.</summary>
    private async Task ShowFormAsync(
        string title,
        string name,
        IEnumerable<string> takenNames,
        BackupProfile profile,
        Func<BackupProfile, Task<bool>> save)
    {
        ProfileEditorViewModel editor = _createEditor();
        editor.LoadFrom(profile);

        _form = new ProfileFormViewModel(title, name, takenNames, editor, _dialogs, save);
        try
        {
            await _profileDialogs.EditAsync(_form);

            if (_form.SavedName is string saved)
            {
                Profiles.Show(saved);
            }
        }
        finally
        {
            _form = null;
        }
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

    private async Task OnDeleteProfileAsync()
    {
        if (Profiles.Selected?.Name is not string name)
        {
            return;
        }

        bool confirmed = await _dialogs.ConfirmAsync(
            "Delete the profile",
            $"Delete the profile '{name}'? The archives it has already produced are left where they are.",
            "Delete");

        if (confirmed)
        {
            await _catalog.DeleteAsync(name, _closing);
        }
    }

    private async Task OnImportProfileAsync()
    {
        if (await _filePicker.PickProfileToImportAsync() is string path
            && await _catalog.ImportAsync(path, _closing) is string name)
        {
            Profiles.Show(name);
        }
    }

    private async Task OnExportProfileAsync()
    {
        if (Profiles.Selected?.Name is string name
            && await _filePicker.PickProfileExportPathAsync($"{name}.json") is string path)
        {
            await _catalog.ExportAsync(name, path, _closing);
        }
    }
}
