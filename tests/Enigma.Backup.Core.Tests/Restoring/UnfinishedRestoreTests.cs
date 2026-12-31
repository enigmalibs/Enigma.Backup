using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Archives;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// What a restore that stops inside a file leaves behind.
/// </summary>
public sealed class UnfinishedRestoreTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task RestoreAsync_CancelledInTheMiddleOfAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/large.bin", "mine");

        await CancelMidFileAsync(archive, temp.Resolve("restored"));

        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task RestoreAsync_WhenTheDiskFillsUpInTheMiddleOfAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        if (!OpenFile.CanBreak)
        {
            Assert.Skip("A file can only be broken while it is open on Linux.");
        }

        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/big.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/big.bin", "the version on disk");
        string folder = Path.GetDirectoryName(existing)!;
        bool broken = false;

        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (!broken && report.BytesRestored > 0)
            {
                broken = true;
                OpenFile.Break(Assert.Single(Directory.GetFiles(folder), file => file != existing));
            }
        });

        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort());

        RestoreResult result = await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()),
            errors,
            progress,
            Token);

        // An archive that is fine must not be called damaged because the disk is full.
        BackupError error = Assert.Single(errors.Errors);
        Assert.Equal(BackupErrorKind.WriteFailed, error.Kind);
        Assert.Equal(existing, error.Path);
        Assert.DoesNotContain("damaged", error.Message, StringComparison.Ordinal);
        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Equal([existing], Directory.GetFiles(folder));
        Assert.Equal("the version on disk", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_CancelledInTheMiddleOfANewFile_LeavesNothingUnderItsName()
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp);

        await CancelMidFileAsync(archive, temp.Resolve("restored"));

        Assert.Empty(Directory.GetFiles(temp.Resolve("restored"), "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task RestoreAsync_WhenTheUnfinishedFileCannotBeDeleted_SaysWhereItIs()
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/big.bin");
        string archive = await BackupAsync(temp);
        string folder = temp.CreateDirectory("restored/source");

        try
        {
            OperationCanceledException exception = await CancelMidFileAsync(archive, temp.Resolve("restored"), () =>
            {
                if (!AccessDenial.TryLockFolder(folder))
                {
                    Assert.Skip("This machine cannot keep this user from deleting a file.");
                }
            });

            Assert.Equal(Assert.Single(Directory.GetFiles(folder)), exception.LeftoverFile);
        }
        finally
        {
            AccessDenial.UnlockFolder(folder);
        }
    }
}
