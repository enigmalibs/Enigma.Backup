using System;
using System.ComponentModel;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// The run a run dialog shows, and what closing that dialog means: nothing while the run is going, and the
/// end of it once the run is over.
/// </summary>
/// <remarks>
/// The rules of <see cref="RunDialog"/> without its control, which is what lets them be tested.
/// </remarks>
public sealed class ShownRun
{
    private readonly Action<RunViewModel> _onChanged;
    private readonly Action _close;
    private RunViewModel? _run;

    /// <summary>Creates the rules for one dialog.</summary>
    /// <param name="onChanged">Brings the dialog's title, icon and button up to date with the run.</param>
    /// <param name="close">Closes the dialog.</param>
    public ShownRun(Action<RunViewModel> onChanged, Action close)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        ArgumentNullException.ThrowIfNull(close);

        _onChanged = onChanged;
        _close = close;
    }

    /// <summary>Follows a run instead of the one before it.</summary>
    /// <param name="run">The run the dialog shows from now on.</param>
    public void Show(RunViewModel run)
    {
        ArgumentNullException.ThrowIfNull(run);

        Forget();

        _run = run;
        run.PropertyChanged += OnRunChanged;
        run.CloseRequested += OnCloseRequested;
        _onChanged(run);
    }

    /// <summary>Says what to do about a dialog that has just closed itself.</summary>
    /// <returns>
    /// <see langword="true"/> when it has to be reopened: Escape, a click on the scrim and Cancel's own
    /// close all leave a run that is still going on screen. <see langword="false"/> when the run is over,
    /// and is no longer followed.
    /// </returns>
    public bool MustReopen()
    {
        if (_run is { IsRunning: true })
        {
            return true;
        }

        Forget();

        return false;
    }

    private void OnRunChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_run is RunViewModel run
            && e.PropertyName is nameof(RunViewModel.IsRunning) or nameof(RunViewModel.IsCancelling) or nameof(RunViewModel.DialogTitle))
        {
            _onChanged(run);
        }
    }

    /// <summary>Enter, once the run is over: the content asks, and the dialog closes.</summary>
    private void OnCloseRequested(object? sender, EventArgs e)
    {
        if (_run is { IsRunning: false })
        {
            _close();
        }
    }

    private void Forget()
    {
        if (_run is RunViewModel run)
        {
            run.PropertyChanged -= OnRunChanged;
            run.CloseRequested -= OnCloseRequested;
        }

        _run = null;
    }
}
