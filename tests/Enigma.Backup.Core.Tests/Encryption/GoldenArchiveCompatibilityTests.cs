using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// The forward-compatibility guarantee: an archive written by an earlier release opens under this one.
/// </summary>
/// <remarks>
/// <para>
/// Every other test round-trips within a single build, which cannot detect a change in what lies
/// underneath: the same code writes and reads the bytes, so it agrees with itself whatever it does. These
/// read bytes this build never wrote — see <c>Fixtures/README.md</c> — and are therefore the only place a
/// behavioural change would show up as a failure rather than as unreadable backups in the field: in
/// Argon2id or AES-256-GCM, arriving through an <c>Enigma.Core</c> or BouncyCastle bump (1.0.0's archive),
/// or in Zstandard, arriving through a <c>ZstdSharp.Port</c> bump (1.7.0's).
/// </para>
/// <para>
/// A failure here is not a stale fixture. It means archives people already hold can no longer be
/// opened.
/// </para>
/// </remarks>
public sealed class GoldenArchiveCompatibilityTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("1.7.0")]
    public async Task Verify_AcceptsAnArchiveWrittenByAnEarlierRelease(string release)
    {
        GoldenFixture golden = GoldenFixture.WrittenBy(release);

        VerificationResult verification = await Pipeline.Verification()
            .VerifyAsync(golden.ArchivePath, golden.Password, progress: null, Token);

        Assert.Equal(VerificationOutcome.Succeeded, verification.Outcome);
        Assert.Equal(golden.Password is not null, verification.IsEncrypted);

        // Not just the digest, when it is encrypted: every chunk's GCM tag was checked against a key
        // Argon2id had to re-derive, from the header the earlier release wrote, to exactly the same 32
        // bytes.
        Assert.Equal(golden.Password is null ? null : true, verification.PayloadAuthenticated);

        string sidecar = await File.ReadAllTextAsync(golden.SidecarPath, Token);
        Assert.StartsWith(verification.ActualSha256!, sidecar, System.StringComparison.Ordinal);
        Assert.Equal(verification.ExpectedSha256, verification.ActualSha256);
    }

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("1.7.0")]
    public async Task Restore_ReproducesTheTreeAnEarlierReleaseArchived(string release)
    {
        GoldenFixture golden = GoldenFixture.WrittenBy(release);
        using TempDirectory temp = new();

        RestoreResult restore = await Pipeline.Restore().RestoreAsync(
            golden.ArchivePath,
            temp.Resolve("restored"),
            golden.Password,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

        Assert.Equal(RestoreOutcome.Completed, restore.Outcome);
        Assert.Empty(restore.Skipped);

        // Byte-for-byte: the snapshot carries a SHA-256 per file, so this compares contents, not names.
        Assert.Equal(golden.ExpectedTree(), FileTree.Snapshot(temp.Resolve("restored/source")));
    }
}
