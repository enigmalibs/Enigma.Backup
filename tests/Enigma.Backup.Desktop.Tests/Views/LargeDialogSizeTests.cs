using Avalonia;
using Enigma.Backup.Desktop.Views;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Views;

/// <summary>How much of the window the dialogs that show profiles take.</summary>
public sealed class LargeDialogSizeTests
{
    [Theory]
    [InlineData(1000, 800, 800, 640)]
    [InlineData(2000, 1200, 1600, 960)]
    // 80 % of the window's smallest size is too low for the profile form.
    [InlineData(820, 600, 656, 520)]
    // Smaller than the dialog needs: it stays inside the window, with an edge of it left around.
    [InlineData(600, 400, 568, 368)]
    [InlineData(20, 20, 0, 0)]
    public void ItIsMostOfTheWindow_AndNeverMoreThanTheWindow(double width, double height, double expectedWidth, double expectedHeight)
    {
        Size size = LargeDialogSize.For(new Size(width, height));

        Assert.Equal(expectedWidth, size.Width, tolerance: 0.01);
        Assert.Equal(expectedHeight, size.Height, tolerance: 0.01);
    }
}
