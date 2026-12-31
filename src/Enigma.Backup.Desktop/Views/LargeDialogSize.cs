using System;
using Avalonia;

namespace Enigma.Backup.Desktop.Views;

/// <summary>How much of the window the dialogs that show profiles take.</summary>
public static class LargeDialogSize
{
    private const double Share = 0.8;

    /// <summary>What a list beside a summary, or the profile form, needs to be readable.</summary>
    private static readonly Size _smallest = new(640, 520);

    /// <summary>The part of the window that always stays visible around the dialog, on each side.</summary>
    private const double Edge = 16;

    /// <summary>Sizes the dialog for a window: 80 % of it, or more where 80 % would be too little to work in.</summary>
    /// <param name="window">The size of the window's content.</param>
    public static Size For(Size window) => new(
        For(window.Width, _smallest.Width),
        For(window.Height, _smallest.Height));

    private static double For(double window, double smallest) =>
        Math.Max(0, Math.Min(window - (2 * Edge), Math.Max(window * Share, smallest)));
}
