using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Archiving;

/// <summary>
/// Reads an archive from its first entry to its last — <c>file → [decrypt] → decompress → untar</c>, or straight
/// out of the entry table of a zip — and hands each entry to a visitor.
/// </summary>
/// <remarks>
/// <para>
/// A restore and a check of an archive's contents both read through here, which is the point: a check that read an
/// archive in a way of its own would prove nothing about whether it can be restored.
/// </para>
/// <para>
/// A zip is a second source of the same entries. What it does not carry, it does not get: there are no Unix modes
/// in one, and there is never a password.
/// </para>
/// <para>
/// Entry names are checked before a visitor sees them: a <c>..</c> segment or, on Windows, a hidden separator would
/// let an archive write outside the directory the user picked. Such an entry is left out, and the rest is read.
/// </para>
/// </remarks>
internal static class ArchiveReader
{
    /// <summary>Reads a compressed — and possibly encrypted — tar stream.</summary>
    /// <param name="source">The archive, at its first byte.</param>
    /// <param name="archivePath">The archive's file, for what is said about it.</param>
    /// <param name="layer">What <see cref="ArchiveFormatDetector"/> found it to be.</param>
    /// <param name="password">Its password; <see langword="null"/> when it has none, or it is not known.</param>
    /// <param name="keyDerivation">Turns the password into the key.</param>
    /// <param name="visitor">Takes the entries.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <exception cref="ArchiveFormatException">The archive is damaged or incomplete, or not one of this application's.</exception>
    /// <exception cref="EncryptedArchiveException">It is encrypted, and does not open.</exception>
    public static async Task ReadTarAsync(
        Stream source,
        string archivePath,
        ArchiveLayer layer,
        string? password,
        IKeyDerivation keyDerivation,
        IArchiveVisitor visitor,
        CancellationToken cancellationToken)
    {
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

                decryptor = await Ebk1DecryptStream.CreateAsync(source, password, keyDerivation, leaveOpen: true, cancellationToken).ConfigureAwait(false);
                (layer, payload) = await ArchiveFormatDetector.DetectForwardOnlyAsync(decryptor, cancellationToken).ConfigureAwait(false);

                if (layer is ArchiveLayer.Ebk1 or ArchiveLayer.Zip)
                {
                    // Nothing this application writes puts either inside a container, and guessing at a
                    // file it did not produce is worse than saying so.
                    throw new ArchiveFormatException(
                        $"'{Path.GetFileName(archivePath)}' holds another archive instead of a compressed tar stream, which this application does not produce.");
                }
            }

            await using Stream decompressor = CompressionStreams.CreateDecompressor(payload ?? source, layer);

            try
            {
                await ReadTarEntriesAsync(decompressor, visitor, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (CompressionStreams.IsCorruptData(exception))
            {
                // A file that was cut short, or whose bytes rotted, fails somewhere inside the
                // decompressor or the tar reader.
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

    private static async Task ReadTarEntriesAsync(Stream decompressed, IArchiveVisitor visitor, CancellationToken cancellationToken)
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

            if (!ArchiveEntryPath.TryResolve(visitor.Root, entry.Name, out string path))
            {
                visitor.LeaveOut(RefusedEntry(entry.Name));
                continue;
            }

            ArchivedEntry archived = new(entry.Name, entry.Length, entry.ModificationTime, entry.Mode);

            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    await visitor.VisitDirectoryAsync(archived, path, cancellationToken).ConfigureAwait(false);
                    break;

                case TarEntryType.RegularFile:
                case TarEntryType.V7RegularFile:
                case TarEntryType.ContiguousFile:
                    await visitor.VisitFileAsync(archived, entry.DataStream, path, cancellationToken).ConfigureAwait(false);
                    break;

                default:
                    // Only files and directories are ever written by this application; a link or a
                    // device node comes from a foreign archive and is reported rather than guessed at.
                    visitor.LeaveOut(new SkippedEntry(
                        entry.Name,
                        $"'{entry.Name}' is a {entry.EntryType} entry, which is not restored."));
                    break;
            }

            if (visitor.IsStopped)
            {
                return;
            }
        }
    }

    /// <summary>Reads a plain zip archive, entry by entry, in the order its table lists them.</summary>
    /// <param name="archive">The archive. It is read by seeking, starting with the table at its very end.</param>
    /// <param name="archivePath">The archive's file, for what is said about it.</param>
    /// <param name="visitor">Takes the entries.</param>
    /// <param name="onEntryRead">Called after each entry with its compressed size, which is how far this has got: the
    /// position in the file says nothing.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <exception cref="ArchiveFormatException">The archive is damaged or incomplete.</exception>
    public static async Task ReadZipAsync(
        Stream archive,
        string archivePath,
        IArchiveVisitor visitor,
        Action<long> onEntryRead,
        CancellationToken cancellationToken)
    {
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

                if (!ArchiveEntryPath.TryResolve(visitor.Root, entry.FullName, out string path))
                {
                    visitor.LeaveOut(RefusedEntry(entry.FullName));
                    onEntryRead(entry.CompressedLength);
                    continue;
                }

                // No Unix mode: a zip has nowhere to record one, so nothing is applied rather than a
                // default being invented.
                ArchivedEntry archived = new(entry.FullName, entry.Length, entry.LastWriteTime, UnixFileMode.None);

                if (IsDirectory(entry))
                {
                    await visitor.VisitDirectoryAsync(archived, path, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await using Stream data = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);

                    await visitor.VisitFileAsync(archived, data, path, cancellationToken).ConfigureAwait(false);
                }

                onEntryRead(entry.CompressedLength);

                if (visitor.IsStopped)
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
