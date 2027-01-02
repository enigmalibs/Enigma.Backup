using System.Collections.Generic;
using System.Linq;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>One entry of the drop-down for how the navigation bar draws its entries.</summary>
/// <param name="Value">The display this entry selects.</param>
/// <param name="Label">Its name, as the drop-down shows it.</param>
public sealed record NavigationBarDisplayOption(NavigationBarDisplay Value, string Label)
{
    /// <summary>Every display, in the order they are shown.</summary>
    public static IReadOnlyList<NavigationBarDisplayOption> All { get; } =
    [
        new(NavigationBarDisplay.SmallIconWithTooltip, "Small icons"),
        new(NavigationBarDisplay.SmallIconWithTitleBeside, "Small icons and titles"),
        new(NavigationBarDisplay.LargeIconWithTooltip, "Large icons"),
        new(NavigationBarDisplay.LargeIconWithTitleBelow, "Large icons and titles"),
    ];

    /// <summary>Finds the entry for a display.</summary>
    /// <param name="value">The display to look up.</param>
    public static NavigationBarDisplayOption For(NavigationBarDisplay value) => All.First(option => option.Value == value);
}
