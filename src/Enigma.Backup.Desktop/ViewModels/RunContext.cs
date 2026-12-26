using System;
using Enigma.Backup.Desktop.Services;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// What <see cref="RunCoordinator"/> hands the operation it runs: the way to show progress on the run's
/// dialog.
/// </summary>
/// <remarks>
/// The operation works on a thread-pool thread and the run is shown on the UI thread, so the operation is
/// not given the <see cref="RunViewModel"/> itself. What it reports is applied there on its behalf.
/// </remarks>
public sealed class RunContext
{
    private readonly RunViewModel _run;
    private readonly IUiDispatcher _dispatcher;

    /// <summary>Creates the context of one run.</summary>
    /// <param name="run">The run being shown.</param>
    /// <param name="dispatcher">The UI thread its progress is applied on.</param>
    public RunContext(RunViewModel run, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(dispatcher);

        _run = run;
        _dispatcher = dispatcher;
    }

    /// <summary>Creates the progress reporter a core service is given.</summary>
    /// <typeparam name="T">What the service reports.</typeparam>
    /// <param name="apply">Shows one report on the run; called on the UI thread, whichever thread reports.</param>
    public IProgress<T> CreateProgress<T>(Action<RunViewModel, T> apply)
    {
        ArgumentNullException.ThrowIfNull(apply);

        return new DispatchedProgress<T>(_dispatcher, report => apply(_run, report));
    }
}
