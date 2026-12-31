using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The content of the dialog a profile is made, changed or copied in.</summary>
/// <remarks>Enter does not save: the form is long, and its first field is not the last thing to fill in.</remarks>
public partial class ProfileForm : UserControl
{
    /// <summary>The field that had the focus last.</summary>
    private InputElement? _lastFocused;

    // Parameterless constructor for the XAML previewer/designer.
    public ProfileForm()
    {
        InitializeComponent();

        AddHandler(GotFocusEvent, (_, e) => _lastFocused = e.Source as InputElement);
    }

    /// <summary>Creates the dialog's content around its view model.</summary>
    /// <param name="viewModel">The form.</param>
    public ProfileForm(ProfileFormViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        DataContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Posted because this content is attached while the dialog host is still collapsed, and an invisible
        // control cannot take the focus.
        Dispatcher.UIThread.Post(TakeFocus, DispatcherPriority.Loaded);
    }

    /// <summary>Puts the keyboard focus where it was last, which is the name to begin with.</summary>
    internal void TakeFocus()
    {
        // What had it last may be a button that its own command has disabled since.
        if (_lastFocused?.Focus() is not true)
        {
            NameBox.Focus();
        }
    }
}
