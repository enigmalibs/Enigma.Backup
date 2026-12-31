using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// Streams an archive produced by <see cref="Backups.IBackupService"/> back out into a directory.
/// </summary>
public interface IRestoreService
{
    /// <summary>Restores <paramref name="archivePath"/> into <paramref name="destinationDirectory"/>.</summary>
    /// <param name="archivePath">The archive to read; its format is taken from its contents, not its name.</param>
    /// <param name="destinationDirectory">The directory to write into; created when it does not exist.</param>
    /// <param name="password">
    /// The password for an encrypted archive, prompted for this restore only. Never stored, logged or
    /// cached; ignored for an unencrypted archive.
    /// </param>
    /// <param name="conflictHandler">
    /// Asked about every file that already exists (Skip / Overwrite / Abort). An "apply to all" answer
    /// holds for the rest of the restore.
    /// </param>
    /// <param name="errorHandler">
    /// Asked about every file or folder the destination does not take (Skip / Retry / Abort). A file that
    /// fails half-way is retried from where it stopped. What fails in the archive itself is never asked about:
    /// it ends the restore.
    /// </param>
    /// <param name="progress">Receives progress reports; may be <see langword="null"/>.</param>
    /// <param name="cancellationToken">
    /// Cancels the restore. Unlike a backup, what has already been written stays: the destination is
    /// the user's own directory, not a file this restore owns.
    /// </param>
    /// <returns>The end-of-run summary.</returns>
    /// <remarks>
    /// A restore that ends early deletes the one file it had not finished. If that fails, the exception it
    /// ends with says so in <c>LeftoverFile</c> (<see cref="LeftoverFileExtensions"/>).
    /// </remarks>
    /// <exception cref="ArchiveFormatException">The file is not a readable archive.</exception>
    /// <exception cref="EncryptedArchiveException">The archive is encrypted and the password is missing or wrong, or the container is damaged.</exception>
    /// <exception cref="OperationCanceledException">The restore was cancelled.</exception>
    Task<RestoreResult> RestoreAsync(
        string archivePath,
        string destinationDirectory,
        string? password,
        IRestoreConflictHandler conflictHandler,
        IBackupErrorHandler errorHandler,
        IProgress<RestoreProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
