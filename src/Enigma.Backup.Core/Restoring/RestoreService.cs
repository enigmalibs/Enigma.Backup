using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// The streaming <see cref="IRestoreService"/>: <c>file → [decrypt] → decompress → untar →
/// destination</c>, one entry at a time, in the order they were written — or straight out of the entry
/// table when the file is a zip.
/// </summary>
/// <remarks>
/// <para>
/// What the archive is, is decided by its leading bytes rather than its name, so a renamed archive
/// still restores and a file that only looks like one is refused before anything is written. An
/// encrypted archive says which compression it holds in the same way, once it has been opened.
/// </para>
/// <para>
/// A zip is read as a second source of the same entries, not as a second restore: the name check, the
/// conflict question, the timestamps and the progress are the code the tar path uses. What zip does not
/// carry, it does not get — there are no Unix modes in one, and there is never a password.
/// </para>
/// <para>
/// Nothing is written to disk before it has been authenticated: a chunk of an encrypted archive is
/// only handed to the decompressor after its GCM tag has verified, so a tampered archive fails before
/// its contents reach the destination.
/// </para>
/// <para>
/// Entry names are checked before they are used: a <c>..</c> segment or, on Windows, a hidden separator
/// would let an archive write outside the directory the user picked. Such an entry is never written; it
/// is listed as left out, and the rest of the archive is restored.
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

    /// <summary>Creates a restore service.</summary>
    /// <param name="timeProvider">Measures how long a restore took.</param>
    /// <param name="keyDerivation">Turns a password into the key of an encrypted archive.</param>
    public RestoreService(TimeProvider timeProvider, IKeyDerivation keyDerivation)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(keyDerivation);

        _timeProvider = timeProvider;
        _keyDerivation = keyDerivation;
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
        Directory.CreateDirectory(destinationRoot);

        RestoreState state = new()
        {
            DestinationRoot = destinationRoot,
            Policy = new RestoreConflictPolicy(conflictHandler),
            Errors = new ErrorDecisionPolicy(errorHandler),
            Progress = progress,
        };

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
                    await RestoreFromZipAsync(archive, archivePath, state, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await RestoreFromTarAsync(archive, archivePath, layer, password, state, cancellationToken).ConfigureAwait(false);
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

        EntryRestorer.ApplyDirectoryMetadata(state);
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

    /// <summary>Reads a compressed — and possibly encrypted — tar stream.</summary>
    private async Task RestoreFromTarAsync(
        FileStream archive,
        string archivePath,
        ArchiveLayer layer,
        string? password,
        RestoreState state,
        CancellationToken cancellationToken)
    {
        await using CountingReadStream counting = new(archive);
        state.BytesConsumed = () => counting.BytesRead;

        Ebk1DecryptStream? decryptor = null;
        Stream? payload = null;

        try
        {
            if (layer == ArchiveLayer.Ebk1)
            {
                if (string.IsNullOrEmpty(password))
                {
                    throw new EncryptedArchiveException(
                        EncryptedArchiveProblem.PasswordRequired,
                        $"'{Path.GetFileName(archivePath)}' is encrypted, so its password is needed to restore it.");
                }

                decryptor = await Ebk1DecryptStream.CreateAsync(counting, password, _keyDerivation, leaveOpen: true, cancellationToken).ConfigureAwait(false);
                (layer, payload) = await ArchiveFormatDetector.DetectForwardOnlyAsync(decryptor, cancellationToken).ConfigureAwait(false);

                if (layer is ArchiveLayer.Ebk1 or ArchiveLayer.Zip)
                {
                    // Nothing this application writes puts either inside a container, and guessing at a
                    // file it did not produce is worse than saying so.
                    throw new ArchiveFormatException(
                        $"'{Path.GetFileName(archivePath)}' holds another archive instead of a compressed tar stream, which this application does not produce.");
                }
            }

            await using Stream decompressor = CompressionStreams.CreateDecompressor(payload ?? (Stream)counting, layer);

            try
            {
                await ReadTarEntriesAsync(decompressor, state, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (CompressionStreams.IsCorruptData(exception))
            {
                // A file that was cut short, or whose bytes rotted, fails somewhere inside the
                // decompressor or the tar reader. Whatever had already been restored stays.
                throw Damaged(archivePath, exception);
            }
        }
        finally
        {
            if (payload is not null)
            {
                await payload.DisposeAsync().ConfigureAwait(false);
            }

            if (decryptor is not null)
            {
                await decryptor.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private static async Task ReadTarEntriesAsync(Stream decompressed, RestoreState state, CancellationToken cancellationToken)
    {
        await using TarReader reader = new(decompressed, leaveOpen: true);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            TarEntry? entry = await reader.GetNextEntryAsync(copyData: false, cancellationToken).ConfigureAwait(false);

            if (entry is null)
            {
                // The tar ends here, but the streams around it do not: gzip's checksum, Zstandard's epilogue
                // and the encrypted container's end marker all come after it, and each is only checked by
                // whoever reads that far. An archive cut short in between is damaged, not complete.
                await decompressed.CopyToAsync(Stream.Null, cancellationToken).ConfigureAwait(false);

                return;
            }

            if (!ArchiveEntryPath.TryResolve(state.DestinationRoot, entry.Name, out string destinationPath))
            {
                state.Skipped.Add(RefusedEntry(entry.Name));
                continue;
            }

            ArchivedEntry archived = new(entry.Name, entry.Length, entry.ModificationTime, entry.Mode);

            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    await EntryRestorer.RestoreDirectoryAsync(archived, destinationPath, state, cancellationToken).ConfigureAwait(false);
                    break;

                case TarEntryType.RegularFile:
                case TarEntryType.V7RegularFile:
                case TarEntryType.ContiguousFile:
                    await EntryRestorer.RestoreFileAsync(archived, entry.DataStream, destinationPath, state, cancellationToken).ConfigureAwait(false);
                    break;

                default:
                    // Only files and directories are ever written by this application; a link or a
                    // device node comes from a foreign archive and is reported rather than guessed at.
                    state.Skipped.Add(new SkippedEntry(
                        entry.Name,
                        $"'{entry.Name}' is a {entry.EntryType} entry, which is not restored."));
                    break;
            }

            if (state.Outcome == RestoreOutcome.Aborted)
            {
                return;
            }
        }
    }

    /// <summary>Reads a plain zip archive, entry by entry, in the order its table lists them.</summary>
    /// <remarks>
    /// Progress counts the compressed size of the entries taken so far rather than the file position: a
    /// zip is opened by seeking to its central directory at the very end, so the position is already at
    /// 100% before a single byte has been restored.
    /// </remarks>
    private static async Task RestoreFromZipAsync(
        FileStream archive,
        string archivePath,
        RestoreState state,
        CancellationToken cancellationToken)
    {
        long consumed = 0;
        state.BytesConsumed = () => consumed;

        try
        {
            await using ZipArchive zip = await ZipArchive.CreateAsync(
                archive,
                ZipArchiveMode.Read,
                leaveOpen: true,
                entryNameEncoding: null,
                cancellationToken).ConfigureAwait(false);

            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!ArchiveEntryPath.TryResolve(state.DestinationRoot, entry.FullName, out string destinationPath))
                {
                    state.Skipped.Add(RefusedEntry(entry.FullName));
                    consumed += entry.CompressedLength;
                    continue;
                }

                // No Unix mode: a zip has nowhere to record one, so nothing is applied rather than a
                // default being invented.
                ArchivedEntry archived = new(entry.FullName, entry.Length, entry.LastWriteTime, UnixFileMode.None);

                if (IsDirectory(entry))
                {
                    await EntryRestorer.RestoreDirectoryAsync(archived, destinationPath, state, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await using Stream data = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);

                    await EntryRestorer.RestoreFileAsync(archived, data, destinationPath, state, cancellationToken).ConfigureAwait(false);
                }

                consumed += entry.CompressedLength;

                if (state.Outcome == RestoreOutcome.Aborted)
                {
                    return;
                }
            }
        }
        catch (Exception exception) when (CompressionStreams.IsCorruptData(exception))
        {
            throw Damaged(archivePath, exception);
        }
    }

    /// <summary>
    /// Whether a zip entry is a folder. The trailing slash is the only thing that says so, which .NET
    /// reflects by leaving such an entry's short name empty.
    /// </summary>
    /// <param name="entry">The entry to classify.</param>
    private static bool IsDirectory(ZipArchiveEntry entry) =>
        entry.FullName.EndsWith('/') || string.IsNullOrEmpty(entry.Name);

    /// <summary>What is said about an entry whose name is no path inside the destination.</summary>
    private static SkippedEntry RefusedEntry(string entryName) =>
        new(entryName, $"'{entryName}' is not a name that can be restored inside the destination folder, so it was left out.");

    /// <summary>The report for an archive whose bytes ran out or did not say what they claimed.</summary>
    private static ArchiveFormatException Damaged(string archivePath, Exception exception) =>
        new(
            $"'{Path.GetFileName(archivePath)}' is damaged or incomplete and could not be read to the end: {exception.Message}",
            exception);
}
