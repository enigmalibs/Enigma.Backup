using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Archives;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// The dates and modes of what a restore writes, and a destination that does not take them.
/// </summary>
public sealed class RestoreMetadataTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RestoreAsync_WhileAFileIsBeingWritten_LetsOnlyItsOwnerReadIt()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no such modes.");

            return;
        }

        const UnixFileMode archived = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        using TempDirectory temp = new();
        WriteLargeFile(temp, "source/large.bin");
        File.SetUnixFileMode(temp.Resolve("source/large.bin"), archived);
        string archive = await BackupAsync(temp);
        string folder = temp.CreateDirectory("restored/source");
        UnixFileMode? during = null;

        await CancelMidFileAsync(
            archive,
            temp.Resolve("restored"),
            () => during = new FileInfo(Assert.Single(Directory.GetFiles(folder))).UnixFileMode);
        await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, during);
        Assert.Equal(archived, File.GetUnixFileMode(temp.Resolve("restored/source/large.bin")));
    }

    /// <remarks>
    /// A zip carries no modes, so nothing would widen a file that was made private: it would stay so.
    /// </remarks>
    [Fact]
    public async Task RestoreAsync_OfAZip_GivesAFileTheModeOfAnyNewFile()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no such modes.");

            return;
        }

        using TempDirectory temp = new();
        File.SetUnixFileMode(temp.WriteFile("source/a.txt", "hello"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string archive = await BackupAsync(temp, CompressionAlgorithm.Zip);

        await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(
            File.GetUnixFileMode(temp.WriteFile("new.txt", "new")),
            File.GetUnixFileMode(temp.Resolve("restored/source/a.txt")));
    }

    [Fact]
    public async Task RestoreAsync_WhenTheDestinationRefusesAMode_WarnsOnceAndRestoresEverything()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("No mode is refused to this user here.");
        }

        using TempDirectory temp = new();
        temp.CreateDirectory("source/a");
        temp.CreateDirectory("source/b");
        temp.WriteFile("source/c/last.txt", "hello");
        string archive = await BackupAsync(temp);
        string[] foreign = [temp.Resolve("restored/source/a"), temp.Resolve("restored/source/b")];

        // A folder's mode goes on at the very end. By then these two lead to one that belongs to the system,
        // which refuses the mode as a drive that cannot store it would.
        SynchronousProgress<RestoreProgress> progress = new(report =>
        {
            if (report.CurrentPath?.EndsWith("last.txt", StringComparison.Ordinal) == true && report.FilesRestored == 0)
            {
                foreach (string folder in foreign)
                {
                    Directory.Delete(folder);
                    Directory.CreateSymbolicLink(folder, "/proc");
                }
            }
        });

        RestoreResult result = await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            password: null,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress,
            Token);

        RestoreWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(RestoreWarningKind.ModeNotApplied, warning.Kind);
        Assert.Equal(2, warning.Count);
        Assert.Contains(warning.Path, foreign);
        Assert.StartsWith($"The permissions of 2 files and folders, starting with '{warning.Path}',", warning.Message, StringComparison.Ordinal);
        Assert.Equal(1, result.FileCount);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public async Task RestoreAsync_WithNothingRefused_HasNoWarnings()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        RestoreResult result = await RestoreAsync(await BackupAsync(temp), temp.Resolve("restored"));

        Assert.Empty(result.Warnings);
    }
}
