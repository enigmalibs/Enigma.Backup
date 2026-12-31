using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.EncryptedArchives;

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// When an archive asks for its password, and what a wrong or a missing one leads to.
/// </summary>
public sealed class ArchivePasswordTests
{
    private const string WrongPassword = "correct horse battery stapl";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Backup_WithAnEncryptingProfileAndNoPassword_Throws()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile profile = EncryptingProfile(temp);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Pipeline.Backup().RunAsync(profile, password: null, Strict(), progress: null, Token));

        // Nothing was created: the refusal happens before the scan, not halfway through a run.
        Assert.False(Directory.Exists(temp.Resolve("out")));
    }

    [Fact]
    public async Task Restore_WithTheWrongPassword_SaysSo()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), WrongPassword));

        Assert.Equal(EncryptedArchiveProblem.WrongPasswordOrCorrupted, exception.Problem);
        Assert.Contains("password is wrong", exception.Message, StringComparison.Ordinal);

        // The failure comes before anything is written: nothing is authenticated, so nothing is trusted.
        Assert.Empty(Directory.GetFileSystemEntries(temp.Resolve("restored")));
    }

    [Fact]
    public async Task Restore_WithoutAPassword_AsksForOne()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), password: null));

        Assert.Equal(EncryptedArchiveProblem.PasswordRequired, exception.Problem);
        Assert.Contains("is encrypted", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Restore_OfAnUnencryptedArchive_IgnoresAPassword()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), CompressionAlgorithm.Zstd, temp.Resolve("source"));

        BackupResult backup = await Pipeline.Backup().RunAsync(profile, password: null, Strict(), progress: null, Token);
        RestoreResult restore = await RestoreAsync(backup.OutputPath, temp.Resolve("restored"), Password);

        Assert.Equal(RestoreOutcome.Completed, restore.Outcome);
        Assert.Equal("hello", await File.ReadAllTextAsync(temp.Resolve("restored/source/a.txt"), Token));
    }

    [Fact]
    public async Task Verify_WithTheWrongPassword_BlamesThePasswordRatherThanTheFile()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp);

        VerificationResult result = await VerifyAsync(backup.OutputPath, WrongPassword);

        Assert.Equal(VerificationOutcome.AuthenticationFailed, result.Outcome);
        Assert.False(result.Succeeded);
        Assert.False(result.PayloadAuthenticated);
        Assert.True(result.IsEncrypted);

        // The digest still matches, and the message is allowed to be that specific because of it.
        Assert.Equal(backup.Sha256, result.ActualSha256);
        Assert.Contains("the password is wrong", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NeedsPassword_IsAnsweredFromTheMarkerAlone()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp);

        Assert.True(await Pipeline.Verification().NeedsPasswordAsync(backup.OutputPath, Token));

        // Nothing after the marker matters: the question costs the same however large the archive is.
        await File.WriteAllBytesAsync(backup.OutputPath, "EBK1"u8.ToArray(), Token);
        Assert.True(await Pipeline.Verification().NeedsPasswordAsync(backup.OutputPath, Token));
    }

    [Fact]
    public async Task NeedsPassword_IsAboutTheArchiveAloneWhateverItsChecksumFileSays()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile plain = EncryptingProfile(temp);
        plain.Encrypt = false;
        BackupResult unencrypted = await Pipeline.Backup().RunAsync(plain, password: null, Strict(), progress: null, Token);
        BackupResult encrypted = await BackupResultAsync(temp);

        Assert.False(await Pipeline.Verification().NeedsPasswordAsync(unencrypted.OutputPath, Token));

        await File.WriteAllTextAsync(encrypted.SidecarPath, "not a digest", Token);
        Assert.True(await Pipeline.Verification().NeedsPasswordAsync(encrypted.OutputPath, Token));
        File.Delete(encrypted.SidecarPath);
        Assert.True(await Pipeline.Verification().NeedsPasswordAsync(encrypted.OutputPath, Token));

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            Pipeline.Verification().NeedsPasswordAsync(temp.Resolve("out/gone.tar.zst"), Token));
    }

    [Fact]
    public async Task Verify_WithoutAPassword_ChecksTheFileButNotItsContents()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp);

        VerificationResult result = await VerifyAsync(backup.OutputPath, password: null);

        Assert.Equal(VerificationOutcome.PasswordRequired, result.Outcome);
        Assert.True(result.IsEncrypted);
        Assert.Null(result.PayloadAuthenticated);
        Assert.Equal(backup.Sha256, result.ActualSha256);
        Assert.Equal(new FileInfo(backup.OutputPath).Length, result.BytesRead);
    }

    /// <remarks>
    /// Nothing can interrupt a derivation, so the cancellation has to leave it behind. Here it only ends once the
    /// verification has: were it waited for, neither would, and the time limit is there for that case alone.
    /// </remarks>
    [Fact(Timeout = 60_000)]
    public async Task Verify_CancelledWhileTheKeyIsBeingDerived_DoesNotWaitForIt()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);
        using GatedKeyDerivation derivation = new();
        using CancellationTokenSource cancellation = new();

        Task<VerificationResult> verification = Pipeline.Verification(keyDerivation: derivation)
            .VerifyAsync(archive, Password, progress: null, cancellation.Token);
        await derivation.Started.WaitAsync(TestContext.Current.CancellationToken);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestContext.Current.CancellationToken));
        Assert.False(derivation.Finished.IsCompleted);

        derivation.Open();
        await derivation.Finished;
    }

    /// <summary>A key derivation that takes until the test lets it go.</summary>
    private sealed class GatedKeyDerivation : IKeyDerivation, IDisposable
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _gate = new();

        /// <summary>Completes when the key is being derived.</summary>
        public Task Started => _started.Task;

        /// <summary>Completes when it has been.</summary>
        public Task Finished => _finished.Task;

        public void Open() => _gate.Set();

        public byte[] DeriveKey(byte[] password, byte[] salt, int memoryKiB, int iterations, int parallelism)
        {
            _started.SetResult();
            _gate.Wait();
            _finished.SetResult();

            return new byte[IKeyDerivation.KeyLength];
        }

        public void Dispose() => _gate.Dispose();
    }
}
