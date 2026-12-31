using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>A profile in words: what its row and its summary say, and which searches find it.</summary>
public sealed class ProfileSummaryTests
{
    [Fact]
    public void ItSaysEverythingTheProfileDoes()
    {
        BackupProfile profile = Harness.Profile(
            "Documents",
            inputs: ["/docs", "/notes"],
            compression: CompressionAlgorithm.Gzip,
            encrypt: true,
            excludeGlobs: ["**/bin/**", "*.tmp"]);
        profile.PatternInputs = [new PatternInput("/var/log", "*.log")];

        ProfileSummary summary = new(profile);

        Assert.Equal("Documents", summary.Name);
        Assert.Equal("Backs up 3 items, as last saved:", summary.Lead);
        Assert.Equal(["/docs", "/notes", "*.log in /var/log"], summary.Items);
        Assert.Equal("/docs, /notes, *.log in /var/log", summary.Row);
        Assert.Equal("Leaves out **/bin/**, *.tmp", summary.Excludes);
        Assert.Equal("/backups", summary.OutputDirectory);
        Assert.Equal("Gzip (.tar.gz)", summary.Compression);
        Assert.Equal("With a password, asked for at every run", summary.Encryption);
    }

    [Fact]
    public void AnUnfinishedProfile_SaysWhatItLacks()
    {
        ProfileSummary summary = new(Harness.Profile("Empty", inputs: [], outputDirectory: " "));

        Assert.Equal("This profile backs up nothing yet.", summary.Lead);
        Assert.Equal("Nothing to back up yet", summary.Row);
        Assert.Empty(summary.Items);
        Assert.Null(summary.Excludes);
        Assert.Equal("No folder chosen yet", summary.OutputDirectory);
        Assert.Equal("None", summary.Encryption);
    }

    [Fact]
    public void ARow_NamesTheFirstItems_AndCountsTheRest()
    {
        ProfileSummary summary = new(Harness.Profile(inputs: ["/a", "/b", "/c", "/d", "/e"]));

        Assert.Equal("/a, /b, /c and 2 more", summary.Row);
        Assert.Equal(5, summary.Items.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(true, "holiday")]
    [InlineData(true, "PICS")]
    [InlineData(true, "*.raw")]
    [InlineData(true, "nas", "2026")]
    [InlineData(false, "nas", "2025")]
    [InlineData(false, "chosen")]
    public void ASearch_LooksAtTheNameTheInputsAndTheOutput_ForEveryWord(bool expected, params string[] words)
    {
        BackupProfile profile = Harness.Profile("Holiday 2026", inputs: ["/home/jo/pics"], outputDirectory: "/mnt/nas");
        profile.PatternInputs = [new PatternInput("/camera", "*.raw")];

        Assert.Equal(expected, new ProfileSummary(profile).Matches(words));
    }

    [Fact]
    public void ASearch_DoesNotFindTheWordsForAMissingFolder()
    {
        Assert.False(new ProfileSummary(Harness.Profile(outputDirectory: string.Empty)).Matches(["chosen"]));
    }
}
