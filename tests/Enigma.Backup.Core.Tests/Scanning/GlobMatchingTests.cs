using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Core.Tests.TestSupport;
using Microsoft.Extensions.FileSystemGlobbing;
using Xunit;

namespace Enigma.Backup.Core.Tests.Scanning;

/// <summary>
/// The scan rules most paths out before it asks <see cref="Matcher"/> about them. That is only ever a
/// shortcut, so what it selects is compared here with what <see cref="Matcher"/> says by itself.
/// </summary>
public sealed class GlobMatchingTests
{
    private static readonly string[] Files =
    [
        "a.tmp",
        "abc.txt",
        "axbyc.txt",
        "noextension",
        ".hidden",
        "bin/x.dll",
        "bin/deep/a.tmp",
        "bin2/z",
        "src/a.tmp",
        "src/a1/abc.txt",
        "src/bin/y.dll",
        "src/combine.txt",
        "src/deep/.hidden",
        "src/deep/noextension",
    ];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Globs with a text that a match has to contain, and those that only look as if they had one.</summary>
    public static TheoryData<string> Globs =>
    [
        "**/*.tmp",
        "**.tmp",
        "*.tmp",
        "bin",
        "bin/",
        "**/bin/**",
        "**\\bin\\**",
        "SRC/**",
        "src/*/a*",
        "a*b*c.txt",
        "**/.*",
        "**/noext*",
        "?",
        "nothing-is-called-this",
        "*",
        "**",
        "**/*",
        "*.*",
        "**.*",
        "src/*.*",
        "./a.tmp",
        "../tree/a.tmp",
    ];

    [Theory]
    [MemberData(nameof(Globs))]
    public async Task APatternInputSelectsWhatTheMatcherSays(string glob)
    {
        using TempDirectory temp = CreateTree();
        BackupProfile profile = Profile(temp);
        profile.PatternInputs = [new PatternInput(temp.Resolve("tree"), glob)];

        Assert.Equal(Files.Where(file => Matches(file, [glob])), await ScanFilesAsync(profile));
    }

    [Theory]
    [MemberData(nameof(Globs))]
    [InlineData("**/*.tmp;**/bin/**")]
    [InlineData("**/*.tmp;*.*")]
    public async Task ExcludesLeaveOutWhatTheMatcherSays(string globs)
    {
        using TempDirectory temp = CreateTree();
        BackupProfile profile = Profile(temp);
        profile.Inputs = [temp.Resolve("tree")];
        profile.ExcludeGlobs = [.. globs.Split(';')];

        // "**/bin/**" leaves out the folder it names as well.
        IEnumerable<string> effective = globs.Split(';')
            .Select(static glob => glob.Replace('\\', '/'))
            .SelectMany(static glob => glob.EndsWith("/**", StringComparison.Ordinal) ? [glob, glob[..^3]] : new[] { glob });

        Assert.Equal(Files.Where(file => !Matches(file, [.. effective])), await ScanFilesAsync(profile));
    }

    /// <summary>Whether the matcher takes a file, or a folder it is in.</summary>
    private static bool Matches(string file, string[] globs)
    {
        Matcher matcher = new(PathUtilities.Comparison);
        matcher.AddIncludePatterns(globs);

        string[] segments = file.Split('/');

        return Enumerable.Range(1, segments.Length).Any(count => matcher.Match(string.Join('/', segments.Take(count))).HasMatches);
    }

    private static TempDirectory CreateTree()
    {
        TempDirectory temp = new();
        foreach (string file in Files)
        {
            temp.WriteFile($"tree/{file}", file);
        }

        return temp;
    }

    private static BackupProfile Profile(TempDirectory temp) => new() { Name = "Documents", OutputDirectory = temp.Resolve("out") };

    /// <summary>Scans a profile, and returns the files it selected in the order of <see cref="Files"/>.</summary>
    private static async Task<IEnumerable<string>> ScanFilesAsync(BackupProfile profile)
    {
        ScanResult result = await new InputScanner().ScanAsync(profile, new ScriptedErrorHandler(BackupErrorDecision.Abort()), Token);
        HashSet<string> selected =
        [
            .. result.Entries
                .Where(static entry => entry.Kind == ScanEntryKind.File)
                .Select(static entry => entry.ArchivePath["tree/".Length..]),
        ];

        return Files.Where(selected.Remove).ToList();
    }
}
