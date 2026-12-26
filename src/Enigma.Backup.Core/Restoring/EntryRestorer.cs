using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// The part of <see cref="RestoreService"/> that writes what an archive holds, whichever format it was read
/// out of.
/// </summary>
internal static class EntryRestorer
{
    private const long ReportInterval = 1024 * 1024;

    /// <summary>Creates a directory, whose date and mode wait for <see cref="ApplyDirectoryMetadata"/>.</summary>
    public static void RestoreDirectory(ArchivedEntry entry, string destinationPath, RestoreState state)
    {
        Directory.CreateDirectory(destinationPath);
        state.Directories.Add(new RestoredDirectory(destinationPath, entry.ModificationTime, entry.Mode));
    }

    /// <summary>Writes a file, asking first when one is already there.</summary>
    public static async Task RestoreFileAsync(
        ArchivedEntry entry,
        Stream? data,
        string destinationPath,
        RestoreState state,
        CancellationToken cancellationToken)
    {
        if (Directory.Exists(destinationPath))
        {
            state.Skipped.Add(new SkippedEntry(
                entry.Name,
                $"'{destinationPath}' is a directory, so the file '{entry.Name}' was not restored over it."));
            return;
        }

        if (File.Exists(destinationPath) && !await ResolveConflictAsync(entry, destinationPath, state, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        string? parent = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }

        state.CurrentPath = entry.Name;
        state.Report();

        await WriteFileAsync(entry, data, destinationPath, parent ?? state.DestinationRoot, state, cancellationToken).ConfigureAwait(false);

        state.FileCount++;
        state.Report();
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
    private static async Task WriteFileAsync(
        ArchivedEntry entry,
        Stream? data,
        string destinationPath,
        string directory,
        RestoreState state,
        CancellationToken cancellationToken)
    {
        // Not derived from the entry's own name, which may already be as long as the file system allows.
        string temporaryPath = Path.Combine(directory, $".{Path.GetRandomFileName()}.restoring");

        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
            BufferSize = RestoreState.BufferSize,
        };

        // Its own mode only goes on at the end, and may be one that lets nobody else read it. An entry
        // without a mode, as in a zip, keeps the default one, so it can have it from the start.
        if (!OperatingSystem.IsWindows() && entry.Mode != UnixFileMode.None)
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        try
        {
            await using (FileStream target = new(temporaryPath, options))
            {
                if (data is not null)
                {
                    await CopyAsync(data, target, state, cancellationToken).ConfigureAwait(false);
                }
            }

            ApplyMetadata(new FileInfo(temporaryPath), destinationPath, entry.ModificationTime, entry.Mode, state);
            File.Move(temporaryPath, destinationPath, overwrite: true);
        }
        catch (Exception exception)
        {
            if (!TryDelete(temporaryPath))
            {
                exception.LeftoverFile = temporaryPath;
            }

            throw;
        }
    }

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
    /// <param name="state">The restore, which collects the refusals.</param>
    private static void ApplyMetadata(FileSystemInfo target, string path, DateTimeOffset modificationTime, UnixFileMode mode, RestoreState state)
    {
        try
        {
            target.LastWriteTimeUtc = modificationTime.UtcDateTime;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            state.AddWarning(RestoreWarningKind.TimestampNotApplied, path);
        }

        try
        {
            UnixPermissions.Apply(target.FullName, mode);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            state.AddWarning(RestoreWarningKind.ModeNotApplied, path);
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
            return false;
        }
    }

    /// <summary>Asks about a file that is already there.</summary>
    /// <returns><see langword="true"/> when the entry should be written anyway.</returns>
    private static async Task<bool> ResolveConflictAsync(ArchivedEntry entry, string destinationPath, RestoreState state, CancellationToken cancellationToken)
    {
        FileInfo existing = new(destinationPath);
        RestoreConflict conflict = new(
            entry.Name,
            destinationPath,
            entry.Length,
            entry.ModificationTime,
            existing.Length,
            existing.LastWriteTimeUtc);

        RestoreConflictDecision decision = await state.Policy.HandleAsync(conflict, cancellationToken).ConfigureAwait(false);

        switch (decision.Action)
        {
            case RestoreConflictAction.Overwrite:
                return true;

            case RestoreConflictAction.Abort:
                state.Outcome = RestoreOutcome.Aborted;
                return false;

            default:
                state.Skipped.Add(new SkippedEntry(destinationPath, $"'{destinationPath}' already exists and was left as it is."));
                return false;
        }
    }

    /// <summary>Copies one entry's data across, reporting progress as it goes.</summary>
    private static async Task CopyAsync(Stream source, Stream target, RestoreState state, CancellationToken cancellationToken)
    {
        byte[] buffer = state.Buffer;
        long sinceReport = 0;

        while (true)
        {
            int read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return;
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);

            state.BytesRestored += read;
            sinceReport += read;

            if (sinceReport >= ReportInterval)
            {
                sinceReport = 0;
                state.Report();
            }
        }
    }

    /// <summary>
    /// Stamps the restored directories with their archived timestamp and mode, deepest first.
    /// </summary>
    public static void ApplyDirectoryMetadata(RestoreState state)
    {
        state.Directories.Sort(static (left, right) => right.Path.Length.CompareTo(left.Path.Length));

        foreach (RestoredDirectory directory in state.Directories)
        {
            if (Directory.Exists(directory.Path))
            {
                ApplyMetadata(new DirectoryInfo(directory.Path), directory.Path, directory.ModificationTime, directory.Mode, state);
            }
        }
    }
}
