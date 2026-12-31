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
/// Everything a <see cref="BackupProfile"/> holds, as a page edits it: the inputs, the exclude
/// patterns, the output folder, the compression and whether the archive is encrypted. The Profiles page
/// edits a stored profile with one; the Backup page holds its one-off backup in another.
/// </summary>
/// <remarks>
/// <para>
/// This is the profile's *working copy*. It is filled from a stored profile, edited freely, and read
/// back out with <see cref="ToProfile"/> when something needs one — a save, or a run. Nothing here
/// touches the store, so a profile is only written when the user asks for it.
/// </para>
/// <para>
/// The password is deliberately absent: it is prompted per run and never part of a profile.
/// </para>
/// </remarks>
public sealed class ProfileEditorViewModel : ObservableObject
{
    private readonly IFilePicker _filePicker;
    private readonly IDialogService _dialogs;
    private bool _loading;

    /// <summary>Creates an empty editor.</summary>
    /// <param name="filePicker">Opens the system pickers behind the Add and Browse buttons.</param>
    /// <param name="dialogs">Asks for a pattern input, behind the Add pattern button.</param>
    public ProfileEditorViewModel(IFilePicker filePicker, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(dialogs);

        _filePicker = filePicker;
        _dialogs = dialogs;

        Inputs.CollectionChanged += OnInputsChanged;
        ExcludeGlobs.CollectionChanged += OnExcludesChanged;

        AddFilesCommand = new AsyncRelayCommand(OnAddFilesAsync);
        AddFolderCommand = new AsyncRelayCommand(OnAddFolderAsync);
        AddPatternCommand = new AsyncRelayCommand(OnAddPatternAsync);
        RemoveInputCommand = new RelayCommand(OnRemoveInput, () => SelectedInput is not null);
        ClearInputsCommand = new RelayCommand(OnClearInputs, () => Inputs.Count > 0);
        BrowseOutputCommand = new AsyncRelayCommand(OnBrowseOutputAsync);
        AddExcludeCommand = new RelayCommand(OnAddExclude, () => NewExcludeGlob.Trim().Length > 0);
        RemoveExcludeCommand = new RelayCommand(OnRemoveExclude, () => SelectedExcludeGlob is not null);
    }

    /// <summary>Raised whenever anything in the profile changes, so the window can keep up.</summary>
    public event EventHandler? Changed;

    /// <summary>The files, folders and patterns to back up.</summary>
    public ObservableCollection<InputItem> Inputs { get; } = [];

    /// <summary>The input the list has selected, or <see langword="null"/> when none is.</summary>
    public InputItem? SelectedInput
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                RemoveInputCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>The glob patterns whose matches are left out of the scan.</summary>
    public ObservableCollection<string> ExcludeGlobs { get; } = [];

    /// <summary>The pattern the list has selected, or <see langword="null"/> when none is.</summary>
    public string? SelectedExcludeGlob
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                RemoveExcludeCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>The pattern being typed into the box above the exclude list.</summary>
    public string NewExcludeGlob
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                AddExcludeCommand.NotifyCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>
    /// Whether the exclude patterns are on screen. They are rarely used, so they start hidden — but a
    /// profile that has some opens with them shown.
    /// </summary>
    /// <remarks>
    /// It shows and hides, and nothing else: a hidden pattern still leaves files out, which is why
    /// <see cref="ExcludesDescription"/> counts them. It is not part of the profile, so changing it is not
    /// an edit.
    /// </remarks>
    public bool ShowExcludes
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>
    /// What the exclude card says: what the patterns are for while there is none, and otherwise how many
    /// apply, whether or not they are shown.
    /// </summary>
    public string ExcludesDescription => ExcludeGlobs.Count switch
    {
        0 => "Leave files and folders out of the backup by name, such as *.log.",
        1 => "1 pattern leaves files and folders out of the backup.",
        int count => $"{DisplayFormat.Count(count, "pattern", "patterns")} leave files and folders out of the backup.",
    };

