using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Desktop.Services;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The Profiles page: the saved profiles, and what can be done to them — New…, Edit…, Duplicate…, Delete…,
/// Import… and Export….
/// </summary>
/// <remarks>
/// <para>
/// The page holds the list and the form on screen; what a button does to the store is
/// <see cref="ProfileFormFactory"/>'s and <see cref="ProfileOperations"/>'. Nothing here knows about Avalonia,
/// which is why a test can make, rename and import a profile without a window ever existing.
/// </para>
/// <para>
/// The page shows profiles as last saved. One is changed in a form of its own, and written only when the user
/// saves that. The store is read and written through the shared <see cref="ProfileCatalog"/>, so the other
/// pages show what was just written.
/// </para>
/// </remarks>
public sealed class ProfilesPageViewModel : ObservableObject
{
    private readonly ProfileFormFactory _forms;
    private readonly ProfileOperations _operations;
    private readonly IProfileDialogs _profileDialogs;

    /// <summary>The form on screen, or <see langword="null"/> when there is none.</summary>
    private ProfileFormViewModel? _form;

    /// <summary>Creates the page's view model.</summary>
    /// <param name="catalog">The profiles every page lists.</param>
    /// <param name="forms">Makes the form a profile is created, edited or copied in.</param>
    /// <param name="operations">Deletes, imports and exports a profile.</param>
    /// <param name="profileDialogs">Shows a form.</param>
    public ProfilesPageViewModel(
        ProfileCatalog catalog,
        ProfileFormFactory forms,
        ProfileOperations operations,
        IProfileDialogs profileDialogs)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(profileDialogs);

        _forms = forms;
        _operations = operations;
        _profileDialogs = profileDialogs;

        Profiles = new ProfileListViewModel(catalog);

        RefreshProfilesCommand = new AsyncRelayCommand(_operations.ReloadAsync);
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
        catalog.Reloaded += (_, _) => Profiles.Reload();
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

        _form?.Editor.Inputs.AddPaths(paths);
    }

    private Task OnNewProfileAsync() => ShowFormAsync(_forms.CreateNew());

    private async Task OnEditProfileAsync()
    {
        if (Profiles.Selected?.Name is string name && _forms.CreateForEditing(name) is ProfileFormViewModel form)
        {
            await ShowFormAsync(form);
        }
    }

    private async Task OnDuplicateProfileAsync()
    {
        if (Profiles.Selected?.Name is string name && _forms.CreateForCopy(name) is ProfileFormViewModel form)
        {
            await ShowFormAsync(form);
        }
    }

    /// <summary>Shows a form until it is finished, then selects the profile it saved, if it did.</summary>
    private async Task ShowFormAsync(ProfileFormViewModel form)
    {
        _form = form;
        try
        {
            await _profileDialogs.EditAsync(form);

            if (form.SavedName is string saved)
            {
                Profiles.Show(saved);
            }
        }
        finally
        {
            _form = null;
        }
    }

    private async Task OnDeleteProfileAsync()
    {
        if (Profiles.Selected?.Name is string name)
        {
            await _operations.DeleteAsync(name);
        }
    }

    private async Task OnImportProfileAsync()
    {
        if (await _operations.ImportAsync() is string name)
        {
            Profiles.Show(name);
        }
    }

    private async Task OnExportProfileAsync()
    {
        if (Profiles.Selected?.Name is string name)
        {
            await _operations.ExportAsync(name);
        }
    }
}
