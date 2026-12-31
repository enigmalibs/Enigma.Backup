using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;

namespace Enigma.Backup.Core.Tests.Verification;

/// <summary>
/// The half of a verification that a checksum cannot answer: whether what is in the archive can be restored.
/// </summary>
public sealed class ContentsCheckTests
{
    private const string Password = "correct horse battery staple";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<CompressionAlgorithm> EveryFormat => [.. Enum.GetValues<CompressionAlgorithm>()];

    [Theory]
    [MemberData(nameof(EveryFormat))]
    public async Task AGoodArchive_IsReadToTheEnd_AndNothingIsWritten(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, compression);
        string[] before = Listing(temp);

        VerificationResult result = await VerifyAsync(archive);

        Assert.Equal(VerificationOutcome.Succeeded, result.Outcome);
        Assert.True(result.ContentsRead);
        Assert.Equal(2, result.FileCount);
        Assert.Equal(2, result.DirectoryCount);
        Assert.Empty(result.LeftOut);
        Assert.Equal(before, Listing(temp));
    }

    /// <remarks>The checksum is made to fit, so the file is "unchanged": only reading it can find this.</remarks>
    [Theory]
    [MemberData(nameof(EveryFormat))]
    public async Task AnArchiveThatMatchesItsChecksumAndCannotBeRestored_Fails(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, compression);
        using (FileStream file = new(archive, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length * 2 / 3);
        }

        WriteChecksum(archive);

        VerificationResult result = await VerifyAsync(archive);

        Assert.Equal(VerificationOutcome.ContentsUnreadable, result.Outcome);
        Assert.False(result.ContentsRead);
        Assert.Equal(result.ExpectedSha256, result.ActualSha256);
        Assert.Contains("cannot be restored", result.Message, StringComparison.Ordinal);
        Assert.EndsWith(".", result.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<ArchiveFormatException>(() => Archives.RestoreAsync(archive, temp.Resolve("restored")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AFileThatIsNoArchive_Fails(bool withChecksum)
    {
        using TempDirectory temp = new();
        string file = temp.WriteFile("notes.txt", "This is not an archive.");
        if (withChecksum)
        {
            WriteChecksum(file);
        }

        VerificationResult result = await VerifyAsync(file);

        Assert.Equal(VerificationOutcome.ContentsUnreadable, result.Outcome);
        Assert.Equal(Digest(file), result.ActualSha256);
    }

    [Theory]
    [MemberData(nameof(EveryFormat))]
    public async Task WithoutAChecksum_TheContentsAreReadAllTheSame(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, compression);
        File.Delete(archive + ".sha256");

        VerificationResult result = await VerifyAsync(archive);

        // A warning still: nothing proves that these are the bytes that were written.
        Assert.Equal(VerificationOutcome.SidecarMissing, result.Outcome);
        Assert.True(result.ContentsRead);
        Assert.Equal(2, result.FileCount);
        Assert.Contains("read to the end", result.Message, StringComparison.Ordinal);
    }

    /// <remarks>
    /// The contents do not compress, so Zstandard stores them as they are, where a changed bit still decompresses
    /// without complaint. Only the checksum the frame carries tells.
    /// </remarks>
    [Fact]
    public async Task WithoutAChecksum_AZstandardArchiveStillNoticesAChangedBit()
    {
        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/noise.bin");
        string archive = await Archives.BackupAsync(temp);
        File.Delete(archive + ".sha256");
        Ebk1File.FlipByte(archive, new FileInfo(archive).Length / 2);

        VerificationResult result = await VerifyAsync(archive);

        Assert.Equal(VerificationOutcome.ContentsUnreadable, result.Outcome);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnEncryptedArchiveWithoutAUsableChecksum_IsFullyVerifiedWithItsPassword(bool unreadable)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, CompressionAlgorithm.Zstd, Password);
        File.Delete(archive + ".sha256");
        if (unreadable)
        {
            await File.WriteAllTextAsync(archive + ".sha256", "not a digest", Token);
        }

        VerificationResult right = await VerifyAsync(archive, Password);
        VerificationResult wrong = await VerifyAsync(archive, "wrong");
        VerificationResult none = await VerifyAsync(archive);

        // Every block authenticates itself, which is all a checksum could have said and more.
        Assert.Equal(VerificationOutcome.Succeeded, right.Outcome);
        Assert.True(right.PayloadAuthenticated);
        Assert.Equal(2, right.FileCount);

        Assert.Equal(VerificationOutcome.AuthenticationFailed, wrong.Outcome);
        Assert.False(wrong.PayloadAuthenticated);

        Assert.Equal(VerificationOutcome.PasswordRequired, none.Outcome);
        Assert.Contains("nothing about it can be checked", none.Message, StringComparison.Ordinal);
        Assert.Equal(0, none.BytesRead);
    }

    [Fact]
    public async Task AWrongChecksumBesideAnEncryptedArchiveThatAuthenticates_SaysWhichOfTheTwoIsWrong()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, CompressionAlgorithm.Zstd, Password);
        await File.WriteAllTextAsync(archive + ".sha256", $"{new string('0', 64)}  x\n", Token);

        VerificationResult result = await VerifyAsync(archive, Password);

        Assert.Equal(VerificationOutcome.HashMismatch, result.Outcome);
        Assert.True(result.PayloadAuthenticated);
        Assert.Contains("the checksum file that is wrong", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EntriesARestoreWouldLeaveOut_AreListed()
    {
        using TempDirectory temp = new();
        string archive = temp.Resolve("foreign.tar.gz");
        await using (GZipStream gzip = new(File.Create(archive), CompressionLevel.Fastest))
        await using (TarWriter tar = new(gzip, TarEntryFormat.Pax))
        {
            await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, "good.txt") { DataStream = new MemoryStream("good"u8.ToArray()) }, Token);
            await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, "../outside.txt") { DataStream = new MemoryStream("bad"u8.ToArray()) }, Token);
            await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.SymbolicLink, "link") { LinkName = "good.txt" }, Token);
        }

        WriteChecksum(archive);

        VerificationResult result = await VerifyAsync(archive);

        Assert.Equal(VerificationOutcome.ContentsIncomplete, result.Outcome);
        Assert.True(result.ContentsRead);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(["../outside.txt", "link"], result.LeftOut.Select(entry => entry.Path));
        Assert.Contains("leave out 2 entries", result.Message, StringComparison.Ordinal);

        // It is the same list a restore ends with.
        Assert.Equal(result.LeftOut, (await Archives.RestoreAsync(archive, temp.Resolve("restored"))).Skipped);
    }

    [Theory]
    [MemberData(nameof(EveryFormat))]
    public async Task Progress_OnlyEverGrows_AndEndsAtTheTotal(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        Archives.WriteLargeFile(temp, "source/noise.bin");
        string archive = await Archives.BackupAsync(temp, compression);

        List<VerificationProgress> reports = [];
        await Pipeline.Verification().VerifyAsync(archive, password: null, new SynchronousProgress<VerificationProgress>(reports.Add), Token);

        // A zip is read twice, once for its digest and once for its contents.
        long expected = new FileInfo(archive).Length * (compression == CompressionAlgorithm.Zip ? 2 : 1);

        Assert.True(reports.Count > 3, $"Only {reports.Count} reports.");
        Assert.All(reports, report => Assert.Equal(expected, report.TotalBytes));
        Assert.Equal(reports.Select(report => report.BytesProcessed).Order(), reports.Select(report => report.BytesProcessed));
        Assert.Equal(expected, reports[^1].BytesProcessed);
    }

    [Fact]
    public async Task ComparingTheChecksum_AnswersThatAndReadsNothingElse()
    {
        using TempDirectory temp = new();
        string file = temp.WriteFile("notes.txt", "Not an archive, and that is not what is asked.");
        VerificationService service = Pipeline.Verification();

        Assert.Equal(VerificationOutcome.SidecarMissing, await service.CompareChecksumAsync(file, progress: null, Token));

        WriteChecksum(file);
        Assert.Equal(VerificationOutcome.Succeeded, await service.CompareChecksumAsync(file, progress: null, Token));

        await File.AppendAllTextAsync(file, "!", Token);
        Assert.Equal(VerificationOutcome.HashMismatch, await service.CompareChecksumAsync(file, progress: null, Token));

        await File.WriteAllTextAsync(file + ".sha256", "not a digest", Token);
        Assert.Equal(VerificationOutcome.SidecarUnreadable, await service.CompareChecksumAsync(file, progress: null, Token));

        await Assert.ThrowsAsync<FileNotFoundException>(() => service.CompareChecksumAsync(temp.Resolve("gone"), progress: null, Token));
    }

    /// <summary>Backs up two folders that hold a file each.</summary>
    private static async Task<string> BackupAsync(TempDirectory temp, CompressionAlgorithm compression, string? password = null)
    {
        temp.WriteFile("source/a.txt", string.Concat(Enumerable.Range(0, 2000).Select(static number => $"line {number}\n")));
        temp.WriteFile("source/inner/b.txt", "short");

        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source"));
        profile.Encrypt = password is not null;
        BackupResult result = await Pipeline.Backup()
            .RunAsync(profile, password, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress: null, Token);

        return result.OutputPath;
    }

    private static Task<VerificationResult> VerifyAsync(string archive, string? password = null) =>
        Pipeline.Verification().VerifyAsync(archive, password, progress: null, Token);

    private static string Digest(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));

    private static void WriteChecksum(string file) =>
        File.WriteAllText(file + ".sha256", $"{Digest(file)}  {Path.GetFileName(file)}\n");

    private static string[] Listing(TempDirectory temp) =>
        [.. Directory.EnumerateFileSystemEntries(temp.FullPath, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)];
}
