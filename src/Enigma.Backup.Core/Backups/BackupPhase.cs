namespace Enigma.Backup.Core.Backups;

/// <summary>Which part of a run the progress report belongs to.</summary>
public enum BackupPhase
{
    /// <summary>The inputs are being enumerated; the totals are not known yet.</summary>
    Scanning,

    /// <summary>Entries are being written to the archive.</summary>
    Archiving,

    /// <summary>
    /// Every entry is written, and what the system still holds in memory is on its way to the disk. On a slow
    /// drive that can take minutes, and it cannot be interrupted.
    /// </summary>
    Finishing,

    /// <summary>The archive and its sidecar are complete and on the disk.</summary>
    Completed,
}
