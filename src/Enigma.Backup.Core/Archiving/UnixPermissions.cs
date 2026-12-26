using System;
using System.IO;

namespace Enigma.Backup.Core.Archiving;

/// <summary>
/// Reads and applies Unix file modes, so the executable bit on a script survives a backup and a
/// restore on Linux.
/// </summary>
/// <remarks>
/// Windows has no equivalent, so there the mode is neither read nor applied: an archive made on
/// Windows carries tar's defaults, and an archive made on Linux restores on Windows with its modes
/// ignored rather than mangled. A mode is a nicety, and never worth failing an entry over: both members
/// let the file system's refusal out so that the caller, who has somewhere to say it, can warn about it.
/// </remarks>
internal static class UnixPermissions
{
    /// <summary>The mode of an existing file or directory, or <see langword="null"/> on Windows.</summary>
    /// <param name="path">The path to read.</param>
    /// <exception cref="IOException">The mode could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The mode may not be read.</exception>
    public static UnixFileMode? Read(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return null;
        }

        return File.GetUnixFileMode(path);
    }

    /// <summary>Applies a mode read out of an archive, where the platform supports it.</summary>
    /// <param name="path">The restored file or directory.</param>
    /// <param name="mode">The mode recorded in the archive entry.</param>
    /// <exception cref="IOException">The mode could not be applied.</exception>
    /// <exception cref="UnauthorizedAccessException">The file system does not accept the mode.</exception>
    public static void Apply(string path, UnixFileMode mode)
    {
        if (OperatingSystem.IsWindows() || mode == UnixFileMode.None)
        {
            return;
        }

        File.SetUnixFileMode(path, mode);
    }
}
