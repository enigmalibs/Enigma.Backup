using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Scanning;

namespace Enigma.Backup.Core.Backups;

/// <summary>
/// A file being read into an archive, and the questions its failures raise: when it cannot be opened, and when
/// it cannot be read any further half-way through.
/// </summary>
internal sealed class SourceFile : IAsyncDisposable
{
    private const int BufferSize = 128 * 1024;

    private readonly string _path;
    private readonly ErrorDecisionPolicy _policy;

    private SourceFile(string path, FileStream stream, ErrorDecisionPolicy policy)
    {
        _path = path;
        _policy = policy;
        Stream = stream;
    }

    /// <summary>The open file. Another one takes its place when a failed read is tried again.</summary>
    public FileStream Stream { get; private set; }

    /// <summary>What to tell about a file whose copy in the archive is damaged, or <see langword="null"/> when it is whole.</summary>
    public SkippedEntry? Damage { get; private set; }

    /// <summary>Opens a source file, routing a refusal through the error handler until it is answered.</summary>
    /// <param name="path">The file to open.</param>
    /// <param name="policy">Asked about every failure.</param>
    /// <param name="skipped">Where the file is listed when the answer is Skip.</param>
    /// <param name="cancellationToken">Stops the run while it waits for an answer.</param>
    /// <returns>The file, or <see langword="null"/> when it was skipped.</returns>
    public static async Task<SourceFile?> OpenAsync(
        string path,
        ErrorDecisionPolicy policy,
        ICollection<SkippedEntry> skipped,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return new SourceFile(path, Open(path), policy);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                BackupError error = new(KindOf(exception), path, $"'{path}' could not be read: {exception.Message}", exception);

                if (!await policy.AskToRetryAsync(error, skipped, cancellationToken).ConfigureAwait(false))
                {
                    return null;
                }
            }
        }
    }

    /// <summary>Asks about a read that failed, and carries the answer out.</summary>
    /// <remarks>
    /// The entry's header, with its size, is in the archive already, so the file cannot be left out any more. What
    /// a Skip costs is this one copy, which <see cref="Damage"/> then describes.
    /// </remarks>
    /// <param name="cause">Why the read failed.</param>
    /// <param name="position">How much of the file is in the archive.</param>
    /// <param name="cancellationToken">Stops the run while it waits for an answer.</param>
    /// <returns>
    /// The file, opened again and ready to be read from <paramref name="position"/>, because a handle does not
    /// come back when its drive does; or <see langword="null"/> when the rest is not to be read.
    /// </returns>
    public async Task<Stream?> RecoverAsync(Exception cause, long position, CancellationToken cancellationToken)
    {
        // It was open, so whatever the system calls this, it is not the access to the file that is missing.
        BackupErrorKind kind = BackupErrorKind.ReadFailed;

        while (true)
        {
            BackupError error = new(
                kind,
                _path,
                $"'{_path}' became unreadable while it was being archived: {cause.Message}",
                cause);

            if (!await _policy.AskToRetryAsync(error, new List<SkippedEntry>(), cancellationToken).ConfigureAwait(false))
            {
                Damage = new SkippedEntry(_path, string.Create(
                    CultureInfo.CurrentCulture,
                    $"{error.Message} The archive holds a damaged copy: the first {position:N0} bytes, and zeros for the rest."));

                return null;
            }

            try
            {
                FileStream reopened = Open(_path);
                await Stream.DisposeAsync().ConfigureAwait(false);
                Stream = reopened;
                reopened.Position = position;

                return reopened;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                cause = exception;
                kind = KindOf(exception);
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Stream.DisposeAsync();

    private static FileStream Open(string path)
    {
        // The scan left these out, but that was a while ago, and opening a pipe waits for whoever writes to it:
        // neither Cancel nor a question would be heard any more.
        if (FileTypes.DescribeSpecial(path) is string special)
        {
            throw new IOException($"It is {special} now, not a file.");
        }

        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,

            // A file another program is writing to must still be backed up, so its own lock is not
            // demanded here; the entry is size-stable either way.
            Share = FileShare.ReadWrite | FileShare.Delete,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            BufferSize = BufferSize,
        });
    }

    private static BackupErrorKind KindOf(Exception exception) => exception switch
    {
        FileNotFoundException or DirectoryNotFoundException => BackupErrorKind.MissingInput,
        UnauthorizedAccessException => BackupErrorKind.AccessDenied,
        _ => BackupErrorKind.ReadFailed,
    };
}
