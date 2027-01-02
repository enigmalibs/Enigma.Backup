using System;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.Services;

/// <summary>Paints the whole app in a theme variant, and says which one is on screen.</summary>
/// <remarks>
/// The seam exists for very little Avalonia — the application's requested variant and its actual one —
/// because that would otherwise sit in a view model, and no view model in this app
/// names Avalonia. It is also what lets a test watch the theme being applied without an
/// <c>Application</c> existing at all.
/// </remarks>
public interface IThemeSwitcher
{
    /// <summary>Repaints the app, immediately.</summary>
    /// <param name="theme">
    /// Which variant, with <see cref="AppTheme.System"/> meaning "whatever the operating system asks
    /// for, now and after it changes".
    /// </param>
    void Apply(AppTheme theme);

    /// <summary>
    /// Whether the app is painted dark at the moment: chosen, or what the operating system asks for.
    /// </summary>
    bool IsDark { get; }

    /// <summary>Raised when <see cref="IsDark"/> may have changed, the operating system's doing included.</summary>
    event EventHandler? IsDarkChanged;
}
