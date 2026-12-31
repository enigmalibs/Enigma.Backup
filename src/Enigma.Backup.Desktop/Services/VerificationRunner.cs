using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Backup.Core.Verification;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// Runs a verification as the user sees it: the password of an encrypted archive, the run dialog, and the
/// outcome.
/// </summary>
/// <remarks>The password is asked for here, handed to the core and forgotten.</remarks>
public sealed class VerificationRunner
{
    private readonly IVerificationService _verifications;
    private readonly IDialogService _dialogs;
    private readonly RunCoordinator _runs;

    /// <summary>Creates the runner.</summary>
    /// <param name="verifications">Checks an archive.</param>
    /// <param name="dialogs">Asks for the password.</param>
    /// <param name="runs">Runs one operation at a time and shows it in the run dialog.</param>
    public VerificationRunner(IVerificationService verifications, IDialogService dialogs, RunCoordinator runs)
    {
        ArgumentNullException.ThrowIfNull(verifications);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(runs);

        _verifications = verifications;
        _dialogs = dialogs;
        _runs = runs;
    }

    /// <summary>Checks an archive, and returns once it is over.</summary>
    /// <param name="archive">The archive.</param>
    public Task RunAsync(string archive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archive);

        return _runs.RunAsync("verification", "Checking the archive", discardsOutput: false, async (run, token) =>
        {
            // Asked before the check rather than after a first one, so that a large archive is read once.
            // Without an answer the checksum is still compared, and the outcome says what was left out.
            string? password = await _verifications.NeedsPasswordAsync(archive, token)
                ? await _dialogs.RequestPasswordAsync(PasswordPurpose.OpenArchive, Path.GetFileName(archive), token)
                : null;

            VerificationResult result = await _verifications.VerifyAsync(
                archive,
                password,
                run.CreateProgress<VerificationProgress>(ApplyProgress),
                token);

            return RunSummary.FromVerification(result);
        });
    }

    // A verification reads one file from end to end, so there is no item within it to name.
    private static void ApplyProgress(RunViewModel run, VerificationProgress progress) =>
        run.Report(
            $"Checking — {DisplayFormat.Bytes(progress.BytesProcessed)} of {DisplayFormat.Bytes(progress.TotalBytes)}",
            currentItem: null,
            progress.PercentComplete,
            isIndeterminate: false);
}
