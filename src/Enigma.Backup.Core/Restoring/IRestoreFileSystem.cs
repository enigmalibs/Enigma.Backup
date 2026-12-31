using System;
using System.IO;

namespace Enigma.Backup.Core.Restoring;

/// <summary>Every change a restore makes to the disk.</summary>
/// <remarks>
/// <para>
/// This is what lets a test make any one of them fail: a full disk, a folder that lets nothing be deleted, or a
/// drive that takes no dates are hard to arrange with real files, and not at all on every system.
/// </para>
/// <para>
/// Each method throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when it cannot do
/// what it is for. The restore decides what that means.
/// </para>
/// </remarks>
public interface IRestoreFileSystem
{
    /// <summary>Creates a folder and those above it, unless they are there already.</summary>
    /// <param name="path">The folder.</param>
    void CreateDirectory(string path);

    /// <summary>Creates a file that is not there yet.</summary>
    /// <param name="path">The file.</param>
    /// <param name="ownerOnly">Whether nobody else may read it, where the system can say so.</param>
    /// <returns>A stream that writes at whatever position it is given, and keeps nothing back.</returns>
    Stream CreateFile(string path, bool ownerOnly);

    /// <summary>Gives a finished file its real name, in place of the file that may have it now.</summary>
    /// <param name="path">The file.</param>
    /// <param name="destinationPath">Its real name, in the same folder.</param>
    void Move(string path, string destinationPath);

    /// <summary>Deletes a file, or does nothing when there is none.</summary>
    /// <param name="path">The file.</param>
    void Delete(string path);

    /// <summary>Sets when a file or folder was last changed.</summary>
    /// <param name="target">The file or folder.</param>
    /// <param name="modificationTime">The date.</param>
    void SetModificationTime(FileSystemInfo target, DateTimeOffset modificationTime);

    /// <summary>Sets the Unix mode of a file or folder, where the system has one.</summary>
    /// <param name="target">The file or folder.</param>
    /// <param name="mode">The mode; <see cref="UnixFileMode.None"/> means that none is known, and changes nothing.</param>
    void SetMode(FileSystemInfo target, UnixFileMode mode);
}
