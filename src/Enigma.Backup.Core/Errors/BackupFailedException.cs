using System;
using System.IO;

namespace Enigma.Backup.Core.Errors;

/// <summary>
/// Thrown when a backup cannot go on because the archive itself, or its folder, could not be written. The
/// message says which, ready to display, and the inner exception is what the file system answered.
/// </summary>
/// <remarks>
/// This is no question for the <see cref="IBackupErrorHandler"/>: leaving out the file whose turn it was would
/// not help. A file that cannot be read, not even to its end, is one.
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
