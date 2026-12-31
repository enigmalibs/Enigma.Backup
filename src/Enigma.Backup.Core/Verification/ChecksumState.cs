namespace Enigma.Backup.Core.Verification;

/// <summary>What the <c>.sha256</c> file beside an archive has to say about it.</summary>
internal enum ChecksumState
{
    /// <summary>The archive is, byte for byte, the file the checksum was taken of.</summary>
    Matches,

    /// <summary>It is not.</summary>
    Differs,

    /// <summary>There is no such file.</summary>
    Missing,

    /// <summary>There is one, and it holds no SHA-256 digest.</summary>
    Unreadable,
}
