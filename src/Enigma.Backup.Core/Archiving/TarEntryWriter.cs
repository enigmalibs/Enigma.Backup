using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;

namespace Enigma.Backup.Core.Archiving;

/// <summary>
/// The <see cref="IArchiveEntryWriter"/> that produces this application's original output: a PAX tar
/// stream through a compressor.
/// </summary>
/// <remarks>
/// PAX rather than a classic header, because a path longer than 100 bytes is ordinary and a classic
/// header cannot hold one. The compressor and the tar writer are both created with <c>leaveOpen</c>:
/// they are this object's to close, in that order, while the stream underneath stays open for the
/// digest and the container epilogue below it.
/// </remarks>
internal sealed class TarEntryWriter : IArchiveEntryWriter
{
    private readonly Stream _compressor;
    private readonly TarWriter _tar;
    private readonly ICollection<BackupWarning> _warnings;

    /// <summary>Creates a tar writer over a compressor over <paramref name="destination"/>.</summary>
    /// <param name="destination">The stream the compressed bytes are written to; not disposed here.</param>
    /// <param name="algorithm">The compression to apply.</param>
    /// <param name="warnings">Where an entry whose mode could not be read is reported.</param>
    public TarEntryWriter(Stream destination, CompressionAlgorithm algorithm, ICollection<BackupWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(warnings);

        _warnings = warnings;
        _compressor = CompressionStreams.CreateCompressor(destination, algorithm);

        try
        {
            _tar = new TarWriter(_compressor, TarEntryFormat.Pax, leaveOpen: true);
        }
        catch
        {
            _compressor.Dispose();

            throw;
        }
    }

    /// <inheritdoc />
    public async Task WriteDirectoryAsync(ScanEntry entry, CancellationToken cancellationToken)
    {
        // The trailing slash is what every other tar implementation writes for a directory.
        TarEntry tarEntry = CreateEntry(TarEntryType.Directory, entry.ArchivePath + '/', entry);

        await _tar.WriteEntryAsync(tarEntry, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WriteFileAsync(ScanEntry entry, Stream data, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(data);

        TarEntry tarEntry = CreateEntry(TarEntryType.RegularFile, entry.ArchivePath, entry);
        tarEntry.DataStream = data;

        await _tar.WriteEntryAsync(tarEntry, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Makes the entry for a file or folder, with its date and its mode.</summary>
    /// <remarks>
    /// A PAX header is a list of lines, and .NET's reader takes a line break inside a name for the end of
    /// one: it refuses the header, and everything after it in the archive is out of reach. A GNU header holds
    /// the name as it is. It has no fractions of a second for the date, so only such a name gets one.
    /// </remarks>
    private TarEntry CreateEntry(TarEntryType type, string name, ScanEntry entry)
    {
        TarEntry tarEntry = name.Contains('\n', StringComparison.Ordinal)
            ? new GnuTarEntry(type, name)
            : new PaxTarEntry(type, name);

        tarEntry.ModificationTime = entry.LastWriteTime;
        RecordMode(tarEntry, entry.SourcePath);

        return tarEntry;
    }

    /// <summary>Copies the source's mode into its entry, which keeps tar's default when there is none to copy.</summary>
    private void RecordMode(TarEntry tarEntry, string sourcePath)
    {
        try
        {
            if (UnixPermissions.Read(sourcePath) is UnixFileMode mode)
            {
                tarEntry.Mode = mode;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _warnings.Add(new BackupWarning(
                BackupWarningKind.ModeUnreadable,
                sourcePath,
                $"The permissions of '{sourcePath}' could not be read, so the archive records default ones: {exception.Message}"));
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // Inside-out: tar's end-of-archive marker has to reach the compressor before the compressor
        // flushes its own epilogue to the stream below it.
        await _tar.DisposeAsync().ConfigureAwait(false);
        await _compressor.DisposeAsync().ConfigureAwait(false);
    }
}
