using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.EncryptedArchives;

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// The container's header and what is in it: what is read, what is refused, and that the written specification is
/// enough to make one.
/// </summary>
public sealed class Ebk1ContainerTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Restore_OfAContainerFromANewerVersion_SaysToUpgrade()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);

        Ebk1File.PatchByte(archive, Ebk1File.VersionOffset, 2);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.UnsupportedVersion, exception.Problem);
        Assert.Contains("this version of Enigma Backup only reads", exception.Message, StringComparison.Ordinal);
        Assert.Contains("newer version of the application", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Restore_OfAContainerWithAnUnknownKeyDerivation_SaysToUpgrade()
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);

        Ebk1File.PatchByte(archive, Ebk1File.KdfIdOffset, 9);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.UnsupportedKeyDerivation, exception.Problem);
        Assert.Contains("this version of Enigma Backup does not know", exception.Message, StringComparison.Ordinal);
        Assert.Contains("newer version of the application", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("an impossible chunk size")]
    [InlineData("an impossible memory cost")]
    [InlineData("a salt that is too short")]
    public async Task Restore_OfAContainerWithAnImpossibleHeaderField_IsRefused(string field)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);
        Ebk1HeaderView header = Ebk1File.ReadHeader(archive);

        switch (field)
        {
            case "an impossible chunk size":
                // A reader that believed this would try to allocate 4 GiB before reading a byte.
                Ebk1File.PatchUInt32(archive, Ebk1File.SaltOffset + header.Salt.Length, uint.MaxValue);
                break;

            case "an impossible memory cost":
                Ebk1File.PatchUInt32(archive, Ebk1File.MemoryKiBOffset, uint.MaxValue);
                break;

            default:
                Ebk1File.PatchByte(archive, Ebk1File.SaltLengthOffset, 0);
                break;
        }

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.MalformedHeader, exception.Problem);
    }

    [Theory]
    [InlineData("memory", 1024 * 1024 + 1)]
    [InlineData("passes", 65)]
    [InlineData("lanes", 17)]
    [InlineData("chunk size", 64 * 1024 * 1024 + 1)]
    public async Task Restore_OfAContainerAskingForMoreThanAnAppShouldGive_IsRefused(string field, int value)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp);
        int offset = field switch
        {
            "memory" => Ebk1File.MemoryKiBOffset,
            "passes" => Ebk1File.IterationsOffset,
            "lanes" => Ebk1File.ParallelismOffset,
            _ => Ebk1File.SaltOffset + Ebk1File.ReadHeader(archive).Salt.Length,
        };
        Ebk1File.PatchUInt32(archive, offset, (uint)value);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.MalformedHeader, exception.Problem);
    }

    [Fact]
    public async Task Restore_OfAContainerAtTheLimitOfPassesAndLanes_Works()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        Ebk1Options costly = new() { Iterations = Ebk1Options.MaxIterations, Parallelism = Ebk1Options.MaxParallelism, MemoryKiB = 1024 };
        BackupResult backup = await Pipeline.Backup(encryption: costly)
            .RunAsync(EncryptingProfile(temp), Password, Strict(), progress: null, Token);

        RestoreResult restore = await RestoreAsync(backup.OutputPath, temp.Resolve("restored"), Password);

        Assert.Equal(1, restore.FileCount);
    }

    [Fact]
    public async Task Restore_OfAFileThatOnlyClaimsToBeAContainer_IsRefused()
    {
        using TempDirectory temp = new();
        Directory.CreateDirectory(temp.Resolve("out"));
        string archive = temp.Resolve("out/backup.tar.zst.enc");
        await File.WriteAllBytesAsync(archive, [.. "EBK1"u8, 1, 1, 0, 0], Token);

        EncryptedArchiveException exception = await Assert.ThrowsAsync<EncryptedArchiveException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Equal(EncryptedArchiveProblem.Truncated, exception.Problem);
    }

    [Fact]
    public async Task Restore_OfAContainerHoldingSomethingOtherThanAnArchive_IsRefused()
    {
        using TempDirectory temp = new();

        // A container whose payload is neither a zstd frame nor a gzip member: correctly encrypted,
        // correctly authenticated, and still not an archive.
        string archive = await WriteContainerAsync(temp, "this is not a compressed tarball, however well sealed it is"u8.ToArray());

        ArchiveFormatException exception = await Assert.ThrowsAsync<ArchiveFormatException>(() =>
            RestoreAsync(archive, temp.Resolve("restored"), Password));

        Assert.Contains("not an Enigma Backup archive", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Restore_OfAContainerBuiltFromTheSpecification_Works()
    {
        using TempDirectory temp = new();

        // The payload here is a real archive taken from a real backup, but the container around it was
        // written by TestSupport/Ebk1Writer, straight from the format spec. If the two implementations
        // did not agree on the header layout, the nonce, or the associated data, this could not open.
        temp.WriteFile("source/a.txt", "hello from a container this application did not write");
        BackupProfile plain = Pipeline.Profile("Documents", temp.Resolve("plain"), CompressionAlgorithm.Zstd, temp.Resolve("source"));
        BackupResult unencrypted = await Pipeline.Backup().RunAsync(plain, password: null, Strict(), progress: null, Token);

        string archive = await WriteContainerAsync(temp, await File.ReadAllBytesAsync(unencrypted.OutputPath, Token));
        RestoreResult restore = await RestoreAsync(archive, temp.Resolve("restored"), Password);

        Assert.Equal(RestoreOutcome.Completed, restore.Outcome);
        Assert.Equal(
            "hello from a container this application did not write",
            await File.ReadAllTextAsync(temp.Resolve("restored/source/a.txt"), Token));
    }

    /// <summary>Writes a container built by <see cref="Ebk1Writer"/> into the temp directory.</summary>
    private static async Task<string> WriteContainerAsync(TempDirectory temp, byte[] payload)
    {
        Directory.CreateDirectory(temp.Resolve("out"));
        string archive = temp.Resolve("out/backup.tar.zst.enc");
        await File.WriteAllBytesAsync(archive, Ebk1Writer.Create(Password, payload), Token);

        return archive;
    }
}
