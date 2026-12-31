using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Desktop.Services;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The Verify &amp; Restore page: check an archive against its checksum, or unpack it into a folder.
/// </summary>
/// <remarks>
/// Both are picker-driven end to end — they read nothing from any profile — and both are shown in the
/// run dialog, through the same <see cref="RunCoordinator"/> a backup uses, so only one of the three can
/// run at a time.
/// </remarks>
public sealed class VerifyRestorePageViewModel : ObservableObject
{
    private readonly RestoreRunner _restores;
    private readonly VerificationRunner _verifications;
    private readonly IFilePicker _filePicker;
    private readonly RunCoordinator _runs;

    /// <summary>Creates the page's view model.</summary>
    /// <param name="restores">Runs a restore and shows it, its questions included.</param>
    /// <param name="verifications">Checks an archive and shows it.</param>
    /// <param name="filePicker">Chooses the archive, and the folder a restore writes into.</param>
    /// <param name="runs">Says whether something is running, whichever page started it.</param>
    public VerifyRestorePageViewModel(
        RestoreRunner restores,
        VerificationRunner verifications,
        IFilePicker filePicker,
        RunCoordinator runs)
    {
        ArgumentNullException.ThrowIfNull(restores);
        ArgumentNullException.ThrowIfNull(verifications);
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(runs);

        _restores = restores;
        _verifications = verifications;
        _filePicker = filePicker;
        _runs = runs;

        _runs.PropertyChanged += OnRunsChanged;

        RestoreCommand = new AsyncRelayCommand(OnRestoreAsync, () => !_runs.IsBusy);
        VerifyCommand = new AsyncRelayCommand(OnVerifyAsync, () => !_runs.IsBusy);
    }

    /// <summary>Restores a chosen archive into a chosen folder.</summary>
    public AsyncRelayCommand RestoreCommand { get; }

    /// <summary>Checks a chosen archive against its checksum, and its encrypted blocks with the password.</summary>
    public AsyncRelayCommand VerifyCommand { get; }

    private void OnRunsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RunCoordinator.IsBusy))
        {
            RestoreCommand.NotifyCanExecuteChanged();
            VerifyCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task OnRestoreAsync()
    {
        if (await _filePicker.PickArchiveAsync("Choose the archive to restore") is string archive
            && await _filePicker.PickFolderAsync("Choose the folder to restore into") is string destination)
        {
            await _restores.RunAsync(archive, destination);
        }
    }

    private async Task OnVerifyAsync()
    {
        if (await _filePicker.PickArchiveAsync("Choose the archive to check") is string archive)
        {
            await _verifications.RunAsync(archive);
        }
    }
}
