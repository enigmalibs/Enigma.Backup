using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Errors;
using Microsoft.Win32.SafeHandles;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// The part of <see cref="RestoreService"/> that writes what an archive holds, whichever format it was read
/// out of. One is made for each restore.
/// </summary>
internal sealed class EntryRestorer : IArchiveVisitor
{
    private const long ReportInterval = 1024 * 1024;

    private readonly RestoreState _state;

    /// <summary>Creates the writer of one restore.</summary>
    /// <param name="state">What the restore accumulates.</param>
    public EntryRestorer(RestoreState state) => _state = state;

    /// <inheritdoc />
    public string Root => _state.DestinationRoot;

    /// <inheritdoc />
    public bool IsStopped => _state.Outcome == RestoreOutcome.Aborted;

    /// <inheritdoc />
    public void LeaveOut(SkippedEntry entry) => _state.Skipped.Add(entry);

    /// <summary>Creates a directory, whose date and mode wait for <see cref="ApplyDirectoryMetadata"/>.</summary>
    public async Task VisitDirectoryAsync(ArchivedEntry entry, string path, CancellationToken cancellationToken)
    {
        if (await TryAsync(() => Directory.CreateDirectory(path), path, cancellationToken).ConfigureAwait(false))
        {
            _state.Directories.Add(new RestoredDirectory(path, entry.ModificationTime, entry.Mode));
        }
    }

    /// <summary>Writes a file, asking first when one is already there.</summary>
    public async Task VisitFileAsync(ArchivedEntry entry, Stream? data, string path, CancellationToken cancellationToken)
    {
        if (Directory.Exists(path))
        {
            _state.Skipped.Add(new SkippedEntry(
                entry.Name,
                $"'{path}' is a directory, so the file '{entry.Name}' was not restored over it."));
            return;
        }

        if (File.Exists(path) && !await ResolveConflictAsync(entry, path, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        _state.CurrentPath = entry.Name;
        _state.Report();

        long restoredBefore = _state.BytesRestored;

        if (await WriteFileAsync(entry, data, path, cancellationToken).ConfigureAwait(false))
        {
            _state.FileCount++;
        }
        else
        {
            _state.BytesRestored = restoredBefore;
        }

        _state.Report();
    }

    /// <summary>
    /// Writes one file under a temporary name beside its destination, and gives it its real name once it
    /// is complete.
    /// </summary>
    /// <remarks>
    /// The real name therefore only ever holds a whole file: a restore that is cancelled, runs out of disk
    /// or reaches damaged data part-way leaves the file it was replacing exactly as it was. The timestamp
    /// and the mode go on before the move, so the file is finished the moment it appears. Until then only
    /// its owner can read it.
    /// </remarks>
    /// <returns><see langword="false"/> when the file could not be written and has been left out.</returns>
    private async Task<bool> WriteFileAsync(
        ArchivedEntry entry,
        Stream? data,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        string directory = Path.GetDirectoryName(destinationPath) ?? _state.DestinationRoot;

        // Not derived from the entry's own name, which may already be as long as the file system allows.
        string temporaryPath = Path.Combine(directory, $".{Path.GetRandomFileName()}.restoring");
        bool written;

        try
        {
            written = await FillAsync(entry, data, directory, temporaryPath, destinationPath, cancellationToken).ConfigureAwait(false)
                && await TryAsync(() => File.Move(temporaryPath, destinationPath, overwrite: true), destinationPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            if (!TryDelete(temporaryPath))
            {
                exception.LeftoverFile = temporaryPath;
            }

            throw;
        }

        if (!written && !TryDelete(temporaryPath))
        {
            _state.AddLeftover(temporaryPath);
        }

        return written;
    }

    /// <summary>Writes the temporary file: its folder, its contents, its date and its mode.</summary>
    /// <returns><see langword="false"/> when the file has been left out.</returns>
    private async Task<bool> FillAsync(
        ArchivedEntry entry,
        Stream? data,
        string directory,
        string temporaryPath,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,

            // Whole blocks are written, each at its own place in the file, so there is nothing to buffer.
            BufferSize = 0,
        };

        // Its own mode only goes on at the end, and may be one that lets nobody else read it. An entry
        // without a mode, as in a zip, keeps the default one, so it can have it from the start.
        if (!OperatingSystem.IsWindows() && entry.Mode != UnixFileMode.None)
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        FileStream? target = null;

        void Open()
        {
            Directory.CreateDirectory(directory);
            target = new FileStream(temporaryPath, options);
        }

        if (!await TryAsync(Open, destinationPath, cancellationToken).ConfigureAwait(false) || target is null)
        {
            return false;
        }

        await using (target)
        {
            if (data is not null && !await CopyAsync(data, entry, target.SafeFileHandle, destinationPath, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
        }

        ApplyMetadata(new FileInfo(temporaryPath), destinationPath, entry.ModificationTime, entry.Mode);

        return true;
    }

    /// <summary>Takes one step of writing an entry, again and again for as long as the answer to its failure is Retry.</summary>
    /// <param name="step">The step.</param>
    /// <param name="path">What the question calls the entry: where it belongs, not its temporary name.</param>
    /// <param name="cancellationToken">Stops waiting for the answer.</param>
    /// <returns><see langword="false"/> when the entry has been left out.</returns>
    private async Task<bool> TryAsync(Action step, string path, CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                step();

                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (!await AskToRetryAsync(exception, path, cancellationToken).ConfigureAwait(false))
                {
                    return false;
                }
            }
        }
    }

    private Task<bool> AskToRetryAsync(Exception cause, string path, CancellationToken cancellationToken) =>
        _state.Errors.AskToRetryAsync(
            new BackupError(BackupErrorKind.WriteFailed, path, $"'{path}' could not be written: {cause.Message}", cause),
            _state.Skipped,
            cancellationToken);

    /// <summary>
    /// Gives a restored file or folder its archived date and mode, where the destination takes them.
    /// </summary>
    /// <remarks>
    /// Its contents are worth more than either, so a refusal is a warning on the result and never the end of
    /// the restore. The date goes first: a mode without write permission would block it.
    /// </remarks>
    /// <param name="target">What to stamp.</param>
    /// <param name="path">What a warning calls it, since a file still has its temporary name here.</param>
    /// <param name="modificationTime">The date to apply.</param>
    /// <param name="mode">The mode to apply.</param>
    private void ApplyMetadata(FileSystemInfo target, string path, DateTimeOffset modificationTime, UnixFileMode mode)
    {
        try
        {
            target.LastWriteTimeUtc = modificationTime.UtcDateTime;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _state.AddWarning(RestoreWarningKind.TimestampNotApplied, path);
        }

        try
        {
            UnixPermissions.Apply(target.FullName, mode);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _state.AddWarning(RestoreWarningKind.ModeNotApplied, path);
        }
    }

    /// <summary>Deletes an unfinished file, without letting a failure to do so hide what stopped the restore.</summary>
    /// <returns><see langword="true"/> when the file is gone.</returns>
    private static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // It may never have been there: when its folder could not be made, deleting it fails as well.
            return !File.Exists(path);
        }
    }

