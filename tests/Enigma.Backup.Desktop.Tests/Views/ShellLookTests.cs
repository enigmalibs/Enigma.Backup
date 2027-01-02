using System;
using System.Linq;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Views;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Views;

/// <summary>The app's names for how the window looks, in the shell's terms.</summary>
/// <remarks>The names are the library's, so a member that is added and not mapped shows as its default here.</remarks>
public sealed class ShellLookTests
{
    [Fact]
    public void EverySide_IsThePlacementOfTheSameName() =>
        Assert.All(Enum.GetValues<NavigationBarSide>(), static side => Assert.Equal(Enum.Parse<Dock>(side.ToString()), ShellLook.PlacementFor(side)));

    [Fact]
    public void EveryDisplay_IsTheModeOfTheSameName() =>
        Assert.All(Enum.GetValues<NavigationBarDisplay>(), static display => Assert.Equal(Enum.Parse<NavigationDisplayMode>(display.ToString()), ShellLook.DisplayModeFor(display)));

    [Fact]
    public void EveryPlacementAndModeOfTheShell_CanBeChosen()
    {
        Assert.Equal(Enum.GetValues<Dock>().Order(), Enum.GetValues<NavigationBarSide>().Select(ShellLook.PlacementFor).Order());
        Assert.Equal(Enum.GetValues<NavigationDisplayMode>().Order(), Enum.GetValues<NavigationBarDisplay>().Select(ShellLook.DisplayModeFor).Order());
    }
}
