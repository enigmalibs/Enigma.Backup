using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The saved profiles as a list to search, with a summary of the selected one.</summary>
/// <remarks>
/// It can be used without leaving the search box: Up and Down move the selection from there. What Enter and a
/// double-click do depends on where it is shown, so they are only reported, through <see cref="Activated"/>.
/// </remarks>
public partial class ProfileBrowser : UserControl
{
    public ProfileBrowser()
    {
        InitializeComponent();

        // On the way down to the control that has the focus: the list would take Enter for itself.
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        List.DoubleTapped += OnListDoubleTapped;
    }

    /// <summary>Raised when the selected profile is double-clicked, or Enter is pressed.</summary>
    public event EventHandler? Activated;

    /// <summary>Puts the keyboard focus in the search box.</summary>
    public void FocusSearch() => SearchBox.Focus();

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || DataContext is not ProfileListViewModel profiles)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
                Activated?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;

            // In the list itself the arrows are the list's own.
            case Key.Up when SearchBox.IsKeyboardFocusWithin:
                profiles.MoveSelection(-1);
                e.Handled = true;
                break;

            case Key.Down when SearchBox.IsKeyboardFocusWithin:
                profiles.MoveSelection(1);
                e.Handled = true;
                break;
        }
    }

    private void OnListDoubleTapped(object? sender, TappedEventArgs e)
    {
        // On a row, that is: not on the scroll bar, nor on the empty space below the last one.
        if ((e.Source as Control)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
        {
            Activated?.Invoke(this, EventArgs.Empty);
        }
    }
}
