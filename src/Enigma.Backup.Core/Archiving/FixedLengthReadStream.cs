using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Core.Archiving;

/// <summary>
/// A read-through stream that always delivers exactly the length it promised, and reports the bytes
/// it hands out as it goes.
/// </summary>
/// <remarks>
/// <para>
/// A tar entry's size is written into its header <em>before</em> its data, so the data has to match
/// the size to the byte. A file that is being written to while the backup runs — a log, a database, a
/// file the user just saved — breaks that promise, and the archive would be silently corrupt. So a
/// source that grew is read only up to the length recorded in the header, and a source that shrank is
/// padded with zeros to it and reports <see cref="SourcePadded"/>, so the run can warn about the
/// file instead of lying about it.
/// </para>
/// <para>
/// A read that fails is asked about here, because this is the last place that knows what it was: once the
/// exception has come up through the archive writer, a failed read and a failed write look the same. The answer
/// is another stream to go on with, or none, and then zeros take the place of the rest.
/// </para>
/// <para>This is also where per-file byte progress comes from, which is what keeps a multi-gigabyte
/// file from looking like a frozen progress bar.</para>
/// </remarks>
internal sealed class FixedLengthReadStream : Stream
{
    private readonly Func<Exception, long, CancellationToken, Task<Stream?>> _recover;
    private readonly long _length;
    private readonly Action<int>? _onBytesRead;
    private Stream _source;
    private long _position;
    private bool _sourceEnded;
    private bool _sourceAbandoned;

    /// <summary>Creates a fixed-length view over <paramref name="source"/>.</summary>
    /// <param name="source">The stream to read from, positioned at its start; not disposed.</param>
    /// <param name="length">The number of bytes this stream promises to deliver.</param>
    /// <param name="recover">
    /// Told why a read failed and how many bytes had been delivered, returns the stream to go on with from
    /// there, or <see langword="null"/> to give the source up.
    /// </param>
    /// <param name="onBytesRead">Called with the size of every chunk handed out; may be <see langword="null"/>.</param>
    public FixedLengthReadStream(
        Stream source,
        long length,
        Func<Exception, long, CancellationToken, Task<Stream?>> recover,
        Action<int>? onBytesRead = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentNullException.ThrowIfNull(recover);

        _source = source;
        _length = length;
        _recover = recover;
        _onBytesRead = onBytesRead;
    }

    /// <summary>Whether the source ran out early, so the tail was padded with zeros; not when it was given up.</summary>
    public bool SourcePadded { get; private set; }

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => _source.CanSeek;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => _length;

    /// <inheritdoc />
    public override long Position
    {
        get => _position;
        set => Seek(value, SeekOrigin.Begin);
    }

    /// <inheritdoc />
    /// <remarks>Asking about a failed read means waiting for the answer, and the archive writers never read like this.</remarks>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        ValidateBufferArguments(buffer, offset, count);

        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <inheritdoc />
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int available = Available(buffer.Length);
        if (available == 0)
        {
            return 0;
        }

        Memory<byte> window = buffer[..available];

        int read = 0;

        while (!_sourceEnded)
        {
            try
            {
                read = await _source.ReadAsync(window, cancellationToken).ConfigureAwait(false);
                break;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (await _recover(exception, _position, cancellationToken).ConfigureAwait(false) is Stream next)
                {
                    _source = next;
                }
                else
                {
                    _sourceEnded = true;
                    _sourceAbandoned = true;
                }
            }
        }

        return Accept(window.Span, read);
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        long target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Unknown seek origin."),
        };

        ArgumentOutOfRangeException.ThrowIfNegative(target, nameof(offset));

        _source.Seek(Math.Min(target, _length), SeekOrigin.Begin);
        _position = target;
        _sourceEnded = false;

        return _position;
    }

    /// <inheritdoc />
    public override void Flush()
    {
    }

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private int Available(int requested) => (int)Math.Min(requested, Math.Max(0, _length - _position));

    /// <summary>Turns a source read into what this stream hands out, padding a source that ended early.</summary>
    private int Accept(Span<byte> window, int read)
    {
        if (read == 0)
        {
            // The source is done but the header already promised more: zero-fill the rest so the
            // entry stays exactly the size it claims to be.
            _sourceEnded = true;
            SourcePadded = !_sourceAbandoned;
            window.Clear();
            read = window.Length;
        }

        _position += read;
        _onBytesRead?.Invoke(read);

        return read;
    }
}
