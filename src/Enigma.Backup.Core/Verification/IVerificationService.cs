using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Core.Verification;

/// <summary>
/// Checks an archive on demand, long after the backup ran: against the <c>.sha256</c> sidecar written beside it,
/// and by reading its contents to the end, exactly as a restore would, without writing anything.
/// </summary>
public interface IVerificationService
{
    /// <summary>
    /// Tells, from the first bytes of <paramref name="archivePath"/>, whether checking all of it takes a
    /// password.
    /// </summary>
    /// <remarks>
    /// Asked first, it saves a caller who can prompt from reading a large archive twice: once to hear that
    /// a password is needed, and again with it.
    /// </remarks>
    /// <param name="archivePath">The archive to look at.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns><see langword="true"/> when <see cref="VerifyAsync"/> would use a password.</returns>
    /// <exception cref="FileNotFoundException">The archive does not exist.</exception>
    /// <exception cref="OperationCanceledException">The read was cancelled.</exception>
    Task<bool> NeedsPasswordAsync(string archivePath, CancellationToken cancellationToken = default);

    /// <summary>Verifies <paramref name="archivePath"/>.</summary>
    /// <param name="archivePath">The archive to check.</param>
    /// <param name="password">
    /// The password for an encrypted archive, prompted for this check only. The sidecar comparison
    /// does not need it — it reads the file exactly as it is on disk — but without it the archive's
    /// contents cannot be read, and the check reports
    /// <see cref="VerificationOutcome.PasswordRequired"/>.
    /// </param>
    /// <param name="progress">Receives progress reports; may be <see langword="null"/>.</param>
    /// <param name="cancellationToken">Cancels the verification.</param>
    /// <returns>What the verification found; a mismatch is a result, not an exception.</returns>
    /// <exception cref="FileNotFoundException">The archive does not exist.</exception>
    /// <exception cref="OperationCanceledException">The verification was cancelled.</exception>
    Task<VerificationResult> VerifyAsync(
        string archivePath,
        string? password = null,
        IProgress<VerificationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Compares <paramref name="archivePath"/> with its checksum file and does nothing else — what is worth
    /// knowing before an archive that cannot authenticate itself is restored.
    /// </summary>
    /// <param name="archivePath">The archive to check.</param>
    /// <param name="progress">Receives progress reports; may be <see langword="null"/>.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>
    /// <see cref="VerificationOutcome.Succeeded"/>, <see cref="VerificationOutcome.HashMismatch"/>,
    /// <see cref="VerificationOutcome.SidecarMissing"/> or <see cref="VerificationOutcome.SidecarUnreadable"/>.
    /// </returns>
    /// <exception cref="FileNotFoundException">The archive does not exist.</exception>
    /// <exception cref="OperationCanceledException">The check was cancelled.</exception>
    Task<VerificationOutcome> CompareChecksumAsync(
        string archivePath,
        IProgress<VerificationProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
