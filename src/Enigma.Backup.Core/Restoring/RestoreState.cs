using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Restoring;

/// <summary>Everything one restore accumulates; the service itself stays stateless and shareable.</summary>
internal sealed class RestoreState
{
    /// <summary>How much is read and written at a time.</summary>
    public const int BufferSize = 128 * 1024;

    public required string DestinationRoot { get; init; }

    public required RestoreConflictPolicy Policy { get; init; }

    /// <summary>What the user decided about a file or folder that cannot be written.</summary>
    public required ErrorDecisionPolicy Errors { get; init; }

    public required IProgress<RestoreProgress>? Progress { get; init; }

    /// <summary>
    /// How much of the archive has been consumed, however its format measures that: bytes pulled
    /// through the counting stream for a tar, the compressed size of the entries taken for a zip.
    /// </summary>
    public Func<long> BytesConsumed { get; set; } = static () => 0;

    public long ArchiveBytes { get; set; }

    public RestoreOutcome Outcome { get; set; } = RestoreOutcome.Completed;

    public int FileCount { get; set; }

    public long BytesRestored { get; set; }

    public string? CurrentPath { get; set; }

    public byte[] Buffer { get; } = new byte[BufferSize];

    public List<RestoredDirectory> Directories { get; } = [];

    public List<SkippedEntry> Skipped { get; } = [];

    /// <summary>For each thing the destination refused: the first path it concerned, and how many.</summary>
    private SortedDictionary<RestoreWarningKind, (string FirstPath, int Count)> Refused { get; } = [];

    public void AddWarning(RestoreWarningKind kind, string path) =>
        Refused[kind] = Refused.TryGetValue(kind, out (string FirstPath, int Count) known)
            ? (known.FirstPath, known.Count + 1)
            : (path, 1);

    public List<RestoreWarning> BuildWarnings() =>
        [.. Refused.Select(static refused => new RestoreWarning(
            refused.Key,
            refused.Value.FirstPath,
            refused.Value.Count,
            Describe(refused.Key, refused.Value.FirstPath, refused.Value.Count)))];

    /// <summary>Lists an unfinished file that could not be deleted, so nobody takes it for one of theirs.</summary>
    public void AddLeftover(string path) =>
        Skipped.Add(new SkippedEntry(path, $"'{path}' is an unfinished file that could not be deleted. It can be deleted by hand."));

    private static string Describe(RestoreWarningKind kind, string firstPath, int count)
    {
        string what = kind == RestoreWarningKind.TimestampNotApplied ? "dates" : "permissions";
        string which = count == 1
            ? $"'{firstPath}'"
            : string.Create(CultureInfo.CurrentCulture, $"{count:N0} files and folders, starting with '{firstPath}',");

        return $"The {what} of {which} could not be restored: the destination did not accept them.";
    }

    public void Report()
    {
        Progress?.Report(new RestoreProgress(CurrentPath, FileCount, BytesRestored, BytesConsumed(), ArchiveBytes));
    }
}
