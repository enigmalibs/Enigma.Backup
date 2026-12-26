using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;

namespace Enigma.Backup.Core.Scanning;

/// <summary>
/// The part of <see cref="InputScanner"/> that resolves a <see cref="PatternInput"/>.
/// </summary>
internal static class PatternInputWalk
{
    /// <summary>
    /// Resolves one pattern input: the base folder is walked like a folder input, and the glob decides
    /// what of it is archived.
    /// </summary>
    public static async Task ScanAsync(PatternInput patternInput, ScanState state, CancellationToken cancellationToken)
    {
        if (patternInput is null)
        {
            return;
        }

        string pattern = patternInput.Pattern ?? string.Empty;

        // As for a path input, a base folder that cannot be canonicalized here is kept as-is and
        // surfaces as a missing one, which routes it through the error handler.
        _ = PathUtilities.TryNormalize(patternInput.BaseDirectory ?? string.Empty, out string baseDirectory);

        DirectoryInfo? root = await ResolveBaseAsync(baseDirectory, pattern, state, cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        if (state.OutputDirectory is not null && PathUtilities.IsSameOrUnder(baseDirectory, state.OutputDirectory))
        {
            state.Warnings.Add(new ScanWarning(
                ScanWarningKind.OutputDirectoryExcluded,
                baseDirectory,
                $"'{baseDirectory}' is inside the output directory and was left out, so the backup cannot contain itself."));
            return;
        }

        if (root.LinkTarget is not null)
        {
            state.Warnings.Add(ScanState.SymbolicLinkWarning(root));
            return;
        }

        string rootName = state.AllocateRootName(baseDirectory);
        int matched = await ScanTreeAsync(root, rootName, PatternMatcher.Create(pattern), state, cancellationToken).ConfigureAwait(false);

        if (matched == 0)
        {
            state.Warnings.Add(new ScanWarning(
                ScanWarningKind.PatternMatchedNothing,
                baseDirectory,
                $"Nothing under '{baseDirectory}' matched the pattern '{pattern}'."));
        }
    }

    /// <summary>Waits until a pattern's base folder is there, the user skips it, or the run is aborted.</summary>
    private static async Task<DirectoryInfo?> ResolveBaseAsync(
        string baseDirectory,
        string pattern,
        ScanState state,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Directory.Exists(baseDirectory))
            {
                return new DirectoryInfo(baseDirectory);
            }

            // A pattern is resolved against a folder, so a base that is blank, is a file, or is simply
            // not there is the same kind of failure as a missing input — and gets the same answer.
            string message = baseDirectory.Length == 0
                ? $"The pattern '{pattern}' has no base folder."
                : File.Exists(baseDirectory)
                    ? $"The base folder '{baseDirectory}' for the pattern '{pattern}' is a file, not a folder."
                    : $"The base folder '{baseDirectory}' for the pattern '{pattern}' does not exist.";

            BackupError error = new(BackupErrorKind.MissingInput, baseDirectory, message);
            if (!await state.Policy.AskToRetryAsync(error, state.Skipped, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Walks a pattern's base folder and adds what its glob selects: every matching file, every
    /// matching directory with its whole subtree, and the directories on the way to a match so the
    /// archive keeps its shape. A directory with nothing matching below it never appears.
    /// </summary>
    /// <returns>How many entries the pattern selected, not counting the base folder itself.</returns>
    /// <remarks>
    /// Whether a directory is on the way to a match is only known once its subtree has been walked, so
    /// the walk records candidates and then works the selection back up the parent links — the entries
    /// are still handed on in walk order, a directory before everything inside it.
    /// </remarks>
    private static async Task<int> ScanTreeAsync(
        DirectoryInfo root,
        string rootName,
        PatternMatcher matcher,
        ScanState state,
        CancellationToken cancellationToken)
    {
        // The base folder itself is always recorded, so the archive says where the pattern looked even
        // when it found nothing.
        state.Entries.Add(new ScanEntry(ScanEntryKind.Directory, root.FullName, rootName, 0, root.LastWriteTimeUtc));

        if (!matcher.MatchesAnything)
        {
            return 0;
        }

        List<PatternCandidate> candidates = [];
        Stack<PendingDirectory> pending = new();
        pending.Push(new PendingDirectory(root, rootName, string.Empty, Parent: -1, IncludesEverything: false));

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            PendingDirectory current = pending.Pop();
            int parent = current.Parent;

            // The base folder is already an entry; every directory below it becomes a candidate, kept
            // only if it matched itself or something under it did.
            if (current.RelativePath.Length > 0)
            {
                candidates.Add(new PatternCandidate(
                    new ScanEntry(ScanEntryKind.Directory, current.Info.FullName, current.ArchivePath, 0, current.Info.LastWriteTimeUtc),
                    current.Parent)
                {
                    IsSelected = current.IncludesEverything,
                });

                parent = candidates.Count - 1;
            }

            FileSystemInfo[]? children = await state.GetChildrenAsync(current.Info, cancellationToken).ConfigureAwait(false);
            if (children is null)
            {
                continue;
            }

            Array.Sort(children, static (left, right) => string.CompareOrdinal(left.Name, right.Name));

            List<PendingDirectory> subdirectories = [];
            foreach (FileSystemInfo child in children)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string relativePath = current.RelativePath.Length == 0 ? child.Name : current.RelativePath + '/' + child.Name;

                // Excludes win over a pattern match: they are the last word for a path input too.
                if (state.Excluder.IsExcluded(relativePath))
                {
                    continue;
                }

                string archivePath = current.ArchivePath + '/' + child.Name;
                bool selected = current.IncludesEverything || matcher.Matches(relativePath);

                if (child is DirectoryInfo directory)
                {
                    if (!state.CanDescendInto(directory))
                    {
                        continue;
                    }

                    subdirectories.Add(new PendingDirectory(directory, archivePath, relativePath, parent, selected));
                }
                else if (child is FileInfo file && selected)
                {
                    candidates.Add(new PatternCandidate(
                        new ScanEntry(ScanEntryKind.File, file.FullName, archivePath, file.Length, file.LastWriteTimeUtc),
                        parent)
                    {
                        IsSelected = true,
                    });
                }
            }

            // Pushed in reverse so the stack pops them back in name order.
            for (int index = subdirectories.Count - 1; index >= 0; index--)
            {
                pending.Push(subdirectories[index]);
            }
        }

        // A parent is always recorded before its children, so one pass from the end carries every
        // selection up to the base folder.
        for (int index = candidates.Count - 1; index >= 0; index--)
        {
            if (candidates[index] is { IsSelected: true, Parent: >= 0 } selected)
            {
                candidates[selected.Parent].IsSelected = true;
            }
        }

        int count = 0;
        foreach (PatternCandidate candidate in candidates)
        {
            if (candidate.IsSelected)
            {
                state.Entries.Add(candidate.Entry);
                count++;
            }
        }

        return count;
    }

    /// <summary>A directory queued for a pattern's walk.</summary>
    /// <param name="Info">The directory itself.</param>
    /// <param name="ArchivePath">The path it would take in the archive.</param>
    /// <param name="RelativePath">Its path relative to the base folder, which the glob is matched against.</param>
    /// <param name="Parent">The index of the candidate holding it, or <c>-1</c> under the base folder.</param>
    /// <param name="IncludesEverything">
    /// Whether it is inside something the pattern already matched, in which case everything in it comes
    /// along without being matched itself.
    /// </param>
    private readonly record struct PendingDirectory(
        DirectoryInfo Info,
        string ArchivePath,
        string RelativePath,
        int Parent,
        bool IncludesEverything);

    /// <summary>One entry a pattern's walk considered, with the link back to the directory holding it.</summary>
    /// <param name="Entry">The entry as it would be archived.</param>
    /// <param name="Parent">The index of the candidate holding it, or <c>-1</c> under the base folder.</param>
    private sealed record PatternCandidate(ScanEntry Entry, int Parent)
    {
        /// <summary>Whether the entry is archived: it matched the pattern, or something below it did.</summary>
        public bool IsSelected { get; set; }
    }
}
