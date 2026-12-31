using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Verification;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.ViewModels;
using Microsoft.Extensions.Logging;

namespace Enigma.Backup.Desktop.Services;

/// <summary>Reads an archive back as soon as it is written, when the user has asked for that in the settings.</summary>
/// <remarks>
/// The archive is finished and stays, whatever comes of this: a check that is cancelled or fails says so in the
/// backup's outcome, and takes nothing away from it.
/// </remarks>
public sealed class BackupCheck
{
    private readonly IVerificationService _verifications;
    private readonly IAppSettingsStore _settings;
    private readonly ILogger<BackupCheck> _logger;

    /// <summary>Creates the check.</summary>
    /// <param name="verifications">Reads the archive back.</param>
    /// <param name="settings">Says whether the user wants it.</param>
    /// <param name="logger">Records a check that could not be made.</param>
    public BackupCheck(IVerificationService verifications, IAppSettingsStore settings, ILogger<BackupCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(verifications);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);

        _verifications = verifications;
        _settings = settings;
        _logger = logger;
    }

    /// <summary>Checks a finished backup, if it is to be checked, and returns its outcome.</summary>
    /// <param name="result">What the backup produced.</param>
    /// <param name="password">The password it was encrypted with, if it was.</param>
    /// <param name="run">The run both are shown in.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    public async Task<RunSummary> RunAsync(BackupResult result, string? password, RunContext run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(run);

        RunSummary summary = RunSummary.FromBackup(result);
        if (!_settings.Load().CheckAfterBackup)
        {
            return summary;
        }

        try
        {
            VerificationResult check = await _verifications.VerifyAsync(
                result.OutputPath,
                password,
                run.CreateProgress<VerificationProgress>(static (shown, progress) => shown.ReportReading("Checking what was written", progress)),
                cancellationToken);

            return summary.WithCheck(check);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return summary.WithoutCheck("that was cancelled.");
        }
        catch (Exception exception)
        {
            // Whatever it is, it must not end the run as a backup that failed: the archive is there.
            _logger.LogError(exception, "The archive {Path} could not be checked after it was written.", result.OutputPath);

            return summary.WithoutCheck(exception.UserMessage);
        }
    }
}
