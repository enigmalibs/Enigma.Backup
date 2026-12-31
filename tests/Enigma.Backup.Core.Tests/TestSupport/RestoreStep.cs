namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>What a restore asks of the disk; see <see cref="FailingRestoreFileSystem"/>.</summary>
public enum RestoreStep
{
    CreateDirectory,
    CreateFile,
    Write,
    Move,
    Delete,
    SetModificationTime,
    SetMode,
}
