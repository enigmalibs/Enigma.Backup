using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Services;

/// <summary>A task nobody waits for: its failure is reported when it happens, and nothing else is.</summary>
[Collection(nameof(UnhandledExceptionHooksCollection))]
public sealed class DiscardedTaskExtensionsTests : IDisposable
{
    private readonly RecordingReporter _reporter = new();

    public DiscardedTaskExtensionsTests()
    {
        // Whatever an earlier test left in the hooks goes to a reporter nobody reads.
        UnhandledExceptionHooks.Attach(new RecordingReporter());
        UnhandledExceptionHooks.Detach();
        UnhandledExceptionHooks.Attach(_reporter);
    }

    public void Dispose() => UnhandledExceptionHooks.Detach();

    [Fact]
    public void AFailure_IsReportedAsSoonAsItHappens()
    {
        InvalidOperationException failure = Thrown.Error();
        TaskCompletionSource discarded = new();

        discarded.Task.ReportFault();
        Assert.Empty(_reporter.Reports);

        discarded.SetException(failure);

        (Exception exception, UnhandledErrorSource source) = Assert.Single(_reporter.Reports);
        Assert.Same(failure, exception.GetBaseException());
        Assert.Equal(UnhandledErrorSource.UnobservedTask, source);
    }

    [Fact]
    public void ASuccessOrACancellation_IsNot()
    {
        Task.CompletedTask.ReportFault();
        Task.FromCanceled(new CancellationToken(canceled: true)).ReportFault();

        Assert.Empty(_reporter.Reports);
    }
}
