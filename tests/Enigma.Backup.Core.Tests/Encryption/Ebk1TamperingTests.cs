using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.EncryptedArchives;

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// Everything that goes wrong with an encrypted archive is caught, named, and reported before a single byte of it
/// is written to the user's disk.
/// </summary>
public sealed class Ebk1TamperingTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Backup_ThatIsCancelled_LeavesNoHalfWrittenContainer()
    {
        using TempDirectory temp = new();
        temp.CreateDirectory("source");
        for (int index = 0; index < 20; index++)
        {
            File.WriteAllBytes(temp.Resolve($"source/file-{index:00}.bin"), RandomBytes(4096));
        }

        using CancellationTokenSource cancellation = new();
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase == BackupPhase.Archiving && report.FilesProcessed == 3)
            {
                cancellation.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Pipeline.Backup(encryption: Pipeline.FastEncryption(1024))
                .RunAsync(EncryptingProfile(temp), Password, Strict(), progress, cancellation.Token));

        // A container with no end-of-stream marker is exactly the file that must not survive: it looks
        // like a backup and is not one.
        Assert.Empty(Directory.GetFiles(temp.Resolve("out")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Restore_OfAnArchiveWithATamperedChunk_Fails(int chunkIndex)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, payloadFiles: 12);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(archive);
        Assert.True(chunks.Count > 3, $"The test needs several chunks, but the archive has {chunks.Count}.");

        Ebk1File.FlipByte(archive, chunks[chunkIndex].CiphertextOffset);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.WrongPasswordOrCorrupted, exception.Problem);
    }

    [Fact]
    public async Task Restore_OfAnArchiveWithATamperedTag_Fails()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(archive);

        Ebk1File.FlipByte(archive, chunks[0].TagOffset);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.WrongPasswordOrCorrupted, exception.Problem);
    }

    [Fact]
    public async Task Restore_OfAnArchiveWhoseChunksWereReordered_Fails()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, payloadFiles: 12);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(archive);
        Assert.True(chunks.Count > 3, $"The test needs several chunks, but the archive has {chunks.Count}.");

        // Every byte of the file is still a byte the backup wrote, and every tag is still its own
        // chunk's tag. Only the order changed — which the counter baked into each nonce and each
        // chunk's associated data is there to catch.
        Ebk1File.SwapChunks(archive, chunks[0], chunks[1]);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.WrongPasswordOrCorrupted, exception.Problem);
    }

    [Fact]
    public async Task Restore_OfAnArchiveWithATamperedHeader_Fails()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);

        // The header is not encrypted, but it is authenticated: it is the first half of every chunk's
        // associated data, so changing one byte of the salt breaks the very first tag.
        Ebk1File.FlipByte(archive, Ebk1File.SaltOffset);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.WrongPasswordOrCorrupted, exception.Problem);
    }

    [Theory]
    [InlineData("halfway through the header")]
    [InlineData("halfway through a chunk")]
    [InlineData("on a chunk boundary")]
    public async Task Restore_OfATruncatedContainer_SaysItIsIncomplete(string where)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, payloadFiles: 12);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(archive);
        Assert.True(chunks.Count > 3, $"The test needs several chunks, but the archive has {chunks.Count}.");

        long length = where switch
        {
            "halfway through the header" => Ebk1File.SaltOffset - 2,
            "halfway through a chunk" => chunks[1].CiphertextOffset + 3,

            // The interesting one: the file stops exactly where a chunk ends, so every chunk it still
            // has decrypts perfectly. Nothing about the ciphertext says the payload is short — only
            // running out of file before the end-of-stream marker does.
            _ => chunks[^2].Offset,
        };

        Ebk1File.Truncate(archive, length);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.Truncated, exception.Problem);
        Assert.Contains("incomplete", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AContainerMissingOnlyItsEndOfStreamMarker_IsNeverTakenForAWholeOne()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp, payloadFiles: 12);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(backup.OutputPath);

        // Cut off nothing but the marker. Every byte of payload is still there and still
        // authenticates, so a restore writes every file — and then says that the archive was cut short,
        // because the marker is there to say it was not.
        Ebk1File.Truncate(backup.OutputPath, chunks[^1].Offset);
        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(backup.OutputPath, temp.Resolve("restored"), Password));

        Assert.Contains("incomplete", exception.Message, StringComparison.Ordinal);
        Assert.Equal(
            FileTree.Snapshot(temp.Resolve("source")),
            FileTree.Snapshot(temp.Resolve("restored/source")));

        VerificationResult result = await VerifyAsync(backup.OutputPath, Password);

        Assert.False(result.PayloadAuthenticated);
        Assert.Equal(VerificationOutcome.HashMismatch, result.Outcome);
    }

    [Fact]
    public async Task Verify_OfAContainerWithDataAppendedToIt_Fails()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp);

        await File.AppendAllTextAsync(backup.OutputPath, "and something extra", Token);

        VerificationResult result = await VerifyAsync(backup.OutputPath, Password);

        // The checksum notices first, because the file grew — but the container notices too, on its
        // own terms: there is nothing legitimate after the end-of-stream marker.
        Assert.Equal(VerificationOutcome.HashMismatch, result.Outcome);
        Assert.False(result.PayloadAuthenticated);
    }

    [Fact]
    public async Task Verify_OfAContainerWithATamperedChunk_ReportsBothProblems()
    {
        using TempDirectory temp = new();
        BackupResult backup = await BackupResultAsync(temp);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(backup.OutputPath);

        Ebk1File.FlipByte(backup.OutputPath, chunks[0].CiphertextOffset);

        VerificationResult result = await VerifyAsync(backup.OutputPath, Password);

        Assert.Equal(VerificationOutcome.HashMismatch, result.Outcome);
        Assert.False(result.PayloadAuthenticated);
        Assert.NotEqual(backup.Sha256, result.ActualSha256);

        // The whole file was still read: a failed decryption does not cost the checksum its coverage.
        Assert.Equal(new FileInfo(backup.OutputPath).Length, result.BytesRead);
    }
}
