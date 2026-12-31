using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>The dialog that asks which profile to back up.</summary>
public sealed class ProfileChooserViewModel : DialogViewModel
{
    /// <summary>Creates the question.</summary>
    /// <param name="profiles">The profiles to choose from, with the current one selected.</param>
    public ProfileChooserViewModel(ProfileListViewModel profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        Profiles = profiles;
        Profiles.PropertyChanged += OnProfilesChanged;

        ChooseCommand = new RelayCommand(OnChoose, () => Profiles.Selected is not null);
    }

    /// <summary>The profiles to choose from.</summary>
    public ProfileListViewModel Profiles { get; }

    /// <summary>The name of the chosen profile, or <see langword="null"/> while none was, or when the dialog was cancelled.</summary>
    public string? Result { get; private set; }

    /// <summary>Chooses the selected profile and closes the dialog.</summary>
    public RelayCommand ChooseCommand { get; }

    private void OnChoose()
    {
        // Executing a command does not consult its CanExecute, and Enter arrives with an empty list too.
        if (Profiles.Selected is not ProfileSummary selected)
        {
            return;
        }

        Result = selected.Name;
        RequestClose();
    }

    private void OnProfilesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProfileListViewModel.Selected))
        {
            ChooseCommand.NotifyCanExecuteChanged();
        }
    }
}
