using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;

namespace Enigma.Backup.Core.Verification;

/// <summary>
/// The <see cref="IVerificationService"/>: recomputes an archive's SHA-256 and compares it with what the backup
/// recorded, and reads its contents to the end, as a restore would.
/// </summary>
/// <remarks>
/// <para>
/// The digest catches what a backup is actually at risk of — bit rot, a truncated copy, a bad transfer
/// to another disk — because it was taken from the bytes that were written, so any difference in the
/// bytes that are read shows up. It says nothing about whether those bytes can be restored, which is what
/// reading the contents is for: the same <see cref="ArchiveReader"/> a restore uses takes them, and only
/// writing them is left out.
/// </para>
/// <para>
/// Both come out of a single read of the file, because the contents are read <em>through</em> the hashing
/// stream. A zip is the exception: it is read by seeking, so its digest is a read of its own.
/// </para>
/// <para>
/// A missing or unreadable sidecar is reported as an outcome rather than thrown: an archive whose
/// sidecar was lost is a normal situation the user has to be told about, not a program error. Its contents
/// are read all the same. <see cref="Verdict"/> puts the two answers into words.
/// </para>
/// </remarks>
public sealed class VerificationService : IVerificationService
{
    private const int BufferSize = 1024 * 1024;

    /// <summary>How much has to be read before another progress report is worth making.</summary>
    private const long ReportInterval = 1024 * 1024;

    private readonly TimeProvider _timeProvider;
    private readonly IKeyDerivation _keyDerivation;

    /// <summary>Creates a verification service.</summary>
    /// <param name="timeProvider">Measures how long a verification took.</param>
    /// <param name="keyDerivation">Turns a password into the key of an encrypted archive.</param>
    public VerificationService(TimeProvider timeProvider, IKeyDerivation keyDerivation)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(keyDerivation);

