namespace Enigma.Backup.Core.Restoring;

/// <summary>
/// Something a restore could not carry over. Unlike a skip, the contents are on disk — what is missing is
/// what the archive records about them.
/// </summary>
/// <remarks>
/// One warning stands for every file and folder with the same problem. A destination that cannot store a
/// mode, such as a FAT drive, refuses it for all of them, and a line for each would bury everything else.
/// </remarks>
/// <param name="Kind">What could not be carried over.</param>
/// <param name="Path">The first file or folder it concerns.</param>
/// <param name="Count">How many files and folders it concerns.</param>
/// <param name="Message">A ready-to-display explanation.</param>
public sealed record RestoreWarning(RestoreWarningKind Kind, string Path, int Count, string Message);
