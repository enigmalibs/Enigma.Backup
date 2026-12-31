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

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// The container streams can be written and read synchronously, because every stream can, and then hold a thread
/// while another does the work. No backup, verification or restore may ever take that way.
/// </summary>
/// <remarks>In a collection of its own, because it watches the whole process.</remarks>
[CollectionDefinition(nameof(BlockingBridgeTests), DisableParallelization = true)]
[Collection(nameof(BlockingBridgeTests))]
public sealed class BlockingBridgeTests
{
    private const string Password = "correct horse battery staple";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task NoRunOverAnEncryptedArchive_EverBlocksOnItsStream(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        temp.WriteFile("source/small.txt", "small");
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source"));
        profile.Encrypt = true;

        using BlockingCalls calls = new();

        BackupResult backup = await Pipeline.Backup().RunAsync(profile, Password, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress: null, Token);
        VerificationResult check = await Pipeline.Verification().VerifyAsync(backup.OutputPath, Password, progress: null, Token);
        RestoreResult restore = await RestoreAsync(backup.OutputPath, temp.Resolve("restored"));

        Assert.Equal(VerificationOutcome.Succeeded, check.Outcome);
        Assert.Equal(2, restore.FileCount);
        Assert.Empty(calls.Seen);
    }

    /// <remarks>An unfinished stream is closed too, and closing one writes to it.</remarks>
    [Fact]
    public async Task NorDoesOneThatStopsHalfWay()
    {
        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/big.bin");
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), CompressionAlgorithm.Zstd, temp.Resolve("source"));
        profile.Encrypt = true;
        BackupResult backup = await Pipeline.Backup().RunAsync(profile, Password, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress: null, Token);
        Ebk1File.FlipByte(backup.OutputPath, new FileInfo(backup.OutputPath).Length / 2);

        using BlockingCalls calls = new();
        using CancellationTokenSource cancellation = new();
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.BytesProcessed > 0)
            {
                cancellation.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Pipeline.Backup()
            .RunAsync(profile, Password, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress, cancellation.Token));
        await Assert.ThrowsAsync<EncryptedArchiveException>(() => RestoreAsync(backup.OutputPath, temp.Resolve("restored")));

        Assert.Empty(calls.Seen);
    }

    /// <remarks>Without this one, the others would pass just as well if they saw nothing at all.</remarks>
    [Fact]
    public void AUseOfTheBridge_WouldBeNoticed()
    {
        using BlockingCalls calls = new();

        BlockingCalls.MakeOne();

        Assert.Single(calls.Seen);
    }

    private static Task<RestoreResult> RestoreAsync(string archive, string destination) =>
        Pipeline.Restore().RestoreAsync(
            archive,
            destination,
            Password,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);
}
