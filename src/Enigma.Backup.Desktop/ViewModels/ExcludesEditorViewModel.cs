using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Core.Profiles;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The exclude patterns of one <see cref="ProfileEditorViewModel"/>: the list, the box a pattern is typed into,
/// and the switch that shows them.
/// </summary>
/// <remarks>It belongs to one editor, and knows nothing of it: what it holds has changed when <see cref="Changed"/> says so.</remarks>
public sealed class ExcludesEditorViewModel : ObservableObject
{
    /// <summary>Creates an empty list, hidden.</summary>
    public ExcludesEditorViewModel()
    {
        Globs.CollectionChanged += OnGlobsChanged;

        AddCommand = new RelayCommand(OnAdd, () => NewGlob.Trim().Length > 0);
        RemoveCommand = new RelayCommand(OnRemove, () => SelectedGlob is not null);
    }

    /// <summary>Raised whenever the list changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The glob patterns whose matches are left out of the scan.</summary>
    public ObservableCollection<string> Globs { get; } = [];

    /// <summary>The pattern the list has selected, or <see langword="null"/> when none is.</summary>
    public string? SelectedGlob
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                RemoveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>The pattern being typed into the box above the list.</summary>
    public string NewGlob
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                AddCommand.NotifyCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>
    /// Whether the patterns are on screen. They are rarely used, so they start hidden — but a profile that has
    /// some opens with them shown.
    /// </summary>
    /// <remarks>
    /// It shows and hides, and nothing else: a hidden pattern still leaves files out, which is why
    /// <see cref="Description"/> counts them. It is not part of the profile, so changing it is not an edit.
    /// </remarks>
    public bool IsShown
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>
    /// What the card says: what the patterns are for while there is none, and otherwise how many apply, whether
    /// or not they are shown.
    /// </summary>
    public string Description => Globs.Count switch
    {
        0 => "Leave files and folders out of the backup by name, such as *.log.",
        1 => "1 pattern leaves files and folders out of the backup.",
        int count => $"{DisplayFormat.Count(count, "pattern", "patterns")} leave files and folders out of the backup.",
    };

    /// <summary>Adds the typed pattern to the list.</summary>
    public RelayCommand AddCommand { get; }

    /// <summary>Removes the selected pattern.</summary>
    public RelayCommand RemoveCommand { get; }

    /// <summary>Fills the list from a stored profile.</summary>
    /// <param name="profile">The profile to show.</param>
    public void LoadFrom(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Globs.Clear();
        foreach (string glob in profile.ExcludeGlobs)
        {
            Globs.Add(glob);
        }

        // What leaves files out of a backup is never hidden from somebody opening the profile.
        IsShown = Globs.Count > 0;
        SelectedGlob = null;
        NewGlob = string.Empty;
    }

    private void OnAdd()
    {
        string pattern = NewGlob.Trim();
        if (pattern.Length > 0 && !Globs.Contains(pattern, StringComparer.Ordinal))
        {
            Globs.Add(pattern);
        }

        NewGlob = string.Empty;
    }

    private void OnRemove()
    {
        if (SelectedGlob is string pattern)
        {
            Globs.Remove(pattern);
            SelectedGlob = null;
        }
    }

    private void OnGlobsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Description));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
