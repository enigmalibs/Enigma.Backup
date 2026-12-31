using System;
using System.IO;
using Enigma.Backup.Core.Archiving;

namespace Enigma.Backup.Core.Restoring;

/// <summary>The disk itself.</summary>
public sealed class RestoreFileSystem : IRestoreFileSystem
{
    /// <inheritdoc />
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    /// <inheritdoc />
    public Stream CreateFile(string path, bool ownerOnly)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,

            // Whole blocks are written, each at its own place in the file, so there is nothing to buffer.
            BufferSize = 0,
        };

        if (ownerOnly && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(path, options);
    }

    /// <inheritdoc />
    public void Move(string path, string destinationPath) => File.Move(path, destinationPath, overwrite: true);

    /// <inheritdoc />
    public void Delete(string path) => File.Delete(path);

    /// <inheritdoc />
    public void SetModificationTime(FileSystemInfo target, DateTimeOffset modificationTime)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.LastWriteTimeUtc = modificationTime.UtcDateTime;
    }

    /// <inheritdoc />
    public void SetMode(FileSystemInfo target, UnixFileMode mode)
    {
        ArgumentNullException.ThrowIfNull(target);

        UnixPermissions.Apply(target.FullName, mode);
    }
}
