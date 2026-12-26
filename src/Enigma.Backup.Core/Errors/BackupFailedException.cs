using System;
using System.IO;

namespace Enigma.Backup.Core.Errors;

/// <summary>
/// Thrown when a backup cannot go on: a file it was in the middle of archiving could not be read any
/// further, or the archive itself could not be written. The message says which, ready to display, and the
/// inner exception is what the file system answered.
/// </summary>
/// <remarks>
/// Neither is a question for the <see cref="IBackupErrorHandler"/>. An entry's header is in the archive
/// before its data, so an entry that fails half-way cannot be skipped; and an archive that cannot be written
/// has nothing to do with the file whose turn it was.
/// </remarks>
public sealed class BackupFailedException : IOException
{
    /// <summary>Creates a failure without an explanation.</summary>
    public BackupFailedException()
        : base("The backup could not go on.")
    {
    }

    /// <summary>Creates a failure with an explicit message.</summary>
    /// <param name="message">What could not be done, ready to display.</param>
    public BackupFailedException(string message)
        : base(message)
    {
    }

    /// <summary>Creates a failure with an explicit message and what caused it.</summary>
    /// <param name="message">What could not be done, ready to display.</param>
    /// <param name="innerException">What the file system answered.</param>
    public BackupFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
