namespace Enigma.Backup.Core.Verification;

/// <summary>What a verification found.</summary>
public enum VerificationOutcome
{
    /// <summary>The archive is intact, and its contents can be read to the end as a restore would read them.</summary>
    Succeeded,

    /// <summary>The archive's digest does not match its sidecar: the file has changed since it was written.</summary>
    HashMismatch,

    /// <summary>There is no <c>.sha256</c> sidecar beside the archive. Its contents can be read, but nothing proves them unchanged.</summary>
    SidecarMissing,

    /// <summary>The sidecar holds no readable SHA-256 digest; otherwise the same as <see cref="SidecarMissing"/>.</summary>
    SidecarUnreadable,

    /// <summary>
    /// The archive is encrypted and no password was supplied, so its contents were not opened:
    /// only the file itself could be checked, and without a sidecar not even that.
    /// </summary>
    PasswordRequired,

    /// <summary>
    /// A chunk of an encrypted archive failed its authentication tag: the password is wrong, or the
    /// payload has been altered.
    /// </summary>
    AuthenticationFailed,

    /// <summary>The archive cannot be read to the end, so a restore of it would fail — whether or not the file has changed.</summary>
    ContentsUnreadable,

    /// <summary>The archive can be read to the end, but it holds entries that a restore would leave out.</summary>
    ContentsIncomplete,
}
