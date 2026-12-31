using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// The streaming <see cref="IRestoreService"/>: <c>file → [decrypt] → decompress → untar →
/// destination</c>, one entry at a time, in the order they were written — or straight out of the entry
/// table when the file is a zip. <see cref="ArchiveReader"/> reads, <see cref="EntryRestorer"/> writes.
/// </summary>
/// <remarks>
/// <para>
/// What the archive is, is decided by its leading bytes rather than its name, so a renamed archive
/// still restores and a file that only looks like one is refused before anything is written. An
/// encrypted archive says which compression it holds in the same way, once it has been opened.
/// </para>
/// <para>
/// Nothing is written to disk before it has been authenticated: a chunk of an encrypted archive is
/// only handed to the decompressor after its GCM tag has verified, so a tampered archive fails before
/// its contents reach the destination.
/// </para>
/// <para>
/// A file only gets its real name once it is complete: it is written under a temporary name in the same
/// folder and then moved into place, so a restore that stops part-way never leaves half a file, and never
/// costs the user the one that was already there.
/// </para>
/// <para>
/// A file or folder the destination does not take is a question for the error handler, and costs that one
/// entry at most. A failure of the archive itself is not: past that point nothing in it can be trusted.
/// </para>
/// <para>
/// Directory timestamps and modes are applied last, deepest first — writing a file into a directory
/// updates that directory's timestamp, and a read-only directory cannot be written into at all.
/// </para>
/// </remarks>
public sealed class RestoreService : IRestoreService
{
    private readonly TimeProvider _timeProvider;
    private readonly IKeyDerivation _keyDerivation;
    private readonly IRestoreFileSystem _files;

    /// <summary>Creates a restore service.</summary>
    /// <param name="timeProvider">Measures how long a restore took.</param>
    /// <param name="keyDerivation">Turns a password into the key of an encrypted archive.</param>
    /// <param name="files">Where the files go.</param>
    public RestoreService(TimeProvider timeProvider, IKeyDerivation keyDerivation, IRestoreFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(keyDerivation);
        ArgumentNullException.ThrowIfNull(files);

        _timeProvider = timeProvider;
        _keyDerivation = keyDerivation;
        _files = files;
    }

    /// <inheritdoc />
    public async Task<RestoreResult> RestoreAsync(
        string archivePath,
        string destinationDirectory,
        string? password,
        IRestoreConflictHandler conflictHandler,
        IBackupErrorHandler errorHandler,
        IProgress<RestoreProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);
        ArgumentNullException.ThrowIfNull(conflictHandler);
        ArgumentNullException.ThrowIfNull(errorHandler);

        long startedAt = _timeProvider.GetTimestamp();

        // Checked up front so a missing archive reads the same whether or not its folder is still
        // there, instead of surfacing as a DirectoryNotFoundException the user cannot act on.
        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException($"The archive '{archivePath}' does not exist.", archivePath);
        }

        string destinationRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destinationDirectory));
        _files.CreateDirectory(destinationRoot);

        RestoreState state = new()
        {
            DestinationRoot = destinationRoot,
            Policy = new RestoreConflictPolicy(conflictHandler),
            Errors = new ErrorDecisionPolicy(errorHandler),
            Progress = progress,
        };

        EntryRestorer restorer = new(_files, state);

        FileStreamOptions options = new()
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            BufferSize = RestoreState.BufferSize,
        };

        await using (FileStream archive = new(archivePath, options))
        {
            state.ArchiveBytes = archive.Length;

            ArchiveLayer layer = await ArchiveFormatDetector.DetectAsync(archive, cancellationToken).ConfigureAwait(false);

            try
            {
                if (layer == ArchiveLayer.Zip)
                {
                    // Counted in the compressed size of the entries taken so far: a zip is opened by seeking to
                    // its very end, so the position in the file is no measure.
                    long consumed = 0;
                    state.BytesConsumed = () => consumed;

                    await ArchiveReader.ReadZipAsync(archive, archivePath, restorer, read => consumed += read, cancellationToken)
                        .ConfigureAwait(false);
                }
                else
                {
                    await using CountingReadStream counting = new(archive);
                    state.BytesConsumed = () => counting.BytesRead;

                    await ArchiveReader.ReadTarAsync(counting, archivePath, layer, password, _keyDerivation, restorer, cancellationToken)
                        .ConfigureAwait(false);
                }
            }
            catch (BackupAbortedException exception)
            {
                // An answer like the Abort of a conflict, so it ends the same way: what is there stays.
                state.Outcome = RestoreOutcome.Aborted;

                if (exception.LeftoverFile is string leftover)
                {
                    state.AddLeftover(leftover);
                }
            }
        }

        restorer.ApplyDirectoryMetadata();
        state.CurrentPath = null;
        state.Report();

        return new RestoreResult
        {
            ArchivePath = archivePath,
            DestinationDirectory = destinationRoot,
            Outcome = state.Outcome,
            FileCount = state.FileCount,
            DirectoryCount = state.Directories.Count,
            BytesRestored = state.BytesRestored,
            Duration = _timeProvider.GetElapsedTime(startedAt),
            Skipped = state.Skipped,
            Warnings = state.BuildWarnings(),
        };
    }
}
