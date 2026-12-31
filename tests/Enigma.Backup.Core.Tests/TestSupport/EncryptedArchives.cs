using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Verification;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>Encrypted archives of incompressible files, and what is done with them.</summary>
public static class EncryptedArchives
{
    public const string Password = "correct horse battery staple";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static BackupProfile EncryptingProfile(TempDirectory temp, CompressionAlgorithm compression = CompressionAlgorithm.Zstd)
    {
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source"));
        profile.Encrypt = true;

        return profile;
    }

    public static async Task<string> BackupAsync(TempDirectory temp, int payloadFiles = 1) =>
        (await BackupResultAsync(temp, payloadFiles)).OutputPath;

    public static Task<BackupResult> BackupResultAsync(TempDirectory temp, int payloadFiles = 1)
    {
        temp.CreateDirectory("source");

        for (int index = 0; index < payloadFiles; index++)
        {
            File.WriteAllBytes(temp.Resolve($"source/file-{index:00}.bin"), RandomBytes(4096));
        }

        return Pipeline.Backup(encryption: Pipeline.FastEncryption(1024))
            .RunAsync(EncryptingProfile(temp), Password, Strict(), progress: null, Token);
    }

    /// <summary>
    /// Incompressible content, so the payload cannot shrink to a single chunk and quietly disarm the
    /// tests that need several of them.
    /// </summary>
    /// <param name="length">How many bytes to produce.</param>
    public static byte[] RandomBytes(int length)
    {
        byte[] contents = new byte[length];
        Random.Shared.NextBytes(contents);

        return contents;
    }

    public static Task<RestoreResult> RestoreAsync(string archivePath, string destination, string? password) =>
        Pipeline.Restore().RestoreAsync(
            archivePath,
            destination,
            password,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

    public static Task<VerificationResult> VerifyAsync(string archivePath, string? password) =>
        Pipeline.Verification().VerifyAsync(archivePath, password, progress: null, Token);

    public static IBackupErrorHandler Strict() => new ScriptedErrorHandler(BackupErrorDecision.Abort());
}
