using System;
using System.IO;

namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// One entry of an archive, in the terms a restore needs, whichever format it was read out of.
/// </summary>
/// <param name="Name">The entry's name exactly as the archive records it.</param>
/// <param name="Length">The entry's size in bytes.</param>
/// <param name="ModificationTime">The timestamp to stamp the restored file or directory with.</param>
/// <param name="Mode">
/// The Unix mode to apply, or <see cref="UnixFileMode.None"/> when the format carries none — which
/// is every zip.
/// </param>
internal readonly record struct ArchivedEntry(string Name, long Length, DateTimeOffset ModificationTime, UnixFileMode Mode);