        _timeProvider = timeProvider;
        _keyDerivation = keyDerivation;
    }

    /// <inheritdoc />
    public async Task<bool> NeedsPasswordAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);

        ThrowIfMissing(archivePath);

        await using FileStream archive = OpenArchive(archivePath);

        return await IsEncryptedAsync(archive, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<VerificationResult> VerifyAsync(
        string archivePath,
        string? password = null,
        IProgress<VerificationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);

        long startedAt = _timeProvider.GetTimestamp();

        ThrowIfMissing(archivePath);

        (ChecksumState checksum, string? expected) = await ReadChecksumAsync(archivePath, cancellationToken).ConfigureAwait(false);
        (ContentsReading contents, string? actual, long bytesRead) =
            await ReadArchiveAsync(archivePath, password, hasChecksum: expected is not null, progress, cancellationToken).ConfigureAwait(false);

        if (expected is not null && !string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
        {
            checksum = ChecksumState.Differs;
        }

        (VerificationOutcome outcome, string message) = Verdict.Of(Path.GetFileName(archivePath), checksum, contents);

        return new VerificationResult
        {
            ArchivePath = archivePath,
            SidecarPath = Sha256Sidecar.GetPath(archivePath),
            Outcome = outcome,
            ExpectedSha256 = expected,
            ActualSha256 = actual,
            BytesRead = bytesRead,
            Duration = _timeProvider.GetElapsedTime(startedAt),
            Message = message,
            IsEncrypted = contents.IsEncrypted,
            PayloadAuthenticated = contents.IsAuthenticated,
            ContentsRead = contents.ReachedTheEnd,
            FileCount = contents.FileCount,
            DirectoryCount = contents.DirectoryCount,
            LeftOut = contents.LeftOut,
        };
    }

    /// <inheritdoc />
    public async Task<VerificationOutcome> CompareChecksumAsync(
        string archivePath,
        IProgress<VerificationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);

        ThrowIfMissing(archivePath);

        (ChecksumState checksum, string? expected) = await ReadChecksumAsync(archivePath, cancellationToken).ConfigureAwait(false);
        if (expected is null)
        {
            return checksum == ChecksumState.Missing ? VerificationOutcome.SidecarMissing : VerificationOutcome.SidecarUnreadable;
        }

        await using FileStream archive = OpenArchive(archivePath);
        ProgressMeter meter = new(progress, archive.Length);
        await using HashingReadStream hashing = new(archive, meter.Report);

        await hashing.CopyToAsync(Stream.Null, BufferSize, cancellationToken).ConfigureAwait(false);
        meter.Finish();

        return string.Equals(expected, hashing.GetHashHex(), StringComparison.OrdinalIgnoreCase)
            ? VerificationOutcome.Succeeded
            : VerificationOutcome.HashMismatch;
    }

    private static void ThrowIfMissing(string archivePath)
    {
        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException($"The archive '{archivePath}' does not exist.", archivePath);
        }
    }

    /// <summary>Reads the checksum file beside an archive, if it can be used.</summary>
    /// <returns>The digest it holds, which nothing has been compared with yet, or why there is none.</returns>
    private static async Task<(ChecksumState State, string? Digest)> ReadChecksumAsync(string archivePath, CancellationToken cancellationToken)
    {
        FileInfo sidecar = new(Sha256Sidecar.GetPath(archivePath));
        if (!sidecar.Exists)
        {
            return (ChecksumState.Missing, null);
        }

        return !sidecar.IsTooLargeToReadWhole
            && Sha256Sidecar.TryParse(await File.ReadAllTextAsync(sidecar.FullName, cancellationToken).ConfigureAwait(false), out string digest)
                ? (ChecksumState.Matches, digest)
                : (ChecksumState.Unreadable, null);
    }

    private static FileStream OpenArchive(string archivePath) => new(
        archivePath,
        new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            BufferSize = BufferSize,
        });

    /// <summary>Reads the archive: its digest, when there is one to compare it with, and its contents.</summary>
    private async Task<(ContentsReading Contents, string? Digest, long BytesRead)> ReadArchiveAsync(
        string archivePath,
        string? password,
        bool hasChecksum,
        IProgress<VerificationProgress>? progress,
        CancellationToken cancellationToken)
    {
        await using FileStream archive = OpenArchive(archivePath);

        ArchiveLayer? layer = null;
        Exception? problem = null;

        try
        {
            layer = await ArchiveFormatDetector.DetectAsync(archive, cancellationToken).ConfigureAwait(false);
        }
        catch (ArchiveFormatException exception)
        {
            // Not an archive at all. Its digest is still worth comparing, so this is not the end of it.
            problem = exception;
        }

        bool encrypted = layer == ArchiveLayer.Ebk1;
        bool readable = !encrypted || !string.IsNullOrEmpty(password);

        if (!readable && !hasChecksum)
        {
            return (new ContentsReading { IsEncrypted = true, WasAttempted = false }, null, 0);
        }

        // A zip's table is at its end, so it cannot be read on the way past: its digest comes first, on its own.
        bool zip = layer == ArchiveLayer.Zip;
        bool twice = zip && hasChecksum;
        ProgressMeter meter = new(progress, twice ? 2 * archive.Length : archive.Length);
        await using HashingReadStream hashing = new(archive, meter.Report);

        ContentsCheck check = new(zip ? () => meter.Report(hashing.BytesRead + archive.Position) : null);

        if (layer is ArchiveLayer tar && !zip && readable)
        {
            problem = await TryReadAsync(
                () => ArchiveReader.ReadTarAsync(hashing, archivePath, tar, password, _keyDerivation, check, cancellationToken)).ConfigureAwait(false);
        }

        if (!zip || hasChecksum)
        {
            // Whatever the contents did or did not consume, the rest of the file still has to go through the
            // digest: the checksum is about the file.
            await hashing.CopyToAsync(Stream.Null, BufferSize, cancellationToken).ConfigureAwait(false);
        }

        if (zip)
        {
            archive.Seek(0, SeekOrigin.Begin);
            problem = await TryReadAsync(
                () => ArchiveReader.ReadZipAsync(archive, archivePath, check, static _ => { }, cancellationToken)).ConfigureAwait(false);
        }

        meter.Finish();

        ContentsReading contents = new()
        {
            IsEncrypted = encrypted,
            WasAttempted = readable,
            Problem = problem,
            FileCount = check.FileCount,
            DirectoryCount = check.DirectoryCount,
            LeftOut = check.LeftOut,
        };

        return (contents, !zip || hasChecksum ? hashing.GetHashHex() : null, archive.Length);
    }

    /// <summary>Reads the contents, and returns what is wrong with them if they cannot be.</summary>
    /// <remarks>A disk that fails is not among it: that says nothing about the archive, and ends the check.</remarks>
    private static async Task<Exception?> TryReadAsync(Func<Task> read)
    {
        try
        {
            await read().ConfigureAwait(false);

            return null;
        }
        catch (Exception exception) when (exception is ArchiveFormatException or EncryptedArchiveException)
        {
            return exception;
        }
    }

    /// <summary>Tells whether the file starts with the <c>EBK1</c> marker, and rewinds it.</summary>
    private static async Task<bool> IsEncryptedAsync(Stream archive, CancellationToken cancellationToken)
    {
        byte[] signature = new byte[Ebk1Header.Magic.Length];
        int read = await archive.ReadAtLeastAsync(signature, signature.Length, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
        archive.Seek(0, SeekOrigin.Begin);

        return read == signature.Length && signature.AsSpan().SequenceEqual(Ebk1Header.Magic);
    }

    /// <summary>Reports how far a check has got, now and then and never backwards.</summary>
    private sealed class ProgressMeter
    {
        private readonly IProgress<VerificationProgress>? _progress;
        private readonly long _total;
        private long _lastReported;

        public ProgressMeter(IProgress<VerificationProgress>? progress, long total)
        {
            _progress = progress;
            _total = total;
            _progress?.Report(new VerificationProgress(0, total));
        }

        public void Report(long processed)
        {
            if (processed - _lastReported >= ReportInterval)
            {
                _lastReported = processed;
                _progress?.Report(new VerificationProgress(processed, _total));
            }
        }

        public void Finish() => _progress?.Report(new VerificationProgress(_total, _total));
    }
}
