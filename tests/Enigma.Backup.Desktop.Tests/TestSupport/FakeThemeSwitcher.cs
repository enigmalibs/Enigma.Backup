using System;
using System.Collections.Generic;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Settings;

namespace Enigma.Backup.Desktop.Tests.TestSupport;

/// <summary>An <see cref="IThemeSwitcher"/> that records what it was asked to paint the app in.</summary>
/// <remarks>It paints as the real one does: a system theme is whatever <see cref="SystemIsDark"/> says.</remarks>
internal sealed class FakeThemeSwitcher : IThemeSwitcher
{
    /// <summary>Every theme that was applied, in order.</summary>
    public List<AppTheme> Applied { get; } = [];

    /// <inheritdoc />
    public event EventHandler? IsDarkChanged;

    /// <summary>Whether the operating system asks for the dark variant. Changing it is its user doing so.</summary>
    public bool SystemIsDark
    {
        get;
        set
        {
            field = value;
            IsDarkChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public bool IsDark => Applied.Count == 0 || Applied[^1] == AppTheme.System ? SystemIsDark : Applied[^1] == AppTheme.Dark;

    /// <inheritdoc />
    public void Apply(AppTheme theme)
    {
        Applied.Add(theme);
        IsDarkChanged?.Invoke(this, EventArgs.Empty);
    }
}
