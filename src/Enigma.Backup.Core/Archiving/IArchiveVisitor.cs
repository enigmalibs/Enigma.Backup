using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Errors;

namespace Enigma.Backup.Core.Archiving;

/// <summary>
/// What is done with each entry of an archive as <see cref="ArchiveReader"/> comes to it: written to disk by a
/// restore, read and forgotten by a check.
/// </summary>
internal interface IArchiveVisitor
{
    /// <summary>The folder entry names are resolved in. It need not exist.</summary>
    string Root { get; }

    /// <summary>Whether the rest of the archive is not wanted any more; asked after every entry.</summary>
    bool IsStopped { get; }

    /// <summary>Takes a folder.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="path">Where its name leads, inside <see cref="Root"/>.</param>
    /// <param name="cancellationToken">Stops it.</param>
    Task VisitDirectoryAsync(ArchivedEntry entry, string path, CancellationToken cancellationToken);

    /// <summary>Takes a file. Its contents can be read during this call only.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="data">Its contents, or <see langword="null"/> when it is empty.</param>
    /// <param name="path">Where its name leads, inside <see cref="Root"/>.</param>
    /// <param name="cancellationToken">Stops it.</param>
    Task VisitFileAsync(ArchivedEntry entry, Stream? data, string path, CancellationToken cancellationToken);

    /// <summary>Takes note of an entry that no restore on this system would write.</summary>
    /// <param name="entry">The entry, and why.</param>
    void LeaveOut(SkippedEntry entry);
}
