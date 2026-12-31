using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Backup.Desktop.Views;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The <see cref="IProfileDialogs"/> that draws on a <see cref="ContentDialog"/> of its own.</summary>
/// <remarks>
/// <para>
/// A host of its own, not the one <see cref="DialogService"/> asks its questions on: a form raises questions
/// while it is on screen — a pattern to add, changes to discard, a save that failed — and those have to appear
/// above it. <c>MainWindow</c> puts this host below the other two, and sizes it with the window.
/// </para>
/// <para>
/// The library's dialog closes itself on any footer button, on Escape and on a click on its scrim, and offers
/// no way to refuse. A form that is not finished (<see cref="ProfileFormViewModel.MayClose"/>) is therefore
/// reopened in the same call that closed it, before anything is drawn, as <see cref="RunDialog"/> does with a
/// run that is still going.
/// </para>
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
    public Task ChooseAsync(ProfileChooserViewModel chooser)
    {
        ArgumentNullException.ThrowIfNull(chooser);

        ContentDialog host = RequireHost();
        host.Title = "Choose a profile";
        host.Content = new ProfileChooser(chooser);
        host.PrimaryButtonText = "Choose";
        host.PrimaryButtonCommand = chooser.ChooseCommand;

        return ShowAsync(host, chooser, static _ => false);
    }

    /// <inheritdoc />
    public Task EditAsync(ProfileFormViewModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        ContentDialog host = RequireHost();
        ProfileForm content = new(form);
        host.Title = form.Title;
        host.Content = content;
        host.PrimaryButtonText = "Save";
        host.PrimaryButtonCommand = form.SaveCommand;

        return ShowAsync(host, form, result =>
        {
            if (form.MayClose)
            {
                return false;
            }

            host.IsOpen = true;

            // Now, not later: a question that is about to be raised takes the focus after this, and gives it
            // back to the field that has it here.
            content.TakeFocus();

            // Save goes on by itself, and closes the dialog once it is through. Cancel, Escape and a click
            // outside all ask to leave.
            if (result is not DialogResult.Primary)
            {
                form.LeaveCommand.Execute(null);
            }

            return true;
        });
    }

    /// <summary>Opens the host, already filled, and returns once it has closed for good.</summary>
    /// <param name="host">The dialog.</param>
    /// <param name="viewModel">What it shows, which may ask for it to close.</param>
    /// <param name="reopen">
    /// Told that the dialog has just closed itself, and how; it reopens it if it has to, and returns whether
    /// it did.
    /// </param>
    private static async Task ShowAsync(ContentDialog host, DialogViewModel viewModel, Func<DialogResult, bool> reopen)
    {
        TaskCompletionSource closed = new();

        void OnClosed(object? sender, DialogResult result)
        {
            if (!reopen(result))
            {
                closed.TrySetResult();
            }
        }

        // Posted, because a button closes the dialog itself, right after running the command that asks for
        // it: this then finds the dialog closed, and must not close the next one.
        void OnCloseRequested(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
        {
            if (!closed.Task.IsCompleted)
            {
                host.HideAsync().ReportFault();
            }
        });

        host.CloseButtonText = "Cancel";
        host.DefaultButton = DefaultButton.Primary;
        host.Closed += OnClosed;
        viewModel.CloseRequested += OnCloseRequested;

        try
        {
            host.IsOpen = true;
            await closed.Task;
        }
        finally
        {
            host.Closed -= OnClosed;
            viewModel.CloseRequested -= OnCloseRequested;
            host.PrimaryButtonCommand = null;
            host.Content = null;
        }
    }

    private ContentDialog RequireHost() =>
        _host ?? throw new InvalidOperationException("The profile dialogs have no host. Call SetHost first.");
}
