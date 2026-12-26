using System.Threading;
using Microsoft.Extensions.Hosting;

namespace Enigma.Backup.Desktop.Tests.TestSupport;

/// <summary>The host's lifetime, without a host: <see cref="StopApplication"/> is the app closing.</summary>
internal sealed class FakeAppLifetime : IHostApplicationLifetime
{
    private readonly CancellationTokenSource _stopping = new();

    /// <inheritdoc />
    public CancellationToken ApplicationStarted => CancellationToken.None;

    /// <inheritdoc />
    public CancellationToken ApplicationStopping => _stopping.Token;

    /// <inheritdoc />
    public CancellationToken ApplicationStopped => CancellationToken.None;

    /// <inheritdoc />
    public void StopApplication() => _stopping.Cancel();
}
