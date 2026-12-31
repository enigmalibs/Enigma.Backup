using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>Scans of a few inputs, for the tests that ask only what comes out.</summary>
public static class Scans
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static InputScanner Scanner { get; } = new();

    public static BackupProfile Profile(params string[] inputs) => new()
    {
        Name = "test",
        Inputs = [.. inputs],
    };

    public static Task<ScanResult> ScanAsync(BackupProfile profile, ScriptedErrorHandler? handler = null) =>
        Scanner.ScanAsync(profile, handler ?? new ScriptedErrorHandler(BackupErrorDecision.Abort()), Token);

    public static string[] ArchivePaths(ScanResult result) => [.. result.Entries.Select(entry => entry.ArchivePath)];
}
