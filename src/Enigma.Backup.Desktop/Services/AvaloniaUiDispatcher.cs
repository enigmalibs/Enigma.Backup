using System;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The <see cref="IUiDispatcher"/> over Avalonia's UI thread.</summary>
/// <remarks>
/// Work already on the UI thread runs inline rather than being queued behind whatever else is
/// pending: a dialog opened from a command handler should not wait its turn.
/// <see cref="PostWhenIdle"/> is the exception, since waiting is what it is for.
/// </remarks>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (Dispatcher.UIThread.CheckAccess())
        {
            action();

            return;
        }

        Dispatcher.UIThread.Post(action);
    }

    /// <inheritdoc />
    public void PostWhenIdle(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Dispatcher.UIThread.Post(action, DispatcherPriority.Background);
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<Task<T>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return Dispatcher.UIThread.CheckAccess() ? operation() : Dispatcher.UIThread.InvokeAsync(operation);
    }
}
