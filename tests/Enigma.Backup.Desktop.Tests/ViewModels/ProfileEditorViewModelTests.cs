using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

public sealed class ProfileEditorViewModelTests
{
    [Fact]
    public void CanRun_IsFalse_WhenThereIsNothingToBackUp()
    {
        ProfileEditorViewModel editor = Editor();
        editor.OutputDirectory = "/backups";

        Assert.False(editor.CanRun);
    }

    [Fact]
    public void CanRun_IsFalse_WhenThereIsNowhereToPutIt()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/home/jo/Documents"]);

        Assert.False(editor.CanRun);
    }

    [Fact]
    public void CanRun_IsFalse_WhenTheOutputDirectoryIsOnlySpaces()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/home/jo/Documents"]);
        editor.OutputDirectory = "   ";

        Assert.False(editor.CanRun);
    }

    [Fact]
    public void CanRun_IsTrue_WithSomethingToBackUpAndSomewhereToPutIt()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/home/jo/Documents"]);
        editor.OutputDirectory = "/backups";

        Assert.True(editor.CanRun);
    }

    [Fact]
    public void LoadFrom_ShowsTheProfileAndLeavesItClean()
    {
        ProfileEditorViewModel editor = Editor();

        editor.LoadFrom(Harness.Profile(
            inputs: ["/a", "/b"],
            outputDirectory: "/backups",
            compression: CompressionAlgorithm.Gzip,
            encrypt: true,
            excludeGlobs: ["*.log"]));

        string[] expectedInputs = ["/a", "/b"];
        string[] expectedGlobs = ["*.log"];

        Assert.Equal(expectedInputs, editor.Inputs.Items.Select(static input => input.Path));
        Assert.Equal(expectedGlobs, editor.Excludes.Globs);
        Assert.Equal("/backups", editor.OutputDirectory);
        Assert.Equal(CompressionAlgorithm.Gzip, editor.SelectedCompression.Value);
        Assert.True(editor.Encrypt);
        Assert.False(editor.IsDirty);
    }

    public static TheoryData<string, Action<ProfileEditorViewModel>> Edits => new()
    {
        { "an input", static editor => editor.Inputs.AddPaths(["/a"]) },
        { "an exclude pattern", static editor => AddExclude(editor, "*.log") },
        { "the output folder", static editor => editor.OutputDirectory = "/elsewhere" },
        { "the compression", static editor => editor.SelectedCompression = CompressionOption.For(CompressionAlgorithm.Gzip) },
        { "the encryption", static editor => editor.Encrypt = true },
    };

    [Theory]
    [MemberData(nameof(Edits), DisableDiscoveryEnumeration = true)]
    public void EditingAnything_MarksTheProfileDirtyAndAnnouncesIt(string what, Action<ProfileEditorViewModel> edit)
    {
        ProfileEditorViewModel editor = Editor();
        editor.LoadFrom(Harness.Profile());

        int announcements = 0;
        editor.Changed += (_, _) => announcements++;

        edit(editor);

        Assert.True(editor.IsDirty, what);
        Assert.Equal(1, announcements);
    }

    [Fact]
    public void MarkClean_ForgetsTheEdits()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Encrypt = true;

        editor.MarkClean();

        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void ToProfile_ReadsBackWhatTheEditorShows()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/a", "/b"]);
        editor.OutputDirectory = "  /backups  ";
        editor.SelectedCompression = CompressionOption.For(CompressionAlgorithm.Gzip);
        editor.Encrypt = true;
        editor.Excludes.NewGlob = "**/bin/**";
        editor.Excludes.AddCommand.Execute(null);

        BackupProfile profile = editor.ToProfile("Documents");

        string[] expectedInputs = ["/a", "/b"];
        string[] expectedGlobs = ["**/bin/**"];

        Assert.Equal("Documents", profile.Name);
        Assert.Equal(expectedInputs, profile.Inputs);
        Assert.Equal("/backups", profile.OutputDirectory);
        Assert.Equal(CompressionAlgorithm.Gzip, profile.Compression);
        Assert.True(profile.Encrypt);
        Assert.Equal(expectedGlobs, profile.ExcludeGlobs);
    }

    [Fact]
    public void ToProfile_TakesACopy_SoLaterEditsDoNotReachTheProfile()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/a"]);

        BackupProfile profile = editor.ToProfile("Documents");
        editor.Inputs.AddPaths(["/b"]);

        Assert.Single(profile.Inputs);
    }

    [Fact]
    public void Reset_EmptiesEverything()
    {
        ProfileEditorViewModel editor = Editor();
        editor.LoadFrom(Harness.Profile(inputs: ["/a"], excludeGlobs: ["*.log"]));

        editor.Reset();

        Assert.Empty(editor.Inputs.Items);
        Assert.Empty(editor.Excludes.Globs);
        Assert.Equal(string.Empty, editor.OutputDirectory);
        Assert.False(editor.Encrypt);
        Assert.Equal(CompressionAlgorithm.Zstd, editor.SelectedCompression.Value);
        Assert.False(editor.IsDirty);
    }

    /// <remarks>
    /// The switch hides a list, not a rule: a pattern that went away with it, or a profile that asked to be
    /// saved because somebody looked at it, would both be wrong.
    /// </remarks>
    [Fact]
    public void HidingTheExcludePatterns_KeepsThem_AndIsNotAnEdit()
    {
        ProfileEditorViewModel editor = Editor();
        editor.LoadFrom(Harness.Profile(excludeGlobs: ["*.tmp", "**/obj/**"]));
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        editor.Excludes.IsShown = false;

        Assert.False(editor.IsDirty);
        Assert.Equal(0, changes);
        Assert.Equal(["*.tmp", "**/obj/**"], editor.ToProfile("Documents").ExcludeGlobs);
        Assert.StartsWith("2 patterns leave ", editor.Excludes.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BrowseOutput_OffersTheCurrentFolderAsAStartingPoint()
    {
        FakeFilePicker picker = new();
        picker.Folders.Enqueue("/backups/new");
        ProfileEditorViewModel editor = new(picker, new FakeDialogService());
        editor.OutputDirectory = "/backups";

        await editor.BrowseOutputCommand.ExecuteAsync(null);

        Assert.Equal("/backups", Assert.Single(picker.FolderStarts));
        Assert.Equal("/backups/new", editor.OutputDirectory);
    }

    [Fact]
    public async Task BrowseOutput_LeavesTheFolderAloneWhenThePickerIsDismissed()
    {
        FakeFilePicker picker = new();
        ProfileEditorViewModel editor = new(picker, new FakeDialogService());
        editor.OutputDirectory = "/backups";

        await editor.BrowseOutputCommand.ExecuteAsync(null);

        Assert.Equal("/backups", editor.OutputDirectory);
    }

    [Fact]
    public void SelectingZip_TurnsEncryptionOffAndKeepsItOut()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Encrypt = true;

        editor.SelectedCompression = CompressionOption.For(CompressionAlgorithm.Zip);

        Assert.False(editor.CanEncrypt);
        Assert.False(editor.Encrypt);
        Assert.Contains("cannot be encrypted", editor.EncryptDescription, StringComparison.Ordinal);
        Assert.False(editor.ToProfile("Shared").Encrypt);
    }

    /// <remarks>
    /// Off, not "whatever it was": a format that forbade encryption is a poor reason to switch it back
    /// on behind the user, and an archive quietly encrypted with a password nobody expected to be asked
    /// for is worse than one they have to tick again.
    /// </remarks>
    [Fact]
    public void SwitchingAwayFromZip_AllowsEncryptionAgainWithoutTurningItBackOn()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Encrypt = true;
        editor.SelectedCompression = CompressionOption.For(CompressionAlgorithm.Zip);

        editor.SelectedCompression = CompressionOption.For(CompressionAlgorithm.Zstd);

        Assert.True(editor.CanEncrypt);
        Assert.False(editor.Encrypt);
        Assert.Contains("never stored", editor.EncryptDescription, StringComparison.Ordinal);
    }

    [Fact]
    public void ZipRoundTripsThroughTheProfile()
    {
        ProfileEditorViewModel editor = Editor();

        editor.LoadFrom(Harness.Profile(inputs: ["/a"], compression: CompressionAlgorithm.Zip));

        Assert.Equal(CompressionAlgorithm.Zip, editor.SelectedCompression.Value);
        Assert.False(editor.CanEncrypt);
        Assert.Equal(CompressionAlgorithm.Zip, editor.ToProfile("Shared").Compression);
        Assert.False(editor.IsDirty);
    }

    /// <remarks>
    /// A profile only a hand edit can produce. It is shown as it is rather than quietly repaired —
    /// silently dropping "encrypt this" is not a decision a backup tool gets to make on its own — and
    /// the run refuses it with an error that says why.
    /// </remarks>
    [Fact]
    public void LoadFrom_AProfileAskingForAnEncryptedZip_ShowsBothAsTheyAre()
    {
        ProfileEditorViewModel editor = Editor();

        editor.LoadFrom(Harness.Profile(compression: CompressionAlgorithm.Zip, encrypt: true));

        Assert.True(editor.Encrypt);
        Assert.False(editor.CanEncrypt);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void CanRun_IsTrue_WithNothingButAPattern()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPattern("/var/log", "*.log");
        editor.OutputDirectory = "/backups";

        Assert.True(editor.CanRun);
    }

    [Fact]
    public void ToProfile_SplitsThePathsFromThePatterns()
    {
        ProfileEditorViewModel editor = Editor();
        editor.Inputs.AddPaths(["/a", "/b"]);
        editor.Inputs.AddPattern("/var/log", "*.log");
        editor.OutputDirectory = "/backups";

        BackupProfile profile = editor.ToProfile("Mixed");

        string[] expectedInputs = ["/a", "/b"];
        Assert.Equal(expectedInputs, profile.Inputs);

        PatternInput patternInput = Assert.Single(profile.PatternInputs);
        Assert.Equal("/var/log", patternInput.BaseDirectory);
        Assert.Equal("*.log", patternInput.Pattern);
    }

    [Fact]
    public void LoadFrom_ShowsThePathsThenThePatterns_AndAMixedProfileRoundTrips()
    {
        ProfileEditorViewModel editor = Editor();
        BackupProfile profile = Harness.Profile(inputs: ["/a", "/b"]);
        profile.PatternInputs = [new PatternInput("/var/log", "*.log")];

        editor.LoadFrom(profile);

        string[] expectedRows = ["/a", "/b", "/var/log ▸ *.log"];
        Assert.Equal(expectedRows, editor.Inputs.Items.Select(static input => input.Display));
        Assert.False(editor.IsDirty);

        BackupProfile written = editor.ToProfile(profile.Name);

        Assert.Equal(profile.Inputs, written.Inputs);
        Assert.Equal(profile.PatternInputs, written.PatternInputs);
    }

    private static void AddExclude(ProfileEditorViewModel editor, string glob)
    {
        editor.Excludes.NewGlob = glob;
        editor.Excludes.AddCommand.Execute(null);
    }

    private static ProfileEditorViewModel Editor() => new(new FakeFilePicker(), new FakeDialogService());
}
