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

    /// <summary>The first link to a file that was followed.</summary>
    private string? FirstFollowedLink { get; set; }

    /// <summary>How many links to files were followed.</summary>
    private int FollowedLinks { get; set; }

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

    /// <summary>Whether something that looks like a file is one; a pipe, socket or device is left out with a warning.</summary>
    public bool CanArchive(FileInfo file)
    {
        if (FileTypes.DescribeSpecial(file.FullName) is not string special)
        {
            return true;
        }

        Warnings.Add(new ScanWarning(
            ScanWarningKind.SpecialFileSkipped,
            file.FullName,
            $"'{file.FullName}' is {special}, not a file, and was left out."));

        return false;
    }

    /// <summary>Describes a file for the archive.</summary>
    /// <remarks>
    /// Unlike a link to a directory, one to a file is followed, so the size and the date are those of the file
    /// it leads to. A link that leads nowhere keeps its own, and opening it is what reports it.
    /// </remarks>
    public ScanEntry CreateFileEntry(FileInfo file, string archivePath)
    {
        FileInfo described = file;

        if (ResolveLink(file) is FileInfo { Exists: true } target)
        {
            FirstFollowedLink ??= file.FullName;
            FollowedLinks++;
            described = target;
        }

        return new ScanEntry(ScanEntryKind.File, file.FullName, archivePath, described.Length, described.LastWriteTimeUtc);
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

    /// <summary>Says, once for the whole scan, that links to files were followed.</summary>
    public void WarnAboutFollowedLinks()
    {
        if (FirstFollowedLink is not string first)
        {
            return;
        }

        string message = FollowedLinks == 1
            ? $"'{first}' is a link to a file. The archive holds a copy of that file, not the link."
            : string.Create(
                CultureInfo.CurrentCulture,
                $"{FollowedLinks:N0} links to files, starting with '{first}', were followed. The archive holds copies of those files, not the links.");

        Warnings.Add(new ScanWarning(ScanWarningKind.FileLinkFollowed, first, message));
    }

    private static FileSystemInfo? ResolveLink(FileInfo file)
    {
        try
        {
            return file.ResolveLinkTarget(returnFinalTarget: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A circle of links, for one.
            return null;
        }
    }

    /// <summary>What is said about a link that was left alone.</summary>
    public static ScanWarning SymbolicLinkWarning(FileSystemInfo directory) =>
        new(ScanWarningKind.SymbolicLinkSkipped,
            directory.FullName,
            $"'{directory.FullName}' is a link to '{directory.LinkTarget}' and was not followed.");
}
