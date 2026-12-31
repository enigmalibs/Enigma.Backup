using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Scanning;

/// <summary>What only looks like a file is left out, and a link to a file is followed; both are said.</summary>
/// <remarks>Each run has a time limit: what these tests are about does not fail, it waits forever.</remarks>
public sealed class SpecialFileTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CompressionAlgorithm.Zstd)]
    [InlineData(CompressionAlgorithm.Zip)]
    public async Task ABackupOfAFolderHoldingAPipe_ReachesTheEndWithoutIt(CompressionAlgorithm compression)
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "a");
        temp.WriteFile("source/z.txt", "z");
        string pipe = NamedPipe.CreateOrSkip(temp.Resolve("source/pipe"));

        BackupResult result = await BackupAsync(Pipeline.Profile("Documents", temp.Resolve("out"), compression, temp.Resolve("source")));
        await Archives.RestoreAsync(result.OutputPath, temp.Resolve("restored"));

        Assert.Equal(2, result.FileCount);
        Assert.Equal(["a.txt", "z.txt"], FileTree.Snapshot(temp.Resolve("restored/source")).Keys);
        Assert.Equal(pipe, Assert.Single(result.ScanWarnings).Path);
    }

    [Fact]
    public async Task APipeAndASocketInAFolder_AreEachWarnedAbout()
    {
        using TempDirectory temp = new();
        string pipe = NamedPipe.CreateOrSkip(temp.Resolve("pipe"));
        using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        socket.Bind(new UnixDomainSocketEndPoint(temp.Resolve("socket")));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [temp.FullPath] });

        Assert.Equal(0, result.FileCount);
        Assert.Equal(
            [$"'{pipe}' is a named pipe, not a file, and was left out.", $"'{temp.Resolve("socket")}' is a socket, not a file, and was left out."],
            result.Warnings.Where(static warning => warning.Kind == ScanWarningKind.SpecialFileSkipped).Select(static warning => warning.Message));
    }

    [Fact]
    public async Task APipeOrADeviceGivenAsAnInput_IsWarnedAbout()
    {
        using TempDirectory temp = new();
        string pipe = NamedPipe.CreateOrSkip(temp.Resolve("pipe"));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [pipe, "/dev/zero"] });

        Assert.Empty(result.Entries);
        Assert.Equal([pipe, "/dev/zero"], result.Warnings.Select(static warning => warning.Path));
        Assert.All(result.Warnings, static warning => Assert.Equal(ScanWarningKind.SpecialFileSkipped, warning.Kind));
    }

    [Fact]
    public async Task APipeMatchedByAPattern_IsWarnedAboutAndOneThatIsNotMatchedIsNot()
    {
        using TempDirectory temp = new();
        temp.WriteFile("a.log", "a");
        string matched = NamedPipe.CreateOrSkip(temp.Resolve("pipe.log"));
        NamedPipe.CreateOrSkip(temp.Resolve("pipe.other"));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", PatternInputs = [new PatternInput(temp.FullPath, "*.log")] });

        Assert.Equal(1, result.FileCount);
        Assert.Equal(matched, Assert.Single(result.Warnings).Path);
    }

    [Fact]
    public async Task ALinkToAPipe_IsNoFileEither()
    {
        using TempDirectory temp = new();
        string pipe = NamedPipe.CreateOrSkip(temp.Resolve("pipe"));
        temp.CreateDirectory("source");
        File.CreateSymbolicLink(temp.Resolve("source/link"), pipe);

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [temp.Resolve("source")] });

        Assert.Equal(0, result.FileCount);
        Assert.Equal(ScanWarningKind.SpecialFileSkipped, Assert.Single(result.Warnings).Kind);
    }

    [Fact]
    public async Task AnExcludedPipe_IsNotMentioned()
    {
        using TempDirectory temp = new();
        NamedPipe.CreateOrSkip(temp.Resolve("pipe"));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [temp.FullPath], ExcludeGlobs = ["pipe"] });

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public async Task APipePutWhereAFileWasScanned_IsAskedAboutInsteadOfOpened()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "a");
        string replaced = temp.WriteFile("source/b.txt", "b");
        NamedPipe.CreateOrSkip(temp.Resolve("pipe"));
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            // Reported twice for a file; the pipe is only there to be moved the first time.
            if (report.CurrentPath == temp.Resolve("source/a.txt") && File.Exists(temp.Resolve("pipe")))
            {
                File.Move(temp.Resolve("pipe"), replaced, overwrite: true);
            }
        });

        BackupResult result = await BackupAsync(
            Pipeline.Profile("Documents", temp.Resolve("out"), CompressionAlgorithm.Zstd, temp.Resolve("source")),
            errors,
            progress);

        BackupError error = Assert.Single(errors.Errors);
        Assert.Equal(replaced, error.Path);
        Assert.Contains("a named pipe now", error.Message, StringComparison.Ordinal);
        Assert.Equal(1, result.FileCount);
    }

    [Fact]
    public async Task LinksToFiles_AreArchivedAsTheFilesTheyLeadToAndMentionedOnce()
    {
        using TempDirectory temp = new();
        string real = temp.WriteFile("elsewhere/real.txt", "the real contents");
        DateTime date = new(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(real, date);
        temp.CreateDirectory("source");
        CreateFileLinkOrSkip(temp.Resolve("source/1"), real);
        CreateFileLinkOrSkip(temp.Resolve("source/2"), temp.Resolve("source/1"));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [temp.Resolve("source")] });

        Assert.All(
            result.Entries.Where(static entry => entry.Kind == ScanEntryKind.File),
            entry => Assert.Equal((17, date), (entry.Length, entry.LastWriteTime.UtcDateTime)));
        ScanWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(ScanWarningKind.FileLinkFollowed, warning.Kind);
        Assert.Equal(temp.Resolve("source/1"), warning.Path);
        Assert.StartsWith("2 links to files", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ALinkThatLeadsNowhere_IsNotSaidToHaveBeenFollowed()
    {
        using TempDirectory temp = new();
        CreateFileLinkOrSkip(temp.Resolve("dead"), temp.Resolve("nowhere"));
        CreateFileLinkOrSkip(temp.Resolve("round"), temp.Resolve("round"));

        ScanResult result = await ScanAsync(new BackupProfile { Name = "test", Inputs = [temp.FullPath] });

        Assert.Equal(2, result.FileCount);
        Assert.Empty(result.Warnings);
    }

    private static Task<ScanResult> ScanAsync(BackupProfile profile) =>
        Task.Run(() => new InputScanner().ScanAsync(profile, new ScriptedErrorHandler(BackupErrorDecision.Abort()), Token), Token)
            .WaitAsync(Limit, Token);

    private static Task<BackupResult> BackupAsync(
        BackupProfile profile,
        IBackupErrorHandler? errors = null,
        IProgress<BackupProgress>? progress = null) =>
        Task.Run(
            () => Pipeline.Backup().RunAsync(
                profile,
                password: null,
                errors ?? new ScriptedErrorHandler(BackupErrorDecision.Abort()),
                progress,
                Token),
            Token)
            .WaitAsync(Limit, Token);

    private static void CreateFileLinkOrSkip(string linkPath, string targetPath)
    {
        try
        {
            File.CreateSymbolicLink(linkPath, targetPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Skip($"Symbolic links cannot be created here: {exception.Message}");
        }
    }
}
