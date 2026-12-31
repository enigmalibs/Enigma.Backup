using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Verification;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// Runs a restore as the user sees it: the password of an encrypted archive, a question first when a plain one
/// has changed since it was written, the run dialog, the questions the restore raises, and the outcome.
/// </summary>
/// <remarks>The password is asked for here, handed to the core and forgotten.</remarks>
public sealed class RestoreRunner
{
    private readonly IRestoreService _restores;
    private readonly IVerificationService _verifications;
    private readonly IDialogService _dialogs;
    private readonly RunCoordinator _runs;

    /// <summary>Creates the runner.</summary>
    /// <param name="restores">Runs a restore.</param>
    /// <param name="verifications">Says whether an archive is encrypted, and whether it has changed.</param>
    /// <param name="dialogs">Asks for the password, and what to do about a file that is there already or cannot be written.</param>
    /// <param name="runs">Runs one operation at a time and shows it in the run dialog.</param>
    public RestoreRunner(IRestoreService restores, IVerificationService verifications, IDialogService dialogs, RunCoordinator runs)
    {
        ArgumentNullException.ThrowIfNull(restores);
        ArgumentNullException.ThrowIfNull(verifications);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(runs);

        _restores = restores;
        _verifications = verifications;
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
            // Asked before anything is read rather than once the restore finds out for itself, so there is one
            // attempt at it.
            bool encrypted = await _verifications.NeedsPasswordAsync(archive, token);
            string? password = encrypted
                ? await _dialogs.RequestPasswordAsync(PasswordPurpose.OpenArchive, Path.GetFileName(archive), token)
                : null;

            if (encrypted && password is null)
            {
                return RunSummary.Cancelled("restore", discarded: false);
            }

            // An encrypted archive needs no such question: each of its blocks proves itself before it is written.
            bool changed = !encrypted && await HasChangedAsync(archive, run, token);
            if (changed && !await ConfirmChangedAsync(archive, token))
            {
                return RunSummary.Cancelled("restore", discarded: false);
            }

            RestoreResult result = await _restores.RestoreAsync(
                archive,
                destination,
                password,
                new DialogRestoreConflictHandler(_dialogs),
                new DialogBackupErrorHandler(_dialogs),
                run.CreateProgress<RestoreProgress>(ApplyProgress),
                token);

            return RunSummary.FromRestore(result, changed);
        });
    }

    private async Task<bool> HasChangedAsync(string archive, RunContext run, CancellationToken cancellationToken) =>
        await _verifications.CompareChecksumAsync(
            archive,
            run.CreateProgress<VerificationProgress>(static (shown, progress) => shown.ReportReading("Comparing the archive with its checksum", progress)),
            cancellationToken) == VerificationOutcome.HashMismatch;

    private Task<bool> ConfirmChangedAsync(string archive, CancellationToken cancellationToken) =>
        _dialogs.ConfirmAsync(
            "The archive has changed",
            $"'{Path.GetFileName(archive)}' does not match its checksum file: it was damaged or changed after it was written. " +
            "Some of the files it restores may be wrong, and the restore may stop before the end.",
            "Restore anyway",
            cancellationToken);

    private static void ApplyProgress(RunViewModel run, RestoreProgress progress) =>
        run.Report(
            $"Restoring — {DisplayFormat.Count(progress.FilesRestored, "file", "files")}, " +
            $"{DisplayFormat.Bytes(progress.BytesRestored)} written",
            progress.CurrentPath,
            progress.PercentComplete,
            isIndeterminate: false);
}
