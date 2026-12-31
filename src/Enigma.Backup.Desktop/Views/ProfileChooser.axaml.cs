using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The content of the dialog that asks which profile to back up.</summary>
public partial class ProfileChooser : UserControl
{
    // Parameterless constructor for the XAML previewer/designer.
    public ProfileChooser()
    {
        InitializeComponent();
    }

    /// <summary>Creates the dialog's content around its view model.</summary>
    /// <param name="viewModel">The question, which also holds the answer afterwards.</param>
    public ProfileChooser(ProfileChooserViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        DataContext = viewModel;

        // Enter and a double-click choose, as the dialog's own button does.
        Browser.Activated += (_, _) => viewModel.ChooseCommand.Execute(null);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Typing is how a long list gets short, so that is where the focus goes. Posted because this
        // content is attached while the dialog host is still collapsed, and an invisible control cannot
        // take the focus.
        Dispatcher.UIThread.Post(Browser.FocusSearch, DispatcherPriority.Loaded);
    }
}
