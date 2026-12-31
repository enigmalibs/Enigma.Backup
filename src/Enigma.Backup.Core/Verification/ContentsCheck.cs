using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Verification;

/// <summary>
/// Reads every byte of every entry of an archive, as a restore would, and writes nothing.
/// </summary>
internal sealed class ContentsCheck : IArchiveVisitor
{
    private readonly byte[] _buffer = new byte[128 * 1024];
    private readonly Action? _onRead;

    /// <summary>Creates a check of one archive.</summary>
    /// <param name="onRead">Called after every block; may be <see langword="null"/>.</param>
    public ContentsCheck(Action? onRead) => _onRead = onRead;

    /// <summary>How many files were read to their end.</summary>
    public int FileCount { get; private set; }

    /// <summary>How many folders the archive lists.</summary>
    public int DirectoryCount { get; private set; }

    /// <summary>The entries a restore on this system would not write.</summary>
    public List<SkippedEntry> LeftOut { get; } = [];

    /// <summary>Any folder will do, there or not: names are only resolved in it, by this system's rules.</summary>
    public string Root { get; } = OperatingSystem.IsWindows() ? @"C:\archive" : "/archive";

    /// <inheritdoc />
    public bool IsStopped => false;

    /// <inheritdoc />
    public Task VisitDirectoryAsync(ArchivedEntry entry, string path, CancellationToken cancellationToken)
    {
        DirectoryCount++;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task VisitFileAsync(ArchivedEntry entry, Stream? data, string path, CancellationToken cancellationToken)
    {
        long length = 0;

        if (data is not null)
        {
            int read;
            while ((read = await data.ReadAsync(_buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                length += read;
                _onRead?.Invoke();
            }

            entry.EnsureComplete(length);
        }

        FileCount++;
    }

    /// <inheritdoc />
    public void LeaveOut(SkippedEntry entry) => LeftOut.Add(entry);
}
