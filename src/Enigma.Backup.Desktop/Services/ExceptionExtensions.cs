using System;
using System.IO;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;

namespace Enigma.Backup.Desktop.Services;

/// <summary>Says a failure in words meant for whoever is using the app.</summary>
public static class ExceptionExtensions
{
    extension(Exception exception)
    {
        /// <summary>
        /// The sentence to show for this failure: its own when Core worded it to be read, and one of the
        /// app's for anything the runtime threw.
        /// </summary>
        /// <remarks>
        /// The runtime writes for developers, and in the system's language rather than the app's. What it
        /// said is for the log, so whoever shows this also logs the exception.
        /// </remarks>
        public string UserMessage => exception switch
        {
            BackupFailedException
                or BackupAbortedException
                or ArchiveFormatException
                or EncryptedArchiveException
                or ProfileFormatException
                or ProfileAlreadyExistsException
                or ProfileNotFoundException => exception.Message,
            FileNotFoundException { FileName: { Length: > 0 } file } => $"'{file}' does not exist.",
            FileNotFoundException or DirectoryNotFoundException => "The file or folder does not exist.",
            UnauthorizedAccessException => "Access to the file or folder was denied.",
            IOException when IsDiskFull(exception) => "There is no space left on the disk.",
            IOException => "The disk or folder could not be accessed. The log has the details.",
            _ => "Something unexpected happened. The log has the details.",
        };
    }

    // .NET has no exception of its own for a full disk: ENOSPC as it is on Linux and macOS, and Windows'
    // ERROR_DISK_FULL and ERROR_HANDLE_DISK_FULL.
    private static bool IsDiskFull(Exception exception) =>
        exception.HResult is 28 or unchecked((int)0x80070070) or unchecked((int)0x80070027);
}
