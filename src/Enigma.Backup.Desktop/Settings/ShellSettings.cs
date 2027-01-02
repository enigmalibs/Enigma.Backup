using System;

namespace Enigma.Backup.Desktop.Settings;

/// <summary>How the window around the pages looks: its title bar, its navigation bar and its corners.</summary>
public sealed class ShellSettings
{
    /// <summary>The largest corner radius: a larger one would cut into the title bar's icon.</summary>
    public const int MaximumCornerRadius = 16;

    /// <summary>The side the navigation bar is on.</summary>
    public NavigationBarSide NavigationBarSide { get; set; }

    /// <summary>How the navigation bar draws its entries.</summary>
    public NavigationBarDisplay NavigationBarDisplay { get; set; }

    /// <summary>Whether the title bar shows the app's icon.</summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>Whether the title bar shows the title.</summary>
    public bool ShowTitle { get; set; } = true;

    /// <summary>Whether the title bar has the button that switches the theme.</summary>
    public bool ShowThemeButton { get; set; } = true;

    /// <summary>Whether the title bar has the button that opens About.</summary>
    public bool ShowAboutButton { get; set; } = true;

    /// <summary>Whether the title bar has the button that shows the Settings page.</summary>
    public bool ShowSettingsButton { get; set; } = true;

    /// <summary>
    /// The radius of the window's corners, where the app draws them: on Linux. Windows and macOS draw their own.
    /// </summary>
    public int CornerRadius { get; set; } = 8;

    /// <summary>Replaces what a hand-edited file can hold and no window can show.</summary>
    /// <remarks>A name that is no member never gets here: the file is not read at all, as with the theme.</remarks>
    public void Repair()
    {
        if (!Enum.IsDefined(NavigationBarSide))
        {
            NavigationBarSide = default;
        }

        if (!Enum.IsDefined(NavigationBarDisplay))
        {
            NavigationBarDisplay = default;
        }

        CornerRadius = Math.Clamp(CornerRadius, 0, MaximumCornerRadius);
    }
}
