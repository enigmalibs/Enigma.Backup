using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Archiving;

/// <summary>
/// Files past the sizes at which the formats change shape: 4 GiB, where a zip needs its 64-bit fields, and 8 GiB,
/// where the size no longer fits a tar header's octal field.
/// </summary>
/// <remarks>
/// They write up to 18 GiB, so a normal run leaves them out: <c>dotnet test … -- --explicit only</c> runs them, with
/// <c>TMPDIR</c> on a real disk where the temporary folder is in memory.
/// </remarks>
public sealed class LargeFileTests
{
    private const long GiB = 1024L * 1024 * 1024;
    private const string Password = "correct horse battery staple";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory(Explicit = true)]
    [InlineData(CompressionAlgorithm.Zstd, false, 9 * GiB, false)]
    [InlineData(CompressionAlgorithm.Zstd, true, 9 * GiB, false)]
    [InlineData(CompressionAlgorithm.Gzip, false, 9 * GiB, false)]
    [InlineData(CompressionAlgorithm.Zip, false, 9 * GiB / 2, false)]
    [InlineData(CompressionAlgorithm.Zip, false, 9 * GiB / 2, true)]
    public async Task ALargeFileAndTheOneAfterIt_ComeBackWhole(CompressionAlgorithm compression, bool encrypt, long length, bool noise)
    {
        using TempDirectory temp = new();
        string large = temp.WriteFile("source/large.bin");
        WriteLarge(large, length, noise);
        temp.WriteFile("source/later.txt", "what comes after four gigabytes");
        BackupProfile profile = Pipeline.Profile("Large", temp.Resolve("out"), compression, temp.Resolve("source"));
        profile.Encrypt = encrypt;

        BackupResult backup = await Pipeline.Backup(encryption: Pipeline.FastEncryption(Ebk1Options.DefaultChunkSize)).RunAsync(
            profile,
            encrypt ? Password : null,
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);
        RestoreResult restore = await Pipeline.Restore().RestoreAsync(
            backup.OutputPath,
            temp.Resolve("restored"),
            encrypt ? Password : null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

        Assert.Empty(restore.Skipped);
        Assert.Equal(length, new FileInfo(temp.Resolve("restored/source/large.bin")).Length);
        Assert.Equal(await HashAsync(large), await HashAsync(temp.Resolve("restored/source/large.bin")));
        Assert.Equal("what comes after four gigabytes", await File.ReadAllTextAsync(temp.Resolve("restored/source/later.txt"), Token));

        if (OperatingSystem.IsLinux() && !encrypt)
        {
            // Other programs have to find their way around in it too.
            await StockTool.RunOrSkipAsync(
                compression == CompressionAlgorithm.Zip ? "unzip" : "tar",
                compression == CompressionAlgorithm.Zip ? ["-tqq", backup.OutputPath] : ["--list", "--file", backup.OutputPath]);
        }
    }

    /// <summary>Writes a file of a given length: a hole with a mark in every gigabyte, or what nothing can compress.</summary>
    private static void WriteLarge(string path, long length, bool noise)
    {
        using FileStream file = new(path, FileMode.Create, FileAccess.Write);
        byte[] block = new byte[(int)(GiB / 16)];
        Random random = new(20261231);
        random.NextBytes(block);

        if (noise)
        {
            // The same block again and again, which no compressor here looks back far enough to notice.
            for (long written = 0; written < length; written += block.Length)
            {
                file.Write(block.AsSpan(0, (int)Math.Min(block.Length, length - written)));
            }

            return;
        }

        file.SetLength(length);

        for (long offset = 0; offset < length; offset += GiB)
        {
            file.Position = offset;
            file.Write(block.AsSpan((int)(offset / GiB), 4096));
        }
    }

    private static async Task<string> HashAsync(string path)
    {
        await using FileStream file = File.OpenRead(path);

        return Convert.ToHexStringLower(await SHA256.HashDataAsync(file, Token));
    }
}
