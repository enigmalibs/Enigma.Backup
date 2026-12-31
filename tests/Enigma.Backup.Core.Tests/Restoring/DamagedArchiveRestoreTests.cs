using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Archives;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// Restoring what is no archive, or no longer a whole one.
/// </summary>
public sealed class DamagedArchiveRestoreTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RestoreAsync_OfSomethingThatIsNotAnArchive_SaysSo()
    {
        using TempDirectory temp = new();
        string notAnArchive = temp.WriteFile("out/notes.txt", "just some text, definitely not an archive");

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(notAnArchive, temp.Resolve("restored")));

        Assert.Contains("not an Enigma Backup archive", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestoreAsync_OfAFileTooSmallToIdentify_SaysSo()
    {
        using TempDirectory temp = new();
        string tiny = temp.WriteFile("out/tiny.bin", "ab");

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(tiny, temp.Resolve("restored")));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task RestoreAsync_OfATruncatedArchive_SaysItIsIncomplete(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        for (int index = 0; index < 40; index++)
        {
            temp.WriteFile($"source/file-{index:00}.txt", new string((char)('a' + (index % 26)), 4096));
        }

        string archive = await BackupAsync(temp, compression);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Contains("damaged or incomplete", exception.Message, StringComparison.Ordinal);
    }

    /// <remarks>
    /// The last bytes of a gzip file are its checksum and its length, and those of a Zstandard frame close it.
    /// Every file is whole by then, but nothing says so any more.
    /// </remarks>
    [Theory]
    [InlineData(CompressionAlgorithm.Zstd, 1)]
    [InlineData(CompressionAlgorithm.Gzip, 1)]
    [InlineData(CompressionAlgorithm.Gzip, 8)]
    [InlineData(CompressionAlgorithm.Gzip, 9)]
    public async Task RestoreAsync_OfAnArchiveThatOnlyLacksItsEnd_SaysItIsIncomplete(CompressionAlgorithm compression, int missing)
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string archive = await BackupAsync(temp, compression);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length - missing);
        }

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Contains("damaged or incomplete", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestoreAsync_OfATarCutShortInsideAWholeGzipStream_LeavesNothingUnderTheFilesName()
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("out/hand-made.tar.gz");
        await WriteTarballAsync(archive, (TarEntryType.RegularFile, "source/a.txt", new string('a', 4096)));
        MemoryStream tar = new();
        await using (GZipStream whole = new(File.OpenRead(archive), CompressionMode.Decompress))
        {
            await whole.CopyToAsync(tar, Token);
        }

        await using (GZipStream cut = new(File.Create(archive), CompressionLevel.Fastest))
        {
            // The headers take 1.5 KiB, so this ends inside the file. The gzip stream itself is flawless.
            await cut.WriteAsync(tar.GetBuffer().AsMemory(0, 3 * 1024), Token);
        }

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(archive, temp.Resolve("restored")));

        Assert.Empty(Directory.GetFiles(temp.Resolve("restored"), "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Gzip)]
    public async Task RestoreAsync_OfAnArchiveCutShortInsideAFile_LeavesTheOneItWasReplacingAsItWas(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        string archive = await BackupAsync(temp, compression);
        string existing = temp.WriteFile("restored/source/large.bin", "mine");
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        await Assert.ThrowsAsync<ArchiveFormatException>(() => RestoreAsync(
            archive,
            temp.Resolve("restored"),
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite())));

        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
    }
}
