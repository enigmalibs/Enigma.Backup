using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Core.Profiles;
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
    private bool _loading;

    /// <summary>Creates an empty editor.</summary>
    /// <param name="filePicker">Opens the system pickers behind the Add and Browse buttons.</param>
    /// <param name="dialogs">Asks for a pattern input, behind the Add pattern button.</param>
    public ProfileEditorViewModel(IFilePicker filePicker, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(dialogs);

        _filePicker = filePicker;

        Inputs = new InputsEditorViewModel(filePicker, dialogs);
        Inputs.Changed += OnInputsChanged;
        Excludes.Changed += (_, _) => MarkChanged();

        BrowseOutputCommand = new AsyncRelayCommand(OnBrowseOutputAsync);
    }

    /// <summary>Raised whenever anything in the profile changes, so the window can keep up.</summary>
    public event EventHandler? Changed;

    /// <summary>The files, folders and patterns to back up.</summary>
    public InputsEditorViewModel Inputs { get; }

    /// <summary>The glob patterns whose matches are left out of the scan.</summary>
    public ExcludesEditorViewModel Excludes { get; } = new();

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
    public bool CanRun => Inputs.Items.Count > 0 && OutputDirectory.Trim().Length > 0;

    /// <summary>Chooses the output folder.</summary>
    public AsyncRelayCommand BrowseOutputCommand { get; }

    /// <summary>Fills the editor from a stored profile, leaving it clean.</summary>
    /// <param name="profile">The profile to show.</param>
    public void LoadFrom(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        _loading = true;
        try
        {
            Inputs.LoadFrom(profile);
            Excludes.LoadFrom(profile);
            OutputDirectory = profile.OutputDirectory;
            SelectedCompression = CompressionOption.For(profile.Compression);
            Encrypt = profile.Encrypt;
        }
        finally
        {
            _loading = false;
        }

        IsDirty = false;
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
            Inputs = [.. Inputs.Paths],
            PatternInputs = [.. Inputs.Patterns],
            OutputDirectory = OutputDirectory.Trim(),
            Compression = SelectedCompression.Value,
            Encrypt = Encrypt,
            ExcludeGlobs = [.. Excludes.Globs],
        };

    /// <summary>Records that what the editor holds has just been saved.</summary>
    public void MarkClean() => IsDirty = false;

    private async Task OnBrowseOutputAsync()
    {
        string? startAt = OutputDirectory.Trim().Length > 0 ? OutputDirectory : null;

        if (await _filePicker.PickFolderAsync("Choose where backups are written", startAt) is string folder)
        {
            OutputDirectory = folder;
        }
    }

    private void OnInputsChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(CanRun));
        MarkChanged();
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
