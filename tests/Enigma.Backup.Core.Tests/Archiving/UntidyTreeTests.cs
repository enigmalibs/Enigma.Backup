using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;

namespace Enigma.Backup.Core.Tests.Archiving;

/// <summary>
/// The round trip of <see cref="RoundTripTests"/> with a folder nobody tidied up, through every kind of archive,
/// and read back by other programs as well.
/// </summary>
public sealed class UntidyTreeTests
{
    private const string Password = "correct horse battery staple";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd, false)]
    [InlineData(CompressionAlgorithm.Zstd, true)]
    [InlineData(CompressionAlgorithm.Gzip, false)]
    [InlineData(CompressionAlgorithm.Gzip, true)]
    [InlineData(CompressionAlgorithm.Zip, false)]
    public async Task BackupVerifyRestore_BringsBackEverythingButThePipe(CompressionAlgorithm compression, bool encrypt)
    {
        using TempDirectory temp = new();
        UntidyTree tree = UntidyTree.Create(temp);

        BackupResult backup = await BackupAsync(temp, tree, compression, encrypt);
        VerificationResult verification = await Pipeline.Verification()
            .VerifyAsync(backup.OutputPath, encrypt ? Password : null, progress: null, Token);
        RestoreResult restore = await Pipeline.Restore().RestoreAsync(
            backup.OutputPath,
            temp.Resolve("restored"),
            encrypt ? Password : null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

        Assert.Equal(VerificationOutcome.Succeeded, verification.Outcome);
        Assert.Equal(RestoreOutcome.Completed, restore.Outcome);
        Assert.Empty(restore.Skipped);
        AssertRestored(tree, temp.Resolve("restored/untidy"), hasDetails: compression != CompressionAlgorithm.Zip);
    }

    [Fact]
    public async Task ABackup_SaysWhatItLeftOutAndWhatItChanged()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Elsewhere the tree holds nothing worth a word.");

        using TempDirectory temp = new();
        UntidyTree tree = UntidyTree.Create(temp);

        BackupResult backup = await BackupAsync(temp, tree, CompressionAlgorithm.Zstd, encrypt: false);

        Assert.Empty(backup.Skipped);
        Assert.Empty(backup.Warnings);
        Assert.Equal(
            [ScanWarningKind.SpecialFileSkipped, ScanWarningKind.FileLinkFollowed, ScanWarningKind.NameNotPortable],
            backup.ScanWarnings.Select(static warning => warning.Kind));
        Assert.Equal(tree.Pipe, backup.ScanWarnings[0].Path);
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task Tar_ReadsTheSameTreeOutOfAnArchive(CompressionAlgorithm compression)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Other systems' tar reads other names.");

        using TempDirectory temp = new();
        UntidyTree tree = UntidyTree.Create(temp);
        BackupResult backup = await BackupAsync(temp, tree, compression, encrypt: false);

        await StockTool.RunOrSkipAsync("tar", "--extract", "--preserve-permissions", "--file", backup.OutputPath, "--directory", temp.CreateDirectory("restored"));

        AssertRestored(tree, temp.Resolve("restored/untidy"), hasDetails: true);
    }

    [Fact]
    public async Task Unzip_ReadsTheSameTreeOutOfAnArchive()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Other systems' unzip reads other names.");

        using TempDirectory temp = new();
        UntidyTree tree = UntidyTree.Create(temp);
        BackupResult backup = await BackupAsync(temp, tree, CompressionAlgorithm.Zip, encrypt: false);

        // -^ keeps the tab and the line break in the names, which it would otherwise leave out.
        await StockTool.RunOrSkipAsync("unzip", "-q", "-^", backup.OutputPath, "-d", temp.Resolve("restored"));

        AssertRestored(tree, temp.Resolve("restored/untidy"), hasDetails: false);
    }

    private static void AssertRestored(UntidyTree tree, string restored, bool hasDetails)
    {
        Assert.Equal(tree.Contents, FileTree.Snapshot(restored));

        if (hasDetails)
        {
            Assert.Empty(tree.Details.Except(FileTree.Details(restored)));
        }
    }

    private static Task<BackupResult> BackupAsync(TempDirectory temp, UntidyTree tree, CompressionAlgorithm compression, bool encrypt)
    {
        BackupProfile profile = Pipeline.Profile("Untidy", temp.Resolve("out"), compression, tree.Root);
        profile.Encrypt = encrypt;

        return Pipeline.Backup().RunAsync(
            profile,
            encrypt ? Password : null,
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);
    }
}
