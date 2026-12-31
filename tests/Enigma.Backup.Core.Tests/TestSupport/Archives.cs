using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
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

    /// <summary>
    /// Writes a tarball by hand, so a restore can be given the entries a well-behaved backup would
    /// never produce.
    /// </summary>
    public static async Task WriteTarballAsync(string path, params (TarEntryType Type, string Name, string? Content)[] entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using FileStream file = File.Create(path);
        await using (GZipStream gzip = new(file, CompressionLevel.Fastest, leaveOpen: true))
        {
            await using TarWriter tar = new(gzip, TarEntryFormat.Pax, leaveOpen: true);

            foreach ((TarEntryType type, string name, string? content) in entries)
            {
                PaxTarEntry entry = new(type, name);

                if (type == TarEntryType.SymbolicLink)
                {
                    entry.LinkName = "a.txt";
                }
                else if (content is not null)
                {
                    entry.DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
                }

                await tar.WriteEntryAsync(entry, TestContext.Current.CancellationToken);
            }
        }
    }

    /// <summary>Restores an archive holding one large file, and cancels once part of it has been written.</summary>
    public static async Task<OperationCanceledException> CancelMidFileAsync(string archive, string destination, Action? beforeCancelling = null)
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (report.BytesRestored > 0 && report.FilesRestored == 0 && !cancellation.IsCancellationRequested)
            {
                beforeCancelling?.Invoke();
                cancellation.Cancel();
            }
        });

        return await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Pipeline.Restore().RestoreAsync(
            archive,
            destination,
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress,
            cancellation.Token));
    }
}
