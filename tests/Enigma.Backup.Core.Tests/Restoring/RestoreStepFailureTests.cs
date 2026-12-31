using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Core.Tests.Restoring;

/// <summary>
/// Each step of writing a restored file, failing on its own and on every system. <see cref="RestoreErrorTests"/>
/// has what can be arranged with a real disk.
/// </summary>
public sealed class RestoreStepFailureTests
{
    private const string Old = "the file that was there";

    public static TheoryData<RestoreStep> StepsThatAreAskedAbout =>
        [RestoreStep.CreateFile, RestoreStep.Write, RestoreStep.Move];

    [Theory]
    [MemberData(nameof(StepsThatAreAskedAbout))]
    public async Task AStepThatIsSkipped_LeavesTheFileThatWasThere(RestoreStep step)
    {
        using TempDirectory temp = new();
        (string archive, string existing) = await ArrangeAsync(temp);
        bool failed = false;
        FailingRestoreFileSystem files = new((taken, _) => taken == step && !failed && (failed = true));
        ScriptedErrorHandler errors = new(BackupErrorDecision.Skip());

        RestoreResult result = await RestoreAsync(temp, archive, files, errors);

        Assert.Equal([step], files.Failures);
        BackupError error = Assert.Single(errors.Errors);
        Assert.Equal(existing, error.Path);
        Assert.Contains(FailingRestoreFileSystem.Message, error.Message, StringComparison.Ordinal);
        Assert.Equal(existing, Assert.Single(result.Skipped).Path);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(Old, File.ReadAllText(existing));
        Assert.Equal(["a.txt", "b.txt"], Directory.GetFiles(temp.Resolve("restored/source")).Select(Path.GetFileName).Order());
    }

    [Theory]
    [MemberData(nameof(StepsThatAreAskedAbout))]
    public async Task AStepThatIsRetried_CostsNothing(RestoreStep step)
    {
        using TempDirectory temp = new();
        (string archive, string _) = await ArrangeAsync(temp);
        int failures = 0;
        FailingRestoreFileSystem files = new((taken, _) => taken == step && failures++ < 2);

        RestoreResult result = await RestoreAsync(temp, archive, files, new ScriptedErrorHandler(BackupErrorDecision.Retry()));

        Assert.Equal([step, step], files.Failures);
        Assert.Empty(result.Skipped);
        Assert.Equal(2, result.FileCount);
        Assert.Equal(FileTree.Snapshot(temp.Resolve("source")), FileTree.Snapshot(temp.Resolve("restored/source")));
    }

    [Fact]
    public async Task ALeftoverOfASkippedFile_IsListed()
    {
        using TempDirectory temp = new();
        (string archive, string existing) = await ArrangeAsync(temp);
        FailingRestoreFileSystem files = new((step, path) => step == RestoreStep.Delete || (step == RestoreStep.Move && path == existing));

        RestoreResult result = await RestoreAsync(temp, archive, files, new ScriptedErrorHandler(BackupErrorDecision.Skip()));

        string leftover = Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"), "*.restoring"));
        Assert.Equal([existing, leftover], result.Skipped.Select(static entry => entry.Path));
        Assert.Equal(Old, File.ReadAllText(existing));
    }

    [Fact]
    public async Task ALeftoverOfAnAbortedRestore_IsListedToo()
    {
        using TempDirectory temp = new();
        (string archive, string _) = await ArrangeAsync(temp);
        FailingRestoreFileSystem files = new((step, _) => step is RestoreStep.Delete or RestoreStep.Move);

        RestoreResult result = await RestoreAsync(temp, archive, files, new ScriptedErrorHandler(BackupErrorDecision.Abort()));

        string leftover = Assert.Single(Directory.GetFiles(temp.Resolve("restored/source"), "*.restoring"));
        Assert.Equal(RestoreOutcome.Aborted, result.Outcome);
        Assert.Contains(result.Skipped, entry => entry.Path == leftover);
    }

    [Theory]
    [InlineData(RestoreStep.SetModificationTime, RestoreWarningKind.TimestampNotApplied)]
    [InlineData(RestoreStep.SetMode, RestoreWarningKind.ModeNotApplied)]
    public async Task ADateOrModeThatIsRefused_IsAWarningAndNoQuestion(RestoreStep step, RestoreWarningKind expected)
    {
        using TempDirectory temp = new();
        (string archive, string existing) = await ArrangeAsync(temp);
        FailingRestoreFileSystem files = new((taken, _) => taken == step);
        ScriptedErrorHandler errors = new(BackupErrorDecision.Abort());

        RestoreResult result = await RestoreAsync(temp, archive, files, errors);

        // One warning for the two files and their folder, which names the first by its real name.
        RestoreWarning warning = Assert.Single(result.Warnings);
        Assert.Equal((expected, existing, 3), (warning.Kind, warning.Path, warning.Count));
        Assert.Empty(errors.Errors);
        Assert.Empty(result.Skipped);
        Assert.Equal(2, result.FileCount);
        Assert.Equal("first", File.ReadAllText(existing));
    }

    /// <summary>Backs up two files, and puts one where the first of them will be restored.</summary>
    private static async Task<(string Archive, string Existing)> ArrangeAsync(TempDirectory temp)
    {
        temp.WriteFile("source/a.txt", "first");
        temp.WriteFile("source/b.txt", "second");

        return (await Archives.BackupAsync(temp), temp.WriteFile("restored/source/a.txt", Old));
    }

    private static Task<RestoreResult> RestoreAsync(TempDirectory temp, string archive, FailingRestoreFileSystem files, ScriptedErrorHandler errors) =>
        Archives.RestoreAsync(
            archive,
            temp.Resolve("restored"),
            new ScriptedConflictHandler(RestoreConflictDecision.Overwrite()),
            errors,
            files: files);
}
