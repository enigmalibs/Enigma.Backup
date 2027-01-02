using Avalonia;
using Avalonia.Controls;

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
    }

    /// <inheritdoc />
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        // This control fills the room under the title bar, which is the room a dialog has.
        Size size = LargeDialogSize.For(e.NewSize);
        HostProfileDialog.DialogWidth = size.Width;
        HostProfileDialog.DialogHeight = size.Height;
    }
}
