using System.Linq;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The searchable list of profiles: what a search leaves, and which profile stays selected.</summary>
public sealed class ProfileListViewModelTests
{
    [Fact]
    public async Task ItOpensOnEveryProfile_WithTheFirstSelected()
    {
        ProfileListViewModel list = await ListAsync("Photos", "Documents", "Music");

        Assert.Equal(["Documents", "Music", "Photos"], Names(list));
        Assert.Equal("Documents", list.Selected?.Name);
        Assert.Equal("3 profiles", list.CountText);
        Assert.Null(list.EmptyMessage);
    }

    [Fact]
    public async Task AnEmptyStore_SaysSo()
    {
        ProfileListViewModel list = await ListAsync();

        Assert.Empty(list.Items);
        Assert.Null(list.Selected);
        Assert.Equal("There is no profile yet.", list.EmptyMessage);
        Assert.Equal("0 profiles", list.CountText);

        list.MoveSelection(1);
        Assert.Null(list.Selected);
    }

    [Fact]
    public async Task ASearch_LeavesWhatMatches_AndSelectsTheFirstOfThem()
    {
        ProfileListViewModel list = await ListAsync("Photos 2025", "Photos 2026", "Documents");

        list.SearchText = "  photos ";

        Assert.Equal(["Photos 2025", "Photos 2026"], Names(list));
        Assert.Equal("Photos 2025", list.Selected?.Name);
        Assert.Equal("2 of 3 profiles", list.CountText);

        list.SearchText = "26 photos";

        Assert.Equal("Photos 2026", Assert.Single(list.Items).Name);
    }

    [Fact]
    public async Task ASearch_KeepsTheSelectedProfile_WhenItStillMatches()
    {
        ProfileListViewModel list = await ListAsync("Photos 2025", "Photos 2026", "Documents");
        list.Show("Photos 2026");

        list.SearchText = "photos";
        Assert.Equal("Photos 2026", list.Selected?.Name);

        list.SearchText = string.Empty;
        Assert.Equal("Photos 2026", list.Selected?.Name);
    }

    [Fact]
    public async Task ASearchWithoutAMatch_SaysSo_AndSelectsNothing()
    {
        ProfileListViewModel list = await ListAsync("Documents");

        list.SearchText = "xyz";

        Assert.Empty(list.Items);
        Assert.Null(list.Selected);
        Assert.Equal("No profile matches “xyz”.", list.EmptyMessage);
        Assert.Equal("0 of 1 profile", list.CountText);

        list.SearchText = string.Empty;
        Assert.Equal("Documents", list.Selected?.Name);
        Assert.Null(list.EmptyMessage);
    }

    /// <remarks>
    /// What a list view does: when the row it has selected goes away, it selects nothing and writes that
    /// back. The list must come out of the change with a profile selected all the same.
    /// </remarks>
    [Fact]
    public async Task AViewThatLetsGoOfItsRow_DoesNotCostTheSelection()
    {
        ProfileListViewModel list = await ListAsync("Documents", "Photos");
        list.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ProfileListViewModel.Items))
            {
                list.Selected = null;
            }
        };

        list.SearchText = "photos";

        Assert.Equal("Photos", list.Selected?.Name);
    }

    [Fact]
    public async Task Show_SelectsTheProfileWhateverTheCase_AndDropsASearchThatHidesIt()
    {
        ProfileListViewModel list = await ListAsync("Downloads", "Photos", "Uploads");
        list.SearchText = "loads";

        list.Show("UPLOADS");

        Assert.Equal("loads", list.SearchText);
        Assert.Equal("Uploads", list.Selected?.Name);

        list.Show("PHOTOS");

        Assert.Equal(string.Empty, list.SearchText);
        Assert.Equal("Photos", list.Selected?.Name);

        list.Show("Missing");
        Assert.Equal("Photos", list.Selected?.Name);
    }

    [Fact]
    public async Task MovingTheSelection_StopsAtBothEnds()
    {
        ProfileListViewModel list = await ListAsync("A", "B", "C");

        list.MoveSelection(-1);
        Assert.Equal("A", list.Selected?.Name);

        list.MoveSelection(1);
        Assert.Equal("B", list.Selected?.Name);

        list.MoveSelection(5);
        Assert.Equal("C", list.Selected?.Name);

        list.Selected = null;
        list.MoveSelection(1);
        Assert.Equal("A", list.Selected?.Name);
    }

    [Fact]
    public async Task AReload_ShowsTheProfileAsJustSaved_AndKeepsItSelected()
    {
        Harness harness = await HarnessAsync("A", "B", "C");
        ProfileListViewModel list = new(harness.Catalog);
        list.Show("B");

        harness.Profiles.Seed(Harness.Profile("B", inputs: ["/changed"]));
        await harness.Catalog.ReloadAsync(TestContext.Current.CancellationToken);
        list.Reload();

        Assert.Equal("B", list.Selected?.Name);
        Assert.Equal("/changed", list.Selected?.Row);
    }

    [Theory]
    [InlineData("B", "C")]
    [InlineData("C", "B")]
    public async Task AReload_SelectsTheNeighbour_OfAProfileThatIsGone(string deleted, string expected)
    {
        Harness harness = await HarnessAsync("A", "B", "C");
        ProfileListViewModel list = new(harness.Catalog);
        list.Show(deleted);

        await harness.Catalog.DeleteAsync(deleted, TestContext.Current.CancellationToken);
        list.Reload();

        Assert.Equal(expected, list.Selected?.Name);
    }

    private static string[] Names(ProfileListViewModel list) => [.. list.Items.Select(static item => item.Name)];

    private static async Task<ProfileListViewModel> ListAsync(params string[] names) => new((await HarnessAsync(names)).Catalog);

    private static async Task<Harness> HarnessAsync(params string[] names)
    {
        Harness harness = new();
        foreach (string name in names)
        {
            harness.Profiles.Seed(Harness.Profile(name));
        }

        await harness.Catalog.ReloadAsync(TestContext.Current.CancellationToken);

        return harness;
    }
}