    /// <summary>Asks about a file that is already there.</summary>
    /// <returns><see langword="true"/> when the entry should be written anyway.</returns>
    private async Task<bool> ResolveConflictAsync(ArchivedEntry entry, string destinationPath, CancellationToken cancellationToken)
    {
        FileInfo existing = new(destinationPath);
        RestoreConflict conflict = new(
            entry.Name,
            destinationPath,
            entry.Length,
            entry.ModificationTime,
            existing.Length,
            existing.LastWriteTimeUtc);

        RestoreConflictDecision decision = await _state.Policy.HandleAsync(conflict, cancellationToken).ConfigureAwait(false);

        switch (decision.Action)
        {
            case RestoreConflictAction.Overwrite:
                return true;

            case RestoreConflictAction.Abort:
                _state.Outcome = RestoreOutcome.Aborted;
                return false;

            default:
                _state.Skipped.Add(new SkippedEntry(destinationPath, $"'{destinationPath}' already exists and was left as it is."));
                return false;
        }
    }

    /// <summary>Copies one entry's data across, reporting progress as it goes.</summary>
    /// <remarks>
    /// The archive can be read once only, so a block that could not be written is still in the buffer when its
    /// failure is asked about, and a Retry writes it again at the same place. Only writing is asked about: when
    /// reading fails, it is the archive that is damaged.
    /// </remarks>
    /// <returns><see langword="false"/> when the file has been left out.</returns>
    /// <exception cref="InvalidDataException">The archive ran out before the entry did.</exception>
    private async Task<bool> CopyAsync(
        Stream source,
        ArchivedEntry entry,
        SafeFileHandle target,
        string path,
        CancellationToken cancellationToken)
    {
        byte[] buffer = _state.Buffer;
        long written = 0;
        long sinceReport = 0;

        while (true)
        {
            int read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                // Before the file gets its real name.
                entry.EnsureComplete(written);

                return true;
            }

            while (true)
            {
                try
                {
                    await RandomAccess.WriteAsync(target, buffer.AsMemory(0, read), written, cancellationToken).ConfigureAwait(false);
                    break;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    if (!await AskToRetryAsync(exception, path, cancellationToken).ConfigureAwait(false))
                    {
                        return false;
                    }
                }
            }

            written += read;
            _state.BytesRestored += read;
            sinceReport += read;

            if (sinceReport >= ReportInterval)
            {
                sinceReport = 0;
                _state.Report();
            }
        }
    }

    /// <summary>
    /// Stamps the restored directories with their archived timestamp and mode, deepest first.
    /// </summary>
    public void ApplyDirectoryMetadata()
    {
        _state.Directories.Sort(static (left, right) => right.Path.Length.CompareTo(left.Path.Length));

        foreach (RestoredDirectory directory in _state.Directories)
        {
            if (Directory.Exists(directory.Path))
            {
                ApplyMetadata(new DirectoryInfo(directory.Path), directory.Path, directory.ModificationTime, directory.Mode);
            }
        }
    }
}
