using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Backup.Desktop.Views;
using Enigma.Icons.Phosphor;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The <see cref="IRunDialog"/> that shows a run on a <see cref="ContentDialog"/> of its own.</summary>
/// <remarks>
/// <para>
/// A host of its own, not the one <see cref="DialogService"/> asks its questions on: a run raises
/// questions while it is on screen — an unreadable file, a restore conflict, a password — and those have
/// to appear *above* it. On the one shared host they would replace the run, or wait for it to close and
/// never be answered. <c>MainWindow</c> puts this host just below the question host for that reason.
/// </para>
/// <para>
/// The library's dialog closes itself on any footer button, on Escape and on a click on its scrim, and
/// offers no way to refuse. While the run is going none of those may end it — a stray click must not
/// abandon a long backup's progress, and only Cancel may stop it — so a close that arrives while the run
/// is still going (<see cref="ShownRun"/> decides) is undone at once: the dialog is reopened in the same
/// call that closed it, before anything is drawn. Cancel's own close is undone the same way; the dialog
/// stays up to show the run stopping, and then how it ended.
/// </para>
/// <para>
/// Every call arrives on the UI thread already: a run is started by a command, and the core's progress
/// reaches the run through <see cref="DispatchedProgress{T}"/>.
/// </para>
/// </remarks>
public sealed class RunDialog : IRunDialog
{
    private readonly ShownRun _shown;
    private ContentDialog? _host;

    /// <summary>Creates a run dialog, which needs a host before it can show anything.</summary>
    public RunDialog()
    {
        _shown = new ShownRun(
            run =>
            {
                if (_host is ContentDialog host)
                {
                    Configure(host, run);
                }
            },
            () => _host?.HideAsync().ReportFault());
    }

    /// <summary>
    /// Hands the dialog the control it draws on. <see cref="App"/> calls this once, before the window
    /// is shown; <see cref="ShowAsync"/> throws until it has.
    /// </summary>
    /// <param name="host">The window's run dialog host.</param>
    public void SetHost(ContentDialog host)
    {
        ArgumentNullException.ThrowIfNull(host);

        if (_host is not null)
        {
            _host.Closed -= OnClosed;
        }

        _host = host;
        _host.Closed += OnClosed;
    }

    /// <inheritdoc />
    public Task ShowAsync(RunViewModel run, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);

        ContentDialog host = _host
            ?? throw new InvalidOperationException("The run dialog has no host. Call SetHost first.");

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        host.Content = new RunView(run);
        _shown.Show(run);
        host.IsOpen = true;

        return Task.CompletedTask;
    }

    /// <summary>Titles the dialog and sets its one button for where the run stands.</summary>
    private static void Configure(ContentDialog host, RunViewModel run)
    {
        host.Title = run.DialogTitle;

        if (run.IsRunning)
        {
            host.IconData = ThemeAssets.Glyph(PhosphorIcon.HourglassMedium);
            host.IconBrush = null;
            host.CloseButtonText = "Cancel";

            // Greyed out by its command once pressed: the run is stopping, and a second press could do
            // nothing more.
            host.CloseButtonCommand = run.CancelCommand;
            host.DefaultButton = DefaultButton.None;

            return;
        }

        // Over: Close is all there is left to do, and any way of closing now means it.
        (PhosphorIcon icon, string brushKey) = run.Summary switch
        {
            { IsSuccess: true } => (PhosphorIcon.CheckCircle, "EnigmaSuccessBrush"),
            { IsFailure: true } => (PhosphorIcon.WarningCircle, "EnigmaErrorBrush"),
            _ => (PhosphorIcon.Warning, "EnigmaWarningBrush"),
        };

        host.IconData = ThemeAssets.Glyph(icon);
        host.IconBrush = ThemeAssets.Brush(brushKey);
        host.CloseButtonText = "Close";
        host.CloseButtonCommand = null;
        host.DefaultButton = DefaultButton.Close;
    }

    private void OnClosed(object? sender, DialogResult result)
    {
        if (sender is not ContentDialog host)
        {
            return;
        }

        if (_shown.MustReopen())
        {
            host.IsOpen = true;

            // Closing took the focus out of the content, and nothing else puts it back: the host never
            // focuses a button of its own (see MainWindow.axaml), because the one it has is Cancel.
            (host.Content as RunView)?.TakeFocus();

            return;
        }

        host.Content = null;
    }
}
