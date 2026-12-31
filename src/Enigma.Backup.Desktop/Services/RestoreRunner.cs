using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// Runs a restore as the user sees it: the password of an encrypted archive, the run dialog, the questions it
/// raises, and the outcome.
/// </summary>
/// <remarks>The password is asked for here, handed to the core and forgotten.</remarks>
public sealed class RestoreRunner
{
    private readonly IRestoreService _restores;
    private readonly IDialogService _dialogs;
    private readonly RunCoordinator _runs;

    /// <summary>Creates the runner.</summary>
    /// <param name="restores">Runs a restore.</param>
    /// <param name="dialogs">Asks for the password, and what to do about a file that is there already or cannot be written.</param>
    /// <param name="runs">Runs one operation at a time and shows it in the run dialog.</param>
    public RestoreRunner(IRestoreService restores, IDialogService dialogs, RunCoordinator runs)
    {
        ArgumentNullException.ThrowIfNull(restores);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(runs);

        _restores = restores;
        _dialogs = dialogs;
        _runs = runs;
    }

    /// <summary>Restores an archive into a folder, and returns once it is over.</summary>
    /// <param name="archive">The archive.</param>
    /// <param name="destination">The folder its contents go into.</param>
    public Task RunAsync(string archive, string destination)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archive);
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);

        return _runs.RunAsync("restore", "Restoring", discardsOutput: false, async (run, token) =>
        {
            IProgress<RestoreProgress> progress = run.CreateProgress<RestoreProgress>(ApplyProgress);
            DialogRestoreConflictHandler conflicts = new(_dialogs);
            DialogBackupErrorHandler errors = new(_dialogs);
            string? password = null;

            while (true)
            {
                try
                {
                    RestoreResult result = await _restores.RestoreAsync(archive, destination, password, conflicts, errors, progress, token);

                    return RunSummary.FromRestore(result);
                }
                catch (EncryptedArchiveException exception)
                    when (exception.Problem == EncryptedArchiveProblem.PasswordRequired && password is null)
                {
                    // Whether an archive is encrypted is a property of the file, not of its name, so
                    // the archive itself is what asks — and it asks before anything has been written.
                    password = await _dialogs.RequestPasswordAsync(PasswordPurpose.OpenArchive, Path.GetFileName(archive), token);

                    if (password is null)
                    {
                        return RunSummary.Cancelled("restore", discarded: false);
                    }
                }
            }
        });
    }

    private static void ApplyProgress(RunViewModel run, RestoreProgress progress) =>
        run.Report(
            $"Restoring — {DisplayFormat.Count(progress.FilesRestored, "file", "files")}, " +
            $"{DisplayFormat.Bytes(progress.BytesRestored)} written",
            progress.CurrentPath,
            progress.PercentComplete,
            isIndeterminate: false);
}
