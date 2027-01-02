using System.Collections.Generic;
using System.Linq;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>One entry of the drop-down for the navigation bar's side.</summary>
/// <param name="Value">The side this entry selects.</param>
/// <param name="Label">Its name, as the drop-down shows it.</param>
public sealed record NavigationBarSideOption(NavigationBarSide Value, string Label)
{
    /// <summary>Every side, in the order they are shown.</summary>
    public static IReadOnlyList<NavigationBarSideOption> All { get; } =
    [
        new(NavigationBarSide.Left, "Left"),
        new(NavigationBarSide.Right, "Right"),
        new(NavigationBarSide.Top, "Top"),
        new(NavigationBarSide.Bottom, "Bottom"),
    ];

    /// <summary>Finds the entry for a side.</summary>
    /// <param name="value">The side to look up.</param>
    public static NavigationBarSideOption For(NavigationBarSide value) => All.First(option => option.Value == value);
}
