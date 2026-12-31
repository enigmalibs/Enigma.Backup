using System;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// Runs a backup as the user sees it: the password of an encrypted one, the run dialog, the questions a file
/// that cannot be read raises, and the outcome.
/// </summary>
/// <remarks>
/// The password is asked for here, handed to the core and forgotten. Nothing here knows about Avalonia: every
/// question goes through <see cref="IDialogService"/>.
/// </remarks>
public sealed class BackupRunner
{
    private readonly IBackupService _backups;
    private readonly IDialogService _dialogs;

    /// <summary>Creates the runner.</summary>
    /// <param name="backups">Runs a backup.</param>
    /// <param name="dialogs">Asks for the password, and what to do about a file that cannot be read.</param>
    /// <param name="runs">Runs one operation at a time and shows it in the run dialog.</param>
    public BackupRunner(IBackupService backups, IDialogService dialogs, RunCoordinator runs)
    {
        ArgumentNullException.ThrowIfNull(backups);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(runs);

        _backups = backups;
        _dialogs = dialogs;
        Runs = runs;
    }

    /// <summary>What the backup runs through, shared with every other kind of run: it says whether one is going.</summary>
    public RunCoordinator Runs { get; }

    /// <summary>Backs up a profile, and returns once it is over.</summary>
    /// <param name="profile">What to back up, under the name its archive starts with.</param>
    /// <returns><see langword="false"/> when it was not started, because it encrypts and no password was given.</returns>
    public async Task<bool> RunAsync(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        string? password = null;
        if (profile.Encrypt)
        {
            password = await _dialogs.RequestPasswordAsync(PasswordPurpose.ProtectNewArchive, profile.Name);

            // No password, no archive: an encrypting backup has nothing to fall back to.
            if (password is null)
            {
                return false;
            }
        }

        await Runs.RunAsync("backup", "Backing up", discardsOutput: true, async (run, token) =>
        {
            IProgress<BackupProgress> progress = run.CreateProgress<BackupProgress>(ApplyProgress);
            DialogBackupErrorHandler errors = new(_dialogs);

            BackupResult result = await _backups.RunAsync(profile, password, errors, progress, token);

            return RunSummary.FromBackup(result);
        });

        return true;
    }

    private static void ApplyProgress(RunViewModel run, BackupProgress progress)
    {
        string status = progress.Phase switch
        {
            BackupPhase.Scanning => "Scanning the inputs…",
            BackupPhase.Finishing => "Waiting for the disk to take the last of it…",
            BackupPhase.Completed => "Done",
            _ => $"Archiving — {DisplayFormat.Bytes(progress.BytesProcessed)} of {DisplayFormat.Bytes(progress.TotalBytes)}, " +
                 $"{DisplayFormat.Count(progress.FilesProcessed, "file", "files")} done",
        };

        run.Report(status, progress.CurrentPath, progress.PercentComplete, progress.Phase is BackupPhase.Scanning or BackupPhase.Finishing);
    }
}
