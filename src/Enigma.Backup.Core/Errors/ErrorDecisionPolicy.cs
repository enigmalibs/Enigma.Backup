using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Core.Errors;

/// <summary>
/// Wraps an <see cref="IBackupErrorHandler"/> and remembers an "apply to all further errors"
/// decision for the rest of the run, so the user is asked once instead of once per failure.
/// </summary>
/// <remarks>
/// <para>
/// The policy is itself an <see cref="IBackupErrorHandler"/>: a run made of several stages can wrap
/// once and pass the policy down, and a stage that wraps again composes correctly, because a sticky
/// decision is re-reported with <see cref="BackupErrorDecision.ApplyToAll"/> set.
/// </para>
/// <para>
/// <see cref="BackupErrorAction.Retry"/> is deliberately never made sticky: a permanent failure
/// answered with "retry, apply to all" would loop forever.
/// </para>
/// <para>One instance per run; not thread-safe.</para>
/// </remarks>
public sealed class ErrorDecisionPolicy : IBackupErrorHandler
{
    private readonly IBackupErrorHandler _handler;
    private BackupErrorAction? _sticky;

    /// <summary>Creates a policy in front of <paramref name="handler"/>.</summary>
    /// <param name="handler">The handler that is asked whenever no sticky decision is in force.</param>
    public ErrorDecisionPolicy(IBackupErrorHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        _handler = handler;
    }

    /// <summary>The decision in force for every further error, or <see langword="null"/> while errors are still asked about.</summary>
    public BackupErrorAction? StickyAction => _sticky;

    /// <inheritdoc />
    public async Task<BackupErrorDecision> HandleAsync(BackupError error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (_sticky is BackupErrorAction sticky)
        {
            return new BackupErrorDecision(sticky, true);
        }

        BackupErrorDecision decision = await _handler.HandleAsync(error, cancellationToken).ConfigureAwait(false);

        if (decision.ApplyToAll && decision.Action != BackupErrorAction.Retry)
        {
            _sticky = decision.Action;
        }

        return decision;
    }

    /// <summary>
    /// Asks what to do about an entry that could not be read, and carries the answer out: this is what
    /// Skip, Retry and Abort mean, for every stage of a run.
    /// </summary>
    /// <param name="error">The failure to ask about.</param>
    /// <param name="skipped">Where the entry is listed, with the reason, when it is skipped.</param>
    /// <param name="cancellationToken">Stops the run while it waits for the answer.</param>
    /// <returns>
    /// <see langword="true"/> when the caller should try the same entry again, <see langword="false"/> when
    /// the entry has been recorded as skipped and the caller should go on without it.
    /// </returns>
    /// <exception cref="BackupAbortedException">The answer was <see cref="BackupErrorAction.Abort"/>.</exception>
    public async Task<bool> AskToRetryAsync(BackupError error, ICollection<SkippedEntry> skipped, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(skipped);

        BackupErrorDecision decision = await HandleAsync(error, cancellationToken).ConfigureAwait(false);

        switch (decision.Action)
        {
            case BackupErrorAction.Retry:
                return true;

            case BackupErrorAction.Abort:
                throw new BackupAbortedException(error);

            default:
                skipped.Add(new SkippedEntry(error.Path, error.Message));
                return false;
        }
    }
}
