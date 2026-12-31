using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Backup.Desktop.Views;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The <see cref="IProfileDialogs"/> that draws on a <see cref="ContentDialog"/> of its own.</summary>
/// <remarks>
/// A host of its own, not the one <see cref="DialogService"/> asks its questions on: that one shows a dialog
/// at a time and is sized for a question. <c>MainWindow</c> puts this host below the other two, and sizes it
/// with the window.
/// </remarks>
public sealed class ProfileDialogs : IProfileDialogs
{
    private ContentDialog? _host;

    /// <summary>
    /// Hands the dialogs the control they draw on. <see cref="App"/> calls this once, before the window is
    /// shown; every dialog throws until it has.
    /// </summary>
    /// <param name="host">The window's profile dialog host.</param>
    public void SetHost(ContentDialog host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
    }

    /// <inheritdoc />
    public async Task ChooseAsync(ProfileChooserViewModel chooser)
    {
        ArgumentNullException.ThrowIfNull(chooser);

        ContentDialog host = _host
            ?? throw new InvalidOperationException("The profile dialogs have no host. Call SetHost first.");

        // Posted, so that a button's own close comes first and this one finds the dialog closed; it is for
        // Enter and a double-click, which the content handles.
        void OnCloseRequested(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() => host.HideAsync().ReportFault());

        chooser.CloseRequested += OnCloseRequested;

        try
        {
            host.Title = "Choose a profile";
            host.Content = new ProfileChooser(chooser);
            host.PrimaryButtonText = "Choose";
            host.PrimaryButtonCommand = chooser.ChooseCommand;
            host.CloseButtonText = "Cancel";
            host.DefaultButton = DefaultButton.Primary;

            await host.ShowAsync();
        }
        finally
        {
            chooser.CloseRequested -= OnCloseRequested;
            host.PrimaryButtonCommand = null;
            host.Content = null;
        }
    }
}
