using System;

namespace Enigma.Backup.Core.Errors;

/// <summary>
/// Lets whatever ended a run say that the unfinished file it was writing is still there.
/// </summary>
/// <remarks>
/// A backup or a restore that ends early deletes the file it had not finished. When that fails too, the
/// first failure stays the one that is thrown — a cancellation is still a cancellation — and carries the
/// path along, so nobody is told the file is gone when it is not.
/// </remarks>
public static class LeftoverFileExtensions
{
    private const string Key = "Enigma.Backup.LeftoverFile";

    extension(Exception exception)
    {
        /// <summary>
        /// The unfinished file that could not be deleted, or <see langword="null"/> when nothing was left
        /// behind.
        /// </summary>
        public string? LeftoverFile
        {
            get => exception.Data[Key] as string;
            set => exception.Data[Key] = value;
        }
    }
}
