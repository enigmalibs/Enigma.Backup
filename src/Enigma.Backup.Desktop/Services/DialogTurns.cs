using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Desktop.Services;

/// <summary>Makes the dialogs of one host take turns.</summary>
/// <remarks>
/// Showing a dialog on a host replaces whatever it held, so a dialog asked for while another is open waits
/// until that one has closed. A dialog must therefore never be asked for from inside another one's: it
/// would wait for itself.
/// </remarks>
public sealed class DialogTurns
{
    /// <summary>Held from the moment a dialog is raised until it has closed.</summary>
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>Raises a dialog as soon as the host is free.</summary>
    /// <typeparam name="TResult">What the dialog's answer is.</typeparam>
    /// <param name="show">Raises the dialog, and completes with its answer once it has closed.</param>
    /// <param name="answerWhenStopped">
    /// The answer of a dialog whose run was stopped before its turn came. It is not shown at all: a run that
    /// has been stopped does not get to ask.
    /// </param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The dialog's answer.</returns>
    public async Task<TResult> TakeAsync<TResult>(
        Func<Task<TResult>> show,
        Func<TResult> answerWhenStopped,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(show);
        ArgumentNullException.ThrowIfNull(answerWhenStopped);

        try
        {
            await _turn.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return answerWhenStopped();
        }

        try
        {
            return await show();
        }
        finally
        {
            _turn.Release();
        }
    }
}