    /// <summary>Where the timestamped archive and its checksum file are written.</summary>
    public string OutputDirectory
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(CanRun));
                MarkChanged();
            }
        }
    } = string.Empty;

    /// <summary>Every compression the app offers.</summary>
    public IReadOnlyList<CompressionOption> CompressionOptions => CompressionOption.All;

    /// <summary>The compression the drop-down has selected.</summary>
    public CompressionOption SelectedCompression
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? CompressionOption.All[0]))
            {
                OnPropertyChanged(nameof(CanEncrypt));
                OnPropertyChanged(nameof(EncryptDescription));

                // A format that cannot be encrypted turns the toggle off rather than leaving a promise
                // the run would have to refuse. Switching back does not restore it: off is the honest
                // default after a format that forbade it.
                if (!CanEncrypt)
                {
                    Encrypt = false;
                }

                MarkChanged();
            }
        }
    } = CompressionOption.All[0];

    /// <summary>Whether the archive is encrypted, with a password prompted at the start of every run.</summary>
    public bool Encrypt
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                MarkChanged();
            }
        }
    }

    /// <summary>
    /// Whether the selected format can be encrypted at all. Zip cannot: <c>System.IO.Compression</c>
    /// has no encryption, and every way of adding one would either stop a file manager opening the
    /// archive or offer security it does not have.
    /// </summary>
    public bool CanEncrypt => SelectedCompression.Value != CompressionAlgorithm.Zip;

    /// <summary>
    /// What the encryption card says. This is where a disabled toggle explains itself — a control that
    /// cannot be clicked and does not say why reads as a bug.
    /// </summary>
    public string EncryptDescription => CanEncrypt
        ? "Asked for at the start of every run, and never stored."
        : "A zip archive cannot be encrypted. Choose Zstandard or Gzip to protect one with a password.";

    /// <summary>Whether the profile has been edited since it was loaded or last saved.</summary>
    public bool IsDirty
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>
    /// Whether there is enough here to run: something to back up, and somewhere to put it. This is
    /// what disables the Backup button.
    /// </summary>
    public bool CanRun => Inputs.Count > 0 && OutputDirectory.Trim().Length > 0;

    /// <summary>Adds any number of chosen files to the inputs.</summary>
    public AsyncRelayCommand AddFilesCommand { get; }

    /// <summary>Adds a chosen folder to the inputs.</summary>
    public AsyncRelayCommand AddFolderCommand { get; }

    /// <summary>
    /// Asks for a pattern input — a folder and the glob matched inside it — and adds it, unless the inputs
    /// already have that pair.
    /// </summary>
    public AsyncRelayCommand AddPatternCommand { get; }

    /// <summary>Removes the selected input.</summary>
    public RelayCommand RemoveInputCommand { get; }

    /// <summary>Removes every input.</summary>
    public RelayCommand ClearInputsCommand { get; }

    /// <summary>Chooses the output folder.</summary>
    public AsyncRelayCommand BrowseOutputCommand { get; }

    /// <summary>Adds the typed pattern to the exclude list.</summary>
    public RelayCommand AddExcludeCommand { get; }

    /// <summary>Removes the selected exclude pattern.</summary>
    public RelayCommand RemoveExcludeCommand { get; }

    /// <summary>Fills the editor from a stored profile, leaving it clean.</summary>
    /// <param name="profile">The profile to show.</param>
    public void LoadFrom(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        _loading = true;
        try
        {
            // Paths first, then patterns: the profile keeps the two in separate lists, so that is the
            // order a saved profile comes back in.
            Inputs.Clear();
            foreach (string input in profile.Inputs)
            {
                Inputs.Add(InputItem.ForPath(input));
            }

            foreach (PatternInput patternInput in profile.PatternInputs)
            {
                Inputs.Add(InputItem.ForPattern(patternInput.BaseDirectory, patternInput.Pattern));
            }

            ExcludeGlobs.Clear();
            foreach (string glob in profile.ExcludeGlobs)
            {
                ExcludeGlobs.Add(glob);
            }

            // What leaves files out of a backup is never hidden from somebody opening the profile.
            ShowExcludes = ExcludeGlobs.Count > 0;

            SelectedInput = null;
            SelectedExcludeGlob = null;
            NewExcludeGlob = string.Empty;
            OutputDirectory = profile.OutputDirectory;
            SelectedCompression = CompressionOption.For(profile.Compression);
            Encrypt = profile.Encrypt;
        }
        finally
        {
            _loading = false;
        }

        IsDirty = false;
        RefreshCommands();
        OnPropertyChanged(nameof(CanRun));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Empties the editor, as "New profile" does.</summary>
    public void Reset() => LoadFrom(new BackupProfile());

    /// <summary>Reads the editor back out as a profile.</summary>
    /// <param name="name">The name to give it; it becomes the prefix of every archive it produces.</param>
    /// <returns>A profile carrying exactly what the editor shows.</returns>
    public BackupProfile ToProfile(string name) =>
        new()
        {
            Name = name,
            Inputs = [.. Inputs.Where(static input => !input.IsPattern).Select(static input => input.Path)],
            PatternInputs =
            [
                .. Inputs
                    .Select(static input => input.Pattern is { } pattern ? new PatternInput(input.Path, pattern) : null)
                    .OfType<PatternInput>(),
            ],
            OutputDirectory = OutputDirectory.Trim(),
            Compression = SelectedCompression.Value,
            Encrypt = Encrypt,
            ExcludeGlobs = [.. ExcludeGlobs],
        };

    /// <summary>Records that what the editor holds has just been saved.</summary>
    public void MarkClean() => IsDirty = false;

    /// <summary>
    /// Adds paths to the inputs, ignoring any the profile already lists — this is what both the
    /// pickers and dropping files onto the window go through.
    /// </summary>
    /// <param name="paths">The paths to add.</param>
    /// <returns>How many were actually added.</returns>
    public int AddInputs(IEnumerable<string> paths)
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
            if (Inputs.Any(existing => !existing.IsPattern && string.Equals(existing.Path, normalized, PathUtilities.Comparison)))
            {
                continue;
            }

            Inputs.Add(InputItem.ForPath(normalized));
            added++;
        }

        return added;
    }

    /// <summary>
    /// Adds a pattern to the inputs, ignoring one the profile already lists — this is what the "Add
    /// pattern…" prompt goes through.
    /// </summary>
    /// <param name="baseDirectory">The folder the pattern applies to.</param>
    /// <param name="pattern">The glob matched inside it.</param>
    /// <returns><see langword="true"/> when it was actually added.</returns>
    public bool AddPatternInput(string baseDirectory, string pattern)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory) || string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        string folder = Normalize(baseDirectory);

        // Stored with '/' separators, which is the form a profile keeps and the matcher reads.
        string glob = pattern.Trim().Replace('\\', '/');

        // The pattern compares the way the matcher does, which on this platform is the way paths do.
        if (Inputs.Any(existing => existing.IsPattern
            && string.Equals(existing.Path, folder, PathUtilities.Comparison)
            && string.Equals(existing.Pattern, glob, PathUtilities.Comparison)))
        {
            return false;
        }

        Inputs.Add(InputItem.ForPattern(folder, glob));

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

        AddInputs(files);
    }

    private async Task OnAddFolderAsync()
    {
        if (await _filePicker.PickFolderAsync("Add a folder to back up") is string folder)
        {
            AddInputs([folder]);
        }
    }

    private async Task OnAddPatternAsync()
    {
        if (await _dialogs.RequestPatternInputAsync() is PatternInput patternInput)
        {
            AddPatternInput(patternInput.BaseDirectory, patternInput.Pattern);
        }
    }

    private async Task OnBrowseOutputAsync()
    {
        string? startAt = OutputDirectory.Trim().Length > 0 ? OutputDirectory : null;

        if (await _filePicker.PickFolderAsync("Choose where backups are written", startAt) is string folder)
        {
            OutputDirectory = folder;
        }
    }

    private void OnRemoveInput()
    {
        if (SelectedInput is InputItem input)
        {
            Inputs.Remove(input);
            SelectedInput = null;
        }
    }

    private void OnClearInputs()
    {
        Inputs.Clear();
        SelectedInput = null;
    }

    private void OnAddExclude()
    {
        string pattern = NewExcludeGlob.Trim();
        if (pattern.Length == 0 || ExcludeGlobs.Contains(pattern, StringComparer.Ordinal))
        {
            NewExcludeGlob = string.Empty;

            return;
        }

        ExcludeGlobs.Add(pattern);
        NewExcludeGlob = string.Empty;
    }

    private void OnRemoveExclude()
    {
        if (SelectedExcludeGlob is string pattern)
        {
            ExcludeGlobs.Remove(pattern);
            SelectedExcludeGlob = null;
        }
    }

    private void OnInputsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ClearInputsCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanRun));
        MarkChanged();
    }

    private void OnExcludesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ExcludesDescription));
        MarkChanged();
    }

    private void RefreshCommands()
    {
        RemoveInputCommand.NotifyCanExecuteChanged();
        ClearInputsCommand.NotifyCanExecuteChanged();
        AddExcludeCommand.NotifyCanExecuteChanged();
        RemoveExcludeCommand.NotifyCanExecuteChanged();
    }

    private void MarkChanged()
    {
        if (_loading)
        {
            return;
        }

        IsDirty = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
