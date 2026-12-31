using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.Archives;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// What happens to a file that is already there.
/// </summary>
public sealed class RestoreConflictTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsSkipped_KeepsTheFileOnDiskAndListsIt()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/a.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Skip());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Equal(0, result.FileCount);
        Assert.Equal(existing, Assert.Single(result.Skipped).Path);
        Assert.Equal("mine", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsOverwritten_ReplacesTheFile()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/a.txt", "mine, and much longer than the archived one");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Overwrite());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        RestoreConflict conflict = Assert.Single(handler.Conflicts);
        Assert.Equal("source/a.txt", conflict.ArchivePath);
        Assert.Equal(16, conflict.ArchiveLength);
        Assert.True(conflict.ExistingLength > conflict.ArchiveLength);
        Assert.Equal(1, result.FileCount);
        Assert.Equal("from the archive", await File.ReadAllTextAsync(existing, Token));
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsAborted_StopsAndKeepsWhatItHadAlreadyWritten()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "first");
        temp.WriteFile("source/b.txt", "second");
        temp.WriteFile("source/c.txt", "third");
        string archive = await BackupAsync(temp);
        temp.WriteFile("restored/source/b.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Abort());
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Equal(1, result.FileCount);
        Assert.True(File.Exists(temp.Resolve("restored/source/a.txt")));
        Assert.False(File.Exists(temp.Resolve("restored/source/c.txt")));
        Assert.Equal("mine", await File.ReadAllTextAsync(temp.Resolve("restored/source/b.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_WithApplyToAll_AsksAboutTheFirstConflictOnly()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        temp.WriteFile("source/b.txt", "from the archive");
        string archive = await BackupAsync(temp);
        temp.WriteFile("restored/source/a.txt", "mine");
        temp.WriteFile("restored/source/b.txt", "mine");

        ScriptedConflictHandler handler = new(RestoreConflictDecision.Abort(), RestoreConflictDecision.Overwrite(applyToAll: true));
        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"), handler);

        Assert.Single(handler.Conflicts);
        Assert.Equal(2, result.FileCount);
        Assert.Equal("from the archive", await File.ReadAllTextAsync(temp.Resolve("restored/source/b.txt"), Token));
    }

    [Fact]
    public async Task RestoreAsync_DoesNotWriteAFileOverADirectory()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "from the archive");
        string archive = await BackupAsync(temp);
        temp.CreateDirectory("restored/source/a.txt");

        RestoreResult result = await RestoreAsync(archive, temp.Resolve("restored"));

        Assert.Equal(0, result.FileCount);
        Assert.Contains("is a directory", Assert.Single(result.Skipped).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestoreAsync_WhenAConflictIsOverwritten_StampsTheReplacementAndLeavesNothingBeside()
    {
        using TempDirectory temp = new();
        DateTime modified = new(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        string source = temp.WriteFile("source/run.sh", "from the archive");
        File.SetLastWriteTimeUtc(source, modified);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(source, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        string archive = await BackupAsync(temp);
        string existing = temp.WriteFile("restored/source/run.sh", "mine");

        await RestoreAsync(archive, temp.Resolve("restored"), new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()));

        Assert.Equal(existing, Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"))));
        Assert.Equal(modified, File.GetLastWriteTimeUtc(existing));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(existing));
        }
    }
}
