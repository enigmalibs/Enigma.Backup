using System.IO;

namespace Enigma.Backup.Core;

/// <summary>
/// Says when a file is too large to be one of the small ones that are read in a single piece.
/// </summary>
public static class FileInfoExtensions
{
    /// <summary>
    /// The largest file read whole. A profile, a checksum file and the settings take a few hundred bytes,
    /// so one over this is some other file.
    /// </summary>
    public const long MaximumWholeReadLength = 1024 * 1024;

    extension(FileInfo file)
    {
        /// <summary>Whether the file is over <see cref="MaximumWholeReadLength"/>, and must not be read whole.</summary>
        /// <exception cref="IOException">The file is not there, or its length could not be read.</exception>
        public bool IsTooLargeToReadWhole
        {
            get
            {
                // A symbolic link gives its own length, which is that of a path.
                FileInfo target = file.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? file;

                return target.Length > MaximumWholeReadLength;
            }
        }
    }
}
