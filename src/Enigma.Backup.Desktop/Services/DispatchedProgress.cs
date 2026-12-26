using System;
using System.Threading;

namespace Enigma.Backup.Desktop.Services;

/// <summary>
/// An <see cref="IProgress{T}"/> that shows the latest report on the UI thread, as often as that thread has
/// time for.
/// </summary>
/// <remarks>
/// <para>
/// A run over many small files reports far faster than a window can show it. Queueing every report would
/// keep the UI thread busy long after the run is over, with every click, Cancel included, behind them. So
/// only the latest report is kept, at most one job is waiting to show it, and that job gives way to
/// clicks and repaints.
/// </para>
/// <para>
/// <see cref="Progress{T}"/> would queue them all, and only on the UI thread if it happened to be
/// constructed there — a dependency on where the object was created that is invisible at the point of use
/// and wrong in a test. Going through <see cref="IUiDispatcher"/> makes the marshaling explicit and lets a
/// test apply reports immediately, so what the view model shows after a run is deterministic.
/// </para>
/// </remarks>
/// <typeparam name="T">What the core reports.</typeparam>
internal sealed class DispatchedProgress<T> : IProgress<T>
{
    private readonly Lock _gate = new();
    private readonly IUiDispatcher _dispatcher;
    private readonly Action<T> _apply;
    private T? _latest;
    private bool _isPosted;

    /// <summary>Creates a reporter.</summary>
    /// <param name="dispatcher">The UI thread to apply reports on.</param>
    /// <param name="apply">What to do with a report; one that a newer report has replaced is never passed.</param>
    public DispatchedProgress(IUiDispatcher dispatcher, Action<T> apply)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(apply);

        _dispatcher = dispatcher;
        _apply = apply;
    }

    /// <inheritdoc />
    public void Report(T value)
    {
        lock (_gate)
        {
            _latest = value;

            if (_isPosted)
            {
                return;
            }

            _isPosted = true;
        }

        _dispatcher.PostWhenIdle(ApplyLatest);
    }

    private void ApplyLatest()
    {
        T? latest;

        lock (_gate)
        {
            latest = _latest;
            _isPosted = false;
        }

        // Only ever posted by a report, so there is one.
        _apply(latest!);
    }
}
