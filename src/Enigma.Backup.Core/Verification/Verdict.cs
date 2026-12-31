using System;
using System.Globalization;
using System.IO;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;

namespace Enigma.Backup.Core.Verification;

/// <summary>
/// Turns what a verification found into its outcome, and into the sentence that says what that does and does not
/// prove.
/// </summary>
/// <remarks>
/// The checksum and the contents answer different questions. The checksum says that the file is the one the backup
/// wrote; reading the contents says that they can be restored. Without a checksum, only an encrypted archive can
/// still prove that nothing in it has changed: every one of its blocks is authenticated.
/// </remarks>
internal static class Verdict
{
    /// <summary>Judges one archive.</summary>
    /// <param name="name">The archive's file name.</param>
    /// <param name="checksum">What its checksum file says.</param>
    /// <param name="contents">What reading its contents found.</param>
    public static (VerificationOutcome Outcome, string Message) Of(string name, ChecksumState checksum, ContentsReading contents)
    {
        if (checksum == ChecksumState.Differs)
        {
            return (VerificationOutcome.HashMismatch, DescribeMismatch(name, contents));
        }

        bool matches = checksum == ChecksumState.Matches;
        string opening = checksum switch
        {
            ChecksumState.Matches => $"'{name}' matches its checksum",
            ChecksumState.Missing => $"There is no checksum file beside '{name}'",
            _ => $"The checksum file '{Path.GetFileName(Sha256Sidecar.GetPath(name))}' does not contain a SHA-256 digest",
        };

        if (!contents.WasAttempted)
        {
            return (VerificationOutcome.PasswordRequired, matches
                ? $"{opening}, so the file itself is unchanged — but it is encrypted, and its contents cannot be checked without the password."
                : $"{opening}, and it is encrypted, so nothing about it can be checked without the password.");
        }

        if (contents.Problem is EncryptedArchiveException refused)
        {
            return (VerificationOutcome.AuthenticationFailed, (matches, refused.Problem) switch
            {
                // The digest already proved the file is byte-for-byte what the backup wrote, so the
                // container's own "wrong password or damaged" collapses to just the one possibility.
                (true, EncryptedArchiveProblem.WrongPasswordOrCorrupted) =>
                    $"{opening}, so the file has not changed since it was written, which means the password is wrong.",
                (true, _) =>
                    $"{opening}, so the file has not changed since it was written, but its contents could not be read: {refused.Message}",
                _ => $"{opening}, and its contents could not be read. {refused.Message}",
            });
        }

        if (contents.Problem is { } problem)
        {
            return (VerificationOutcome.ContentsUnreadable, matches
                ? $"{opening}, so the file has not changed since it was written, but it cannot be restored: {Detail(problem)}"
                : $"{opening}, and it cannot be restored: {Detail(problem)}");
        }

        if (contents.LeftOut.Count > 0)
        {
            string count = contents.LeftOut.Count == 1
                ? "1 entry"
                : string.Create(CultureInfo.CurrentCulture, $"{contents.LeftOut.Count:N0} entries");

            return (VerificationOutcome.ContentsIncomplete, matches
                ? $"{opening} and can be read to the end, but a restore would leave out {count}."
                : $"{opening}. It can be read to the end, but a restore would leave out {count}.");
        }

        return (matches, contents.IsEncrypted) switch
        {
            (true, true) => (
                VerificationOutcome.Succeeded,
                $"{opening}, every encrypted block passed its authentication check, and the contents can be read to the end: the archive is intact and opens with this password."),
            (true, false) => (
                VerificationOutcome.Succeeded,
                $"{opening}, and its contents can be read to the end: the archive is intact."),
            (false, true) => (
                VerificationOutcome.Succeeded,
                $"{opening}, but every encrypted block passed its authentication check and the contents can be read to the end: the archive is intact and opens with this password."),
            (false, false) => (
                checksum == ChecksumState.Missing ? VerificationOutcome.SidecarMissing : VerificationOutcome.SidecarUnreadable,
                $"{opening}. Its contents can be read to the end, so it can be restored, but without a checksum some damage would go unnoticed."),
        };
    }

    private static string DescribeMismatch(string name, ContentsReading contents)
    {
        if (contents.IsAuthenticated == true)
        {
            return $"'{name}' does not match its checksum, but every encrypted block passed its authentication check: " +
                "its contents are what was backed up, and it may be the checksum file that is wrong.";
        }

        string changed = $"'{name}' does not match its checksum: the file has changed since it was written.";

        return contents switch
        {
            { WasAttempted: false } => changed,
            { Problem: { } problem } => $"{changed} Its contents could not be read either: {Detail(problem)}",
            _ => $"{changed} Its contents can still be read to the end, but some of them may be wrong.",
        };
    }

    /// <summary>What went wrong inside, without the sentence a restore would put around it.</summary>
    private static string Detail(Exception problem)
    {
        string detail = problem is ArchiveFormatException { InnerException: { } cause } ? cause.Message : problem.Message;

        // The libraries below do not all end their sentences.
        return detail.EndsWith('.') ? detail : $"{detail}.";
    }
}
