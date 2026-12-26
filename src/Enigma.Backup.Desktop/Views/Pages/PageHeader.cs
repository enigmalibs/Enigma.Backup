using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Enigma.Backup.Desktop.Views.Pages;

/// <summary>
/// What every page opens with, as Enigma.Launchpad's do: an icon tile, the page's name and one sentence on
/// what it is for.
/// </summary>
/// <remarks>Its look is the control theme in <c>Styles/PageHeader.axaml</c>.</remarks>
public sealed class PageHeader : TemplatedControl
{
    /// <summary>Identifies <see cref="IconData"/>.</summary>
    public static readonly StyledProperty<Geometry?> IconDataProperty =
        AvaloniaProperty.Register<PageHeader, Geometry?>(nameof(IconData));

    /// <summary>Identifies <see cref="Title"/>.</summary>
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PageHeader, string?>(nameof(Title));

    /// <summary>Identifies <see cref="Description"/>.</summary>
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<PageHeader, string?>(nameof(Description));

    /// <summary>The page's icon: the one the rail shows for it.</summary>
    public Geometry? IconData
    {
        get => GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    /// <summary>The page's name.</summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>What the page is for, in one sentence.</summary>
    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
