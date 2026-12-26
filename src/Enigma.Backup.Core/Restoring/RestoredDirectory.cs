using System;
using System.IO;

namespace Enigma.Backup.Core.Restoring;

/// <summary>A directory whose metadata is applied once everything inside it has been written.</summary>
internal readonly record struct RestoredDirectory(string Path, DateTimeOffset ModificationTime, UnixFileMode Mode);
