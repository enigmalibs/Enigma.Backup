using System;
using Avalonia;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The window's dialogs besides its questions: a profile, and a run.</summary>
/// <remarks>
/// The library's shell has one dialog host, for the questions. <see cref="MainWindow"/> puts this control
/// just under that one, over everything else below the title bar.
/// </remarks>
public partial class WindowDialogs : UserControl
{
    /// <summary>Creates the two hosts, closed.</summary>
    public WindowDialogs()
    {
        InitializeComponent();

        HostProfileDialog.PropertyChanged += OnHostPropertyChanged;
        HostRunDialog.PropertyChanged += OnHostPropertyChanged;
    }

    /// <summary>Raised when one of the two dialogs opens or closes.</summary>
    public event EventHandler? IsAnyOpenChanged;

    /// <summary>Whether one of the two dialogs is open.</summary>
    public bool IsAnyOpen => HostProfileDialog.IsOpen || HostRunDialog.IsOpen;

    /// <inheritdoc />
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        // This control fills the room under the title bar, which is the room a dialog has.
        Size size = LargeDialogSize.For(e.NewSize);
        HostProfileDialog.DialogWidth = size.Width;
        HostProfileDialog.DialogHeight = size.Height;
    }

    private void OnHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentDialog.IsOpenProperty)
        {
            IsAnyOpenChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
