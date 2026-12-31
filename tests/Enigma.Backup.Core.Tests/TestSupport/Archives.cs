using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>
/// The two steps every restore test takes: back up the folder <c>source</c> of a temporary directory, and
/// restore the archive somewhere. What a test does not say, it does not expect to be asked about.
/// </summary>
public static class Archives
{
    /// <summary>Backs up <c>source</c> and returns the archive's path.</summary>
    /// <param name="temp">Where <c>source</c> is, and where <c>out</c> is made.</param>
    /// <param name="compression">The archive to write.</param>
    public static async Task<string> BackupAsync(TempDirectory temp, CompressionAlgorithm compression = CompressionAlgorithm.Zstd)
    {
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source"));
        BackupResult result = await Pipeline.Backup().RunAsync(
            profile,
            password: null,
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            TestContext.Current.CancellationToken);

        return result.OutputPath;
    }

    /// <summary>Restores an archive; a question that was not expected ends the restore.</summary>
    /// <param name="archive">The archive to read.</param>
    /// <param name="destination">The folder to restore into.</param>
    /// <param name="conflicts">Answers for files that are already there.</param>
    /// <param name="errors">Answers for files that cannot be written.</param>
    /// <param name="progress">Lets a test act during the restore.</param>
    /// <param name="files">Where it writes; the disk when omitted.</param>
    public static Task<RestoreResult> RestoreAsync(
        string archive,
        string destination,
        IRestoreConflictHandler? conflicts = null,
        IBackupErrorHandler? errors = null,
        IProgress<RestoreProgress>? progress = null,
        IRestoreFileSystem? files = null) =>
        Pipeline.Restore(files: files).RestoreAsync(
            archive,
            destination,
            password: null,
            conflicts ?? new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            errors ?? new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress,
            TestContext.Current.CancellationToken);

    /// <summary>Writes a file that no compression shrinks and that takes several progress reports to restore.</summary>
    /// <param name="temp">Where to write it.</param>
    /// <param name="relativePath">The path inside it.</param>
    public static string WriteLargeFile(TempDirectory temp, string relativePath)
    {
        byte[] contents = new byte[4 * 1024 * 1024];
        new Random(20261226).NextBytes(contents);
        string path = temp.WriteFile(relativePath);
        File.WriteAllBytes(path, contents);

        return path;
    }
}
