using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Tests.TestSupport;
using Xunit;
using static Enigma.Backup.Core.Tests.TestSupport.BackupRun;

namespace Enigma.Backup.Core.Tests.Backups;

/// <summary>
/// The name an archive gets, and when it gets it.
/// </summary>
public sealed class ArchiveNameTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RunAsync_NamesTheArchiveAfterTheProfileAndTheRunTime()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst"), result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task RunAsync_SanitizesAProfileNameThatIsNoUseAsAFileName()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult result = await RunAsync(temp, profileName: "Home: photos/2026");

        Assert.Equal(temp.Resolve("out/Home_ photos_2026_2026-07-31_234506.tar.zst"), result.OutputPath);
    }

    [Fact]
    public async Task RunAsync_TwiceWithinTheSameSecond_DoesNotOverwriteTheFirstArchive()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");

        BackupResult first = await RunAsync(temp);
        BackupResult second = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506.tar.zst"), first.OutputPath);
        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506_2.tar.zst"), second.OutputPath);
        Assert.True(File.Exists(first.OutputPath));
    }

    [Fact]
    public async Task RunAsync_SeveralAtOnceUnderOneName_LeavesEveryoneTheirOwnArchive()
    {
        const int Runs = 4;

        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        using MeetingClock clock = new(RunTime, Runs);

        BackupResult[] results = await Task.WhenAll(Enumerable.Range(0, Runs).Select(_ => Task.Run(
            () => Pipeline.Backup(clock).RunAsync(Profile(temp), password: null, Strict(), progress: null, Token),
            Token)));

        Assert.Equal(Runs, results.Select(static result => result.OutputPath).Distinct().Count());
        Assert.Equal(Runs * 2, Directory.GetFiles(temp.Resolve("out")).Length);

        foreach (BackupResult result in results)
        {
            Assert.Equal(result.Sha256, Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(result.OutputPath, Token))));
        }
    }

    [Fact]
    public async Task RunAsync_GivesTheArchiveItsNameOnlyWhenItIsFinished()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string archive = temp.Resolve("out/Documents_2026-07-31_234506.tar.zst");
        List<(BackupPhase Phase, string Files)> seen = [];
        SynchronousProgress<BackupProgress> progress = new(report =>
        {
            if (report.Phase != BackupPhase.Scanning)
            {
                seen.Add((report.Phase, string.Join(' ', Directory.GetFiles(temp.Resolve("out")).Order(StringComparer.Ordinal))));
            }
        });

        await RunAsync(temp, progress: progress);

        Assert.Equal(
            [
                (BackupPhase.Archiving, archive + ".partial"),
                (BackupPhase.Finishing, archive + ".partial"),
                (BackupPhase.Completed, $"{archive} {archive}.sha256"),
            ],
            seen.Distinct());
    }

    [Fact]
    public async Task RunAsync_LeavesAnotherRunsUnfinishedArchiveAlone()
    {
        using TempDirectory temp = new();
        temp.WriteFile("source/a.txt", "hello");
        string unfinished = temp.WriteFile("out/Documents_2026-07-31_234506.tar.zst.partial", "of a run that is not done, or never will be");

        BackupResult result = await RunAsync(temp);

        Assert.Equal(temp.Resolve("out/Documents_2026-07-31_234506_2.tar.zst"), result.OutputPath);
        Assert.Equal("of a run that is not done, or never will be", await File.ReadAllTextAsync(unfinished, Token));
    }

    /// <summary>
    /// A clock that holds everyone who asks for the time until all are asking — which a run does in the
    /// moment before it looks for a free name, so all of them look at once.
    /// </summary>
    private sealed class MeetingClock(DateTimeOffset now, int participants) : TimeProvider, IDisposable
    {
        private readonly Barrier _meeting = new(participants);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            _meeting.SignalAndWait(TimeSpan.FromSeconds(10));

            return now;
        }

        public void Dispose() => _meeting.Dispose();
    }
}
