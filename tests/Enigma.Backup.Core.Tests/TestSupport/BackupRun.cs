using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>The backup that the tests of a run make: the folder <c>source</c> into the folder <c>out</c>, at a time that stands still.</summary>
public static class BackupRun
{
    public static readonly DateTimeOffset RunTime = new(2026, 7, 31, 23, 45, 6, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Writes a file that does not compress, large enough to reach the disk before it is finished.</summary>
    public static string WriteNoise(TempDirectory temp, string relativePath)
    {
        string path = temp.WriteFile(relativePath, string.Empty);
        File.WriteAllBytes(path, RandomNumberGenerator.GetBytes(4 * 1024 * 1024));

        return path;
    }

    public static Task<BackupResult> RunAsync(
        TempDirectory temp,
        string profileName = "Documents",
        IProgress<BackupProgress>? progress = null,
        string[]? extraInputs = null) =>
        Pipeline.Backup(Clock()).RunAsync(
            Profile(temp, profileName, extraInputs),
            password: null,
            Strict(),
            progress,
            Token);

    public static BackupProfile Profile(TempDirectory temp, string profileName = "Documents", string[]? extraInputs = null) =>
        Pipeline.Profile(
            profileName,
            temp.Resolve("out"),
            CompressionAlgorithm.Zstd,
            [temp.Resolve("source"), .. extraInputs ?? []]);

    public static TimeProvider Clock() => new FixedTimeProvider(RunTime);

    public static IBackupErrorHandler Strict() => new ScriptedErrorHandler(BackupErrorDecision.Abort());
}
