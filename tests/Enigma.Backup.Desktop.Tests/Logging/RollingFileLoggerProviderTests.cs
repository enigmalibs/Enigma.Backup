using System;
using System.IO;
using System.Linq;
using Enigma.Backup.Desktop.Logging;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Logging;

/// <summary>The log file: what is in it, how large it can get, and that it never gets in the way.</summary>
public sealed class RollingFileLoggerProviderTests
{
    [Fact]
    public void AnEntry_IsOnDiskAtOnce_WithItsTimeLevelAndCategory()
    {
        using TempDirectory temp = new();
        using RollingFileLoggerProvider provider = Provider(temp);

        provider.CreateLogger("Runs").LogInformation("The {Operation} finished.", "backup");

        Assert.Equal(
            "2026-12-26 09:30:00.000 +00:00 [info] Runs: The backup finished." + Environment.NewLine,
            File.ReadAllText(provider.CurrentFilePath));
    }

    [Fact]
    public void AnException_IsWrittenInFull_AndOnlyTheEntryStartsAtTheMargin()
    {
        using TempDirectory temp = new();
        using RollingFileLoggerProvider provider = Provider(temp);
        Exception thrown = Assert.Throws<InvalidOperationException>(static void () => throw new InvalidOperationException("The drive\nvanished."));

        provider.CreateLogger("Runs").LogError(thrown, "The backup failed.");

        string[] lines = File.ReadAllLines(provider.CurrentFilePath);
        Assert.Contains("[error] Runs: The backup failed.", lines[0], StringComparison.Ordinal);
        Assert.Contains(lines, static line => line.Contains(nameof(InvalidOperationException), StringComparison.Ordinal));
        Assert.Contains(lines, static line => line.Contains(nameof(AnException_IsWrittenInFull_AndOnlyTheEntryStartsAtTheMargin), StringComparison.Ordinal));
        Assert.All(lines.Skip(1), static line => Assert.StartsWith("    ", line, StringComparison.Ordinal));
    }

    [Fact]
    public void ADebugEntry_IsLeftOut_AndCreatesNothing()
    {
        using TempDirectory temp = new();
        using RollingFileLoggerProvider provider = Provider(temp);
        ILogger logger = provider.CreateLogger("Settings");

        logger.LogDebug("There is no settings file.");

        Assert.False(logger.IsEnabled(LogLevel.Debug));
        Assert.True(logger.IsEnabled(LogLevel.Information));
        Assert.False(logger.IsEnabled(LogLevel.None));
        Assert.False(Directory.Exists(Path.GetDirectoryName(provider.CurrentFilePath)));
    }

    [Fact]
    public void AFullFile_IsPutAside_AndTheOldestIsDeleted()
    {
        using TempDirectory temp = new();
        using RollingFileLoggerProvider provider = Provider(temp, maximumFileSize: 200, maximumFiles: 3);
        ILogger logger = provider.CreateLogger("Runs");

        // Around 70 bytes each, so two to a file.
        for (int run = 1; run <= 9; run++)
        {
            logger.LogInformation("Run number {Run} of the evening.", run);
        }

        string[] files = Directory.GetFiles(Path.GetDirectoryName(provider.CurrentFilePath)!);

        Assert.Equal(
            ["enigma-backup.1.log", "enigma-backup.2.log", "enigma-backup.log"],
            files.Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.All(files, static file => Assert.InRange(new FileInfo(file).Length, 1, 200));
        Assert.Contains("number 9", File.ReadAllText(provider.CurrentFilePath), StringComparison.Ordinal);
        Assert.DoesNotContain(files, static file => File.ReadAllText(file).Contains("number 1 ", StringComparison.Ordinal));
    }

    [Fact]
    public void AnotherCopyOfTheApp_AddsToTheSameFile()
    {
        using TempDirectory temp = new();
        using RollingFileLoggerProvider first = Provider(temp);
        using RollingFileLoggerProvider second = Provider(temp);

        first.CreateLogger("Runs").LogInformation("One.");
        second.CreateLogger("Runs").LogInformation("Two.");
        first.CreateLogger("Runs").LogInformation("Three.");

        Assert.Equal(3, File.ReadAllLines(first.CurrentFilePath).Length);
    }

    [Fact]
    public void AFolderThatCannotBeMade_LosesTheLineAndNothingElse()
    {
        using TempDirectory temp = new();
        string occupied = temp.WriteFile("logs", "a file where the folder should be");
        using RollingFileLoggerProvider provider = new(occupied, new FixedClock());

        provider.CreateLogger("Runs").LogError("The backup failed.");

        Assert.Equal("a file where the folder should be", File.ReadAllText(occupied));
    }

    [Fact]
    public void TheAppsLog_IsBesideItsSettings()
    {
        Assert.Equal(
            Path.Combine(Path.GetDirectoryName(AppSettingsStore.DefaultPath)!, "logs"),
            RollingFileLoggerProvider.DefaultDirectory);
    }

    private static RollingFileLoggerProvider Provider(TempDirectory temp, long maximumFileSize = 1024 * 1024, int maximumFiles = 5) =>
        new(Path.Combine(temp.Path, "logs"), new FixedClock(), maximumFileSize, maximumFiles);

    private sealed class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 26, 9, 30, 0, TimeSpan.Zero);
    }
}
