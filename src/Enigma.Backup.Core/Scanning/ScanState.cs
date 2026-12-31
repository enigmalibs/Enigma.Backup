using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Scanning;

/// <summary>
/// Everything one scan accumulates, and the rules that hold whichever input is being walked; the scanner
/// itself stays stateless and shareable.
/// </summary>
internal sealed class ScanState
{
    /// <summary>What the user decided about a path that cannot be read.</summary>
    public required ErrorDecisionPolicy Policy { get; init; }

    /// <summary>The profile's exclude globs.</summary>
    public required GlobExcluder Excluder { get; init; }

    /// <summary>Where the archive goes, which is never archived, or <see langword="null"/> when the profile names none.</summary>
    public required string? OutputDirectory { get; init; }

    /// <summary>What will be archived, a directory before everything in it.</summary>
    public List<ScanEntry> Entries { get; } = [];

    /// <summary>What was left out or changed, and why.</summary>
    public List<ScanWarning> Warnings { get; } = [];

    /// <summary>What the user chose to leave out after an error.</summary>
    public List<SkippedEntry> Skipped { get; } = [];

    /// <summary>The top-level names already taken.</summary>
    private HashSet<string> RootNames { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a child directory may be walked into: a link is never followed, and the output
    /// directory is never archived. Both say so rather than disappearing quietly.
    /// </summary>
    public bool CanDescendInto(DirectoryInfo directory)
    {
        if (directory.LinkTarget is not null)
        {
            Warnings.Add(SymbolicLinkWarning(directory));

            return false;
        }

        if (OutputDirectory is not null && PathUtilities.IsSameOrUnder(directory.FullName, OutputDirectory))
        {
            Warnings.Add(new ScanWarning(
                ScanWarningKind.OutputDirectoryExcluded,
                directory.FullName,
                $"'{directory.FullName}' is the backup output directory and was left out, so the backup cannot contain itself."));

            return false;
        }

        return true;
    }

    /// <summary>Reads one directory's children, routing a refusal through the error handler.</summary>
    public async Task<FileSystemInfo[]?> GetChildrenAsync(DirectoryInfo directory, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return directory.GetFileSystemInfos();
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
            {
                BackupErrorKind kind = exception is UnauthorizedAccessException ? BackupErrorKind.AccessDenied : BackupErrorKind.ReadFailed;
                BackupError error = new(
                    kind,
                    directory.FullName,
                    $"The directory '{directory.FullName}' could not be read: {exception.Message}",
                    exception);

                if (!await Policy.AskToRetryAsync(error, Skipped, cancellationToken).ConfigureAwait(false))
                {
                    return null;
                }

                directory.Refresh();
            }
        }
    }

    /// <summary>Gives an input its top-level archive name, portable and unique within the archive.</summary>
    public string AllocateRootName(string root)
    {
        string baseName = PathUtilities.DeriveRootName(root, out bool sanitized);
        if (sanitized)
        {
            Warnings.Add(new ScanWarning(
                ScanWarningKind.RootNameSanitized,
                root,
                $"'{root}' is stored in the archive as '{baseName}' so it can be restored on Windows too."));
        }

        // The number goes before the extension, so two "config.json" inputs become "config.json"
        // and "config_2.json" rather than "config.json_2".
        string stem = Path.GetFileNameWithoutExtension(baseName);
        string extension = Path.GetExtension(baseName);

        string name = baseName;
        for (int suffix = 2; !RootNames.Add(name); suffix++)
        {
            name = $"{stem}_{suffix}{extension}";

            if (suffix == 2)
            {
                Warnings.Add(new ScanWarning(
                    ScanWarningKind.RootNameDisambiguated,
                    root,
                    $"Another input is already stored as '{baseName}', so '{root}' is stored alongside it under a numbered name."));
            }
        }

        return name;
    }

    /// <summary>
    /// Says, once for the whole scan, that some of what will be archived has a name Windows cannot hold.
    /// </summary>
    /// <remarks>
    /// A top-level name is made portable instead, by <see cref="AllocateRootName"/>: it is the archive's own.
    /// The names below it belong to the user's files and stay as they are.
    /// </remarks>
    public void WarnAboutUnportableNames()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        string? first = null;
        int count = 0;

        foreach (ScanEntry entry in Entries)
        {
            int separator = entry.ArchivePath.LastIndexOf('/');

            if (separator >= 0 && !PortableFileName.IsUsableOnWindows(entry.ArchivePath[(separator + 1)..]))
            {
                first ??= entry.SourcePath;
                count++;
            }
        }

        if (first is not null)
        {
            string message = count == 1
                ? $"'{first}' has a name Windows cannot hold. It is in the archive, but can only be restored on a system like this one."
                : string.Create(
                    CultureInfo.CurrentCulture,
                    $"{count:N0} files and folders, starting with '{first}', have names Windows cannot hold. They are in the archive, but can only be restored on a system like this one.");

            Warnings.Add(new ScanWarning(ScanWarningKind.NameNotPortable, first, message));
        }
    }

    /// <summary>What is said about a link that was left alone.</summary>
    public static ScanWarning SymbolicLinkWarning(FileSystemInfo directory) =>
        new(ScanWarningKind.SymbolicLinkSkipped,
            directory.FullName,
            $"'{directory.FullName}' is a link to '{directory.LinkTarget}' and was not followed.");
}
