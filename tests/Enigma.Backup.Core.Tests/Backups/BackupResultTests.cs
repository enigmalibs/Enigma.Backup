using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Scanning;
using Xunit;

namespace Enigma.Backup.Core.Tests.Backups;

/// <summary>When a backup may be called a plain success.</summary>
/// <remarks>Every kind of warning is listed, so that a new one fails here until somebody has decided which it is.</remarks>
public sealed class BackupResultTests
{
    private static readonly Dictionary<ScanWarningKind, bool> ScanKinds = new()
    {
        [ScanWarningKind.DuplicateInput] = false,
        [ScanWarningKind.NestedInputMerged] = false,
        [ScanWarningKind.SymbolicLinkSkipped] = false,
        [ScanWarningKind.SpecialFileSkipped] = true,
        [ScanWarningKind.FileLinkFollowed] = false,
        [ScanWarningKind.OutputDirectoryExcluded] = false,
        [ScanWarningKind.RootNameDisambiguated] = false,
        [ScanWarningKind.RootNameSanitized] = false,
        [ScanWarningKind.PatternMatchedNothing] = true,
        [ScanWarningKind.NameNotPortable] = false,
    };

    private static readonly Dictionary<BackupWarningKind, bool> BackupKinds = new()
    {
        [BackupWarningKind.SourceGrewWhileReading] = true,
        [BackupWarningKind.SourceShrankWhileReading] = true,
        [BackupWarningKind.ModeUnreadable] = false,
    };

    [Fact]
    public void EveryKindOfScanWarning_IsAboutTheContentsOrNot() =>
        Assert.Equal(ScanKinds, Enum.GetValues<ScanWarningKind>().ToDictionary(
            static kind => kind,
            static kind => !Result(scanWarnings: [new ScanWarning(kind, "/a", "message")]).IsComplete));

    [Fact]
    public void EveryKindOfBackupWarning_IsAboutTheContentsOrNot() =>
        Assert.Equal(BackupKinds, Enum.GetValues<BackupWarningKind>().ToDictionary(
            static kind => kind,
            static kind => !Result(warnings: [new BackupWarning(kind, "/a", "message")]).IsComplete));

    [Fact]
    public void WhatWasSkipped_IsMissing()
    {
        Assert.True(Result().IsComplete);
        Assert.False(Result(skipped: [new SkippedEntry("/a", "reason")]).IsComplete);
    }

    private static BackupResult Result(
        IReadOnlyList<SkippedEntry>? skipped = null,
        IReadOnlyList<ScanWarning>? scanWarnings = null,
        IReadOnlyList<BackupWarning>? warnings = null) => new()
        {
            OutputPath = "/out/a.tar.zst",
            SidecarPath = "/out/a.tar.zst.sha256",
            Sha256 = string.Empty,
            FileCount = 1,
            DirectoryCount = 1,
            BytesProcessed = 1,
            ArchiveBytes = 1,
            Duration = TimeSpan.Zero,
            Skipped = skipped ?? [],
            ScanWarnings = scanWarnings ?? [],
            Warnings = warnings ?? [],
        };
}
