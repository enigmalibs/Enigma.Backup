namespace Enigma.Backup.Core.Restoring;

/// <summary>Why a restore reported a <see cref="RestoreWarning"/>.</summary>
public enum RestoreWarningKind
{
    /// <summary>A file or folder was restored, but could not be given the date the archive records.</summary>
    TimestampNotApplied,

    /// <summary>A file or folder was restored, but could not be given the Unix mode the archive records.</summary>
    ModeNotApplied,
}
