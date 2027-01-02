namespace Enigma.Backup.Desktop.Settings;

/// <summary>How the navigation bar draws its entries.</summary>
public enum NavigationBarDisplay
{
    /// <summary>A small icon alone; the title is its tooltip. The default.</summary>
    SmallIconWithTooltip,

    /// <summary>A small icon with the title beside it.</summary>
    SmallIconWithTitleBeside,

    /// <summary>A large icon alone; the title is its tooltip.</summary>
    LargeIconWithTooltip,

    /// <summary>A large icon with the title below it.</summary>
    LargeIconWithTitleBelow,
}
