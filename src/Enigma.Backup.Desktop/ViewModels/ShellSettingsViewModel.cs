using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>How the window around the pages looks, as the Settings page changes it and the window follows it.</summary>
/// <remarks>A change is on screen and on disk at once, as the theme's is.</remarks>
public sealed class ShellSettingsViewModel : ObservableValidator
{
    private const string CornerRadiusMessage = "Type a whole number from 0 to 16.";

    private readonly ShellSettings _stored;
    private readonly Action _save;

    /// <summary>Creates the view model over the stored settings.</summary>
    /// <param name="stored">What is on disk. A change is written to it.</param>
    /// <param name="save">Writes the file, after each change.</param>
    public ShellSettingsViewModel(ShellSettings stored, Action save)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(save);

        _stored = stored;
        _save = save;

        CornerRadius = stored.CornerRadius;
    }

    /// <summary>Every side the navigation bar can be on.</summary>
    public IReadOnlyList<NavigationBarSideOption> SideOptions { get; } = NavigationBarSideOption.All;

    /// <summary>The side the navigation bar is on.</summary>
    public NavigationBarSideOption SelectedSide
    {
        get => NavigationBarSideOption.For(_stored.NavigationBarSide);

        // A drop-down that is being taken down selects nothing, which is not a choice.
        set => Change(_stored.NavigationBarSide, value?.Value ?? _stored.NavigationBarSide, side => _stored.NavigationBarSide = side);
    }

    /// <summary>Every way the navigation bar can draw its entries.</summary>
    public IReadOnlyList<NavigationBarDisplayOption> DisplayOptions { get; } = NavigationBarDisplayOption.All;

    /// <summary>How the navigation bar draws its entries.</summary>
    public NavigationBarDisplayOption SelectedDisplay
    {
        get => NavigationBarDisplayOption.For(_stored.NavigationBarDisplay);
        set => Change(_stored.NavigationBarDisplay, value?.Value ?? _stored.NavigationBarDisplay, display => _stored.NavigationBarDisplay = display);
    }

    /// <summary>Whether the title bar shows the app's icon.</summary>
    public bool ShowIcon
    {
        get => _stored.ShowIcon;
        set => Change(_stored.ShowIcon, value, show => _stored.ShowIcon = show);
    }

    /// <summary>Whether the title bar shows the title.</summary>
    public bool ShowTitle
    {
        get => _stored.ShowTitle;
        set => Change(_stored.ShowTitle, value, show => _stored.ShowTitle = show);
    }

    /// <summary>Whether the title bar has the button that switches the theme.</summary>
    public bool ShowThemeButton
    {
        get => _stored.ShowThemeButton;
        set => Change(_stored.ShowThemeButton, value, show => _stored.ShowThemeButton = show);
    }

    /// <summary>Whether the title bar has the button that opens About.</summary>
    public bool ShowAboutButton
    {
        get => _stored.ShowAboutButton;
        set => Change(_stored.ShowAboutButton, value, show => _stored.ShowAboutButton = show);
    }

    /// <summary>Whether the title bar has the button that shows the Settings page.</summary>
    public bool ShowSettingsButton
    {
        get => _stored.ShowSettingsButton;
        set => Change(_stored.ShowSettingsButton, value, show => _stored.ShowSettingsButton = show);
    }

    /// <summary>Whether the corner radius has an effect: the app draws the window's frame on Linux only.</summary>
    public bool CanRoundCorners { get; } = OperatingSystem.IsLinux();

    /// <summary>
    /// The corner radius as entered, or nothing for an empty field. Only one the window can have is used and
    /// written: <see cref="AppliedCornerRadius"/> keeps the last of those.
    /// </summary>
    [Required(ErrorMessage = CornerRadiusMessage)]
    [Range(0, ShellSettings.MaximumCornerRadius, ErrorMessage = CornerRadiusMessage)]
    public int? CornerRadius
    {
        get;
        set
        {
            if (SetProperty(ref field, value, validate: true) && !HasErrors && value is int radius)
            {
                Change(_stored.CornerRadius, radius, applied => _stored.CornerRadius = applied, nameof(AppliedCornerRadius));
            }
        }
    }

    /// <summary>The radius of the window's corners.</summary>
    public int AppliedCornerRadius => _stored.CornerRadius;

    private void Change<T>(T current, T value, Action<T> store, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(current, value, store, propertyName))
        {
            _save();
        }
    }
}
