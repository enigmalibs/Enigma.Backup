using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The app's own names for how the window looks, in the shell's terms.</summary>
public static class ShellLook
{
    /// <summary>Where the shell puts the navigation bar.</summary>
    /// <param name="side">The side that was chosen.</param>
    public static Dock PlacementFor(NavigationBarSide side) => side switch
    {
        NavigationBarSide.Right => Dock.Right,
        NavigationBarSide.Top => Dock.Top,
        NavigationBarSide.Bottom => Dock.Bottom,
        _ => Dock.Left,
    };

    /// <summary>How the navigation bar draws its entries.</summary>
    /// <param name="display">The display that was chosen.</param>
    public static NavigationDisplayMode DisplayModeFor(NavigationBarDisplay display) => display switch
    {
        NavigationBarDisplay.SmallIconWithTitleBeside => NavigationDisplayMode.SmallIconWithTitleBeside,
        NavigationBarDisplay.LargeIconWithTooltip => NavigationDisplayMode.LargeIconWithTooltip,
        NavigationBarDisplay.LargeIconWithTitleBelow => NavigationDisplayMode.LargeIconWithTitleBelow,
        _ => NavigationDisplayMode.SmallIconWithTooltip,
    };
}
