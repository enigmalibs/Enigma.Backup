using System;
using System.Collections.Generic;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Verification;

/// <summary>What reading an archive's contents found.</summary>
internal sealed record ContentsReading
{
    /// <summary>Whether the archive is an <c>EBK1</c> container.</summary>
    public required bool IsEncrypted { get; init; }

    /// <summary>Whether the contents were read at all; without the password of an encrypted archive they are not.</summary>
    public required bool WasAttempted { get; init; }

    /// <summary>What stopped the reading, or <see langword="null"/> when nothing did.</summary>
    public Exception? Problem { get; init; }

    /// <summary>How many files were read to their end.</summary>
    public int FileCount { get; init; }

    /// <summary>How many folders were listed.</summary>
    public int DirectoryCount { get; init; }

    /// <summary>The entries a restore on this system would not write.</summary>
    public IReadOnlyList<SkippedEntry> LeftOut { get; init; } = [];

    /// <summary>Whether they were read from the first entry to the last.</summary>
    public bool ReachedTheEnd => WasAttempted && Problem is null;

    /// <summary>
    /// Whether every block of an encrypted archive passed its authentication check; <see langword="null"/> when
    /// not every block was read, or there are none.
    /// </summary>
    public bool? IsAuthenticated => (IsEncrypted, WasAttempted, Problem) switch
    {
        (true, true, null) => true,
        (true, true, EncryptedArchiveException) => false,
        _ => null,
    };
}
