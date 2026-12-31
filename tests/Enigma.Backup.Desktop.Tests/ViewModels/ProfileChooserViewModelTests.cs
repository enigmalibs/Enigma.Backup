using System.Threading.Tasks;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The dialog that asks which profile to back up.</summary>
public sealed class ProfileChooserViewModelTests
{
    [Fact]
    public async Task Choosing_AnswersWithTheSelectedProfile_AndCloses()
    {
        ProfileChooserViewModel chooser = await ChooserAsync("Documents", "Photos");
        int closes = 0;
        chooser.CloseRequested += (_, _) => closes++;

        chooser.Profiles.SearchText = "pho";
        chooser.ChooseCommand.Execute(null);

        Assert.Equal("Photos", chooser.Result);
        Assert.Equal(1, closes);
    }

    [Fact]
    public async Task WithNothingSelected_ThereIsNothingToChoose()
    {
        ProfileChooserViewModel chooser = await ChooserAsync("Documents");
        int closes = 0;
        int changes = 0;
        chooser.CloseRequested += (_, _) => closes++;
        chooser.ChooseCommand.CanExecuteChanged += (_, _) => changes++;
        Assert.True(chooser.ChooseCommand.CanExecute(null));

        chooser.Profiles.SearchText = "xyz";

        Assert.False(chooser.ChooseCommand.CanExecute(null));
        Assert.NotEqual(0, changes);

        // Enter in the search box arrives whatever the button says.
        chooser.ChooseCommand.Execute(null);

        Assert.Null(chooser.Result);
        Assert.Equal(0, closes);
    }

    private static async Task<ProfileChooserViewModel> ChooserAsync(params string[] names)
    {
        Harness harness = new();
        foreach (string name in names)
        {
            harness.Profiles.Seed(Harness.Profile(name));
        }

        await harness.Catalog.ReloadAsync(TestContext.Current.CancellationToken);

        return new ProfileChooserViewModel(new ProfileListViewModel(harness.Catalog));
    }
}
