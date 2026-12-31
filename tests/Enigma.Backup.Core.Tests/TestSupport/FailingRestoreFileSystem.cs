using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Restoring;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>The disk, except for the steps a test wants to fail.</summary>
/// <param name="fails">Whether a step on a path fails; asked before each one.</param>
public sealed class FailingRestoreFileSystem(Func<RestoreStep, string, bool> fails) : IRestoreFileSystem
{
    private readonly RestoreFileSystem _disk = new();

    /// <summary>What a failed step says.</summary>
    public const string Message = "The test says no.";

    /// <summary>The steps that failed, in order.</summary>
    public List<RestoreStep> Failures { get; } = [];

    public void CreateDirectory(string path) => Take(RestoreStep.CreateDirectory, path, () => _disk.CreateDirectory(path));

    public Stream CreateFile(string path, bool ownerOnly)
    {
        Stream? file = null;
        Take(RestoreStep.CreateFile, path, () => file = _disk.CreateFile(path, ownerOnly));

        return new FailingStream(file!, () => Take(RestoreStep.Write, path, static () => { }));
    }

    public void Move(string path, string destinationPath) =>
        Take(RestoreStep.Move, destinationPath, () => _disk.Move(path, destinationPath));

    public void Delete(string path) => Take(RestoreStep.Delete, path, () => _disk.Delete(path));

    public void SetModificationTime(FileSystemInfo target, DateTimeOffset modificationTime) =>
        Take(RestoreStep.SetModificationTime, target.FullName, () => _disk.SetModificationTime(target, modificationTime));

    public void SetMode(FileSystemInfo target, UnixFileMode mode) =>
        Take(RestoreStep.SetMode, target.FullName, () => _disk.SetMode(target, mode));

    private void Take(RestoreStep step, string path, Action action)
    {
        if (fails(step, path))
        {
            Failures.Add(step);

            throw new IOException(Message);
        }

        action();
    }

    /// <summary>A file that is asked about before each write, and that half-writes the ones that fail.</summary>
    private sealed class FailingStream(Stream file, Action beforeWrite) : Stream
    {
        public override bool CanRead => false;

        public override bool CanSeek => true;

        public override bool CanWrite => true;

        public override long Length => file.Length;

        public override long Position
        {
            get => file.Position;
            set => file.Position = value;
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            try
            {
                beforeWrite();
            }
            catch (IOException)
            {
                // A disk that fills up takes what still fits.
                await file.WriteAsync(buffer[..(buffer.Length / 2)], cancellationToken);

                throw;
            }

            await file.WriteAsync(buffer, cancellationToken);
        }

        public override ValueTask DisposeAsync() => file.DisposeAsync();

        public override void Flush() => file.Flush();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => file.Seek(offset, origin);

        public override void SetLength(long value) => file.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                file.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
