using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.BackupRun;

namespace Enigma.Backup.Core.Tests.Backups;

/// <summary>
/// What a backup writes, and what it says about it.
/// </summary>
public sealed class BackupServiceTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RunAsync_LetsOnlyTheOwnerReadTheArchive_FromItsFirstByteOn()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows gives a file the access rules of its folder.");

        // The skip above is no guard to the compiler.
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        HashSet<UnixFileMode> seen = [];
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase is BackupPhase.Archiving or BackupPhase.Finishing && !OperatingSystem.IsWindows())
            {
                seen.Add(File.GetUnixFileMode(Assert.Single(Directory.GetFiles(temp.Resolve("out")))));
            }
        });

        BackupResult result = await RunAsync(temp, progress: progress);

        seen.Add(File.GetUnixFileMode(result.OutputPath));
        Assert.Equal([UnixFileMode.UserRead | UnixFileMode.UserWrite], seen);
    }

    [Fact]
    public async Task RunAsync_WritesASidecarThatSha256sumCanCheck()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp);

        string expected = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(result.OutputPath, Token)));
        string sidecar = await File.ReadAllTextAsync(result.SidecarPath, Token);

        Assert.Equal(result.OutputPath + ".sha256", result.SidecarPath);
        Assert.Equal(expected, result.Sha256);
        Assert.Equal($"{expected}  {Path.GetFileName(result.OutputPath)}\n", sidecar);
    }

    [Fact]
    public async Task RunAsync_ReportsWhatItArchived()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        temp.WriteFile("source/nested/b.txt", "world!");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(2, result.FileCount);
        Assert.Equal(2, result.DirectoryCount);
        Assert.Equal(11, result.BytesProcessed);
        Assert.Equal(new FileInfo(result.OutputPath).Length, result.ArchiveBytes);
        Assert.Empty(result.Skipped);
        Assert.Empty(result.Warnings);
        Assert.Empty(result.ScanWarnings);
    }

    [Fact]
    public async Task RunAsync_CarriesTheScansWarningsIntoTheSummary()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp, extraInputs: [temp.Resolve("source/a.txt")]);

        ScanWarning warning = Assert.Single(result.ScanWarnings);
        Assert.Equal(ScanWarningKind.NestedInputMerged, warning.Kind);
    }

    [Fact]
    public async Task RunAsync_ReportsProgressThroughEveryPhase()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        temp.WriteFile("source/b.txt", "world");

        List<BackupProgress> reports = [];
        await RunAsync(temp, progress: new SynchronousProgress<BackupProgress>(reports.Add));

        Assert.Equal(BackupPhase.Scanning, reports[0].Phase);
        Assert.Equal(0, reports[0].FileCount);
        Assert.Equal(BackupPhase.Completed, reports[^1].Phase);
        Assert.Equal(1.0, reports[^1].Fraction, precision: 10);
        Assert.Equal(2, reports[^1].FilesProcessed);

        BackupProgress firstFile = reports.First(report => report.Phase == BackupPhase.Archiving);
        Assert.Equal(temp.Resolve("source/a.txt"), firstFile.CurrentPath);
        Assert.Equal(2, firstFile.FileCount);
        Assert.Equal(10, firstFile.TotalBytes);
    }

    [Fact]
    public async Task RunAsync_ReportsProgressWhileASingleLargeFileIsBeingWritten()
    {
        using TempDirectory temp = new();
        Directory.CreateDirectory(temp.Resolve("source"));
        await File.WriteAllBytesAsync(temp.Resolve("source/big.bin"), new byte[4 * 1024 * 1024], Token);

        List<BackupProgress> reports = [];
        await RunAsync(temp, progress: new SynchronousProgress<BackupProgress>(reports.Add));

        // One report per megabyte of content, so the bar moves inside a single big file instead of
        // jumping from 0 to 100 when it finishes.
        List<BackupProgress> during = reports
            .Where(report => report.Phase == BackupPhase.Archiving && report.FilesProcessed == 0 && report.BytesProcessed > 0)
            .ToList();

        Assert.True(during.Count >= 3, $"expected several mid-file reports, got {during.Count}");
        Assert.Equal(during.OrderBy(report => report.BytesProcessed).Select(report => report.BytesProcessed), during.Select(report => report.BytesProcessed));
    }

    [Fact]
    public async Task RunAsync_WithAnEncryptingProfile_WritesAnEbk1Container()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile profile = Profile(temp);
        profile.Encrypt = true;

        BackupResult result = await Pipeline.Backup(Clock()).RunAsync(profile, "password", Strict(), progress: null, Token);

        // The naming and the bytes have to agree: `.enc` on the end, and the container's marker at the
        // front. Everything the container itself guarantees is covered by the Encryption tests.
        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst.enc"), result.OutputPath);
        Assert.Equal(1, result.FileCount);

        byte[] leading = new byte[4];
        using (FileStream file = File.OpenRead(result.OutputPath))
        {
            Assert.Equal(4, file.ReadAtLeast(leading, 4, throwOnEndOfStream: false));
        }

        Assert.Equal("EBK1"u8.ToArray(), leading);
    }

    [Fact]
    public async Task RunAsync_WithoutAnOutputDirectory_Throws()
    {
        using TempDirectory temp = new();
        BackupProfile profile = Profile(temp);
        profile.OutputDirectory = "   ";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Pipeline.Backup(Clock()).RunAsync(profile, password: null, Strict(), progress: null, Token));
    }

    [Fact]
    public async Task RunAsync_WithoutAProfileOrAHandler_Throws()
    {
        using TempDirectory temp = new();

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Pipeline.Backup(Clock()).RunAsync(null!, password: null, Strict(), progress: null, Token));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Pipeline.Backup(Clock()).RunAsync(Profile(temp), password: null, null!, progress: null, Token));
    }
}
