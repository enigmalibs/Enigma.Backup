using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Scanning;
using Enigma.Backup.Desktop.Services;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The files, folders and patterns of one <see cref="ProfileEditorViewModel"/>: the list, and the buttons that
/// add to it and take from it.
/// </summary>
/// <remarks>It belongs to one editor, and knows nothing of it: what it holds has changed when <see cref="Changed"/> says so.</remarks>
public sealed class InputsEditorViewModel : ObservableObject
{
    private readonly IFilePicker _filePicker;
    private readonly IDialogService _dialogs;

    /// <summary>Creates an empty list.</summary>
    /// <param name="filePicker">Opens the system pickers behind the Add buttons.</param>
    /// <param name="dialogs">Asks for a pattern input, behind the Add pattern button.</param>
    public InputsEditorViewModel(IFilePicker filePicker, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(dialogs);

        _filePicker = filePicker;
        _dialogs = dialogs;

        Items.CollectionChanged += OnItemsChanged;

        AddFilesCommand = new AsyncRelayCommand(OnAddFilesAsync);
        AddFolderCommand = new AsyncRelayCommand(OnAddFolderAsync);
        AddPatternCommand = new AsyncRelayCommand(OnAddPatternAsync);
        RemoveCommand = new RelayCommand(OnRemove, () => SelectedItem is not null);
        ClearCommand = new RelayCommand(OnClear, () => Items.Count > 0);
    }

    /// <summary>Raised whenever the list changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The files, folders and patterns to back up.</summary>
    public ObservableCollection<InputItem> Items { get; } = [];

    /// <summary>The input the list has selected, or <see langword="null"/> when none is.</summary>
    public InputItem? SelectedItem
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

    /// <summary>The files and folders in the list, in order.</summary>
    public IEnumerable<string> Paths => Items.Where(static input => !input.IsPattern).Select(static input => input.Path);

    /// <summary>The patterns in the list, in order.</summary>
    public IEnumerable<PatternInput> Patterns => Items
        .Select(static input => input.Pattern is { } pattern ? new PatternInput(input.Path, pattern) : null)
        .OfType<PatternInput>();

    /// <summary>Adds any number of chosen files.</summary>
    public AsyncRelayCommand AddFilesCommand { get; }

    /// <summary>Adds a chosen folder.</summary>
    public AsyncRelayCommand AddFolderCommand { get; }

    /// <summary>
    /// Asks for a pattern input — a folder and the glob matched inside it — and adds it, unless the list
    /// already has that pair.
    /// </summary>
    public AsyncRelayCommand AddPatternCommand { get; }

    /// <summary>Removes the selected input.</summary>
    public RelayCommand RemoveCommand { get; }

    /// <summary>Removes every input.</summary>
    public RelayCommand ClearCommand { get; }

    /// <summary>Fills the list from a stored profile.</summary>
    /// <param name="profile">The profile to show.</param>
    /// <remarks>
    /// Paths first, then patterns: the profile keeps the two in separate lists, so that is the order a saved
    /// profile comes back in.
    /// </remarks>
    public void LoadFrom(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Items.Clear();
        foreach (string input in profile.Inputs)
        {
            Items.Add(InputItem.ForPath(input));
        }

        foreach (PatternInput patternInput in profile.PatternInputs)
        {
            Items.Add(InputItem.ForPattern(patternInput.BaseDirectory, patternInput.Pattern));
        }

        SelectedItem = null;
    }

    /// <summary>
    /// Adds paths, ignoring any the list already has — this is what both the pickers and dropping files onto
    /// the window go through.
    /// </summary>
    /// <param name="paths">The paths to add.</param>
    /// <returns>How many were actually added.</returns>
    public int AddPaths(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        int added = 0;
        foreach (string path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            string normalized = Normalize(path);

            // Only against the other *paths*: a folder listed as a pattern's base and the same folder
            // listed outright say different things, so neither hides the other.
            if (Items.Any(existing => !existing.IsPattern && string.Equals(existing.Path, normalized, PathUtilities.Comparison)))
            {
                continue;
            }

            Items.Add(InputItem.ForPath(normalized));
            added++;
        }

        return added;
    }

    /// <summary>
    /// Adds a pattern, ignoring one the list already has — this is what the "Add pattern…" prompt goes through.
    /// </summary>
    /// <param name="baseDirectory">The folder the pattern applies to.</param>
    /// <param name="pattern">The glob matched inside it.</param>
    /// <returns><see langword="true"/> when it was actually added.</returns>
    public bool AddPattern(string baseDirectory, string pattern)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory) || string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        string folder = Normalize(baseDirectory);

        // Stored with '/' separators, which is the form a profile keeps and the matcher reads.
        string glob = pattern.Trim().Replace('\\', '/');

        // The pattern compares the way the matcher does, which on this platform is the way paths do.
        if (Items.Any(existing => existing.IsPattern
            && string.Equals(existing.Path, folder, PathUtilities.Comparison)
            && string.Equals(existing.Pattern, glob, PathUtilities.Comparison)))
        {
            return false;
        }

        Items.Add(InputItem.ForPattern(folder, glob));

        return true;
    }

    /// <summary>Drops a trailing separator, so "C:\Docs\" and "C:\Docs" are not listed twice.</summary>
    private static string Normalize(string path)
    {
        string trimmed = path.Trim();

        // A root such as "/" or "C:\" is all separator; trimming it would leave nothing.
        string shortened = Path.TrimEndingDirectorySeparator(trimmed);

        return shortened.Length > 0 ? shortened : trimmed;
    }

    private async Task OnAddFilesAsync()
    {
        IReadOnlyList<string> files = await _filePicker.PickInputFilesAsync();

        AddPaths(files);
    }

    private async Task OnAddFolderAsync()
    {
        if (await _filePicker.PickFolderAsync("Add a folder to back up") is string folder)
        {
            AddPaths([folder]);
        }
    }

    private async Task OnAddPatternAsync()
    {
        if (await _dialogs.RequestPatternInputAsync() is PatternInput patternInput)
        {
            AddPattern(patternInput.BaseDirectory, patternInput.Pattern);
        }
    }

    private void OnRemove()
    {
        if (SelectedItem is InputItem input)
        {
            Items.Remove(input);
            SelectedItem = null;
        }
    }

    private void OnClear()
    {
        Items.Clear();
        SelectedItem = null;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ClearCommand.NotifyCanExecuteChanged();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
