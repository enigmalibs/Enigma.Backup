using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The dialog a profile is made, changed or copied in: its name, checked as it is typed, and everything the
/// profile holds.
/// </summary>
/// <remarks>
/// <para>
/// It is finished in one of two ways: the profile was saved, or its changes were discarded. Whatever else
/// closes the dialog leaves it unfinished, and <see cref="MayClose"/> then says that it has to stay: a save
/// the store refused, or a stray Escape, must not cost what was typed.
/// </para>
/// <para>
/// A profile's name is its file name, so the rules are the core's (<see cref="ProfileName.IsValid(string?)"/>).
/// Surrounding spaces are trimmed rather than refused — typing one is a slip, not an intent.
/// </para>
/// </remarks>
public sealed class ProfileFormViewModel : DialogViewModel
{
    private readonly string _initialName;
    private readonly HashSet<string> _takenNames;
    private readonly IDialogService _dialogs;
    private readonly Func<BackupProfile, Task<bool>> _save;
    private bool _discarded;

    /// <summary>Creates the form.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="initialName">The name it starts with; may be empty.</param>
    /// <param name="takenNames">The names it refuses: those of the other profiles.</param>
    /// <param name="editor">What the profile holds, as it is before any change.</param>
    /// <param name="dialogs">Asks before changes are discarded.</param>
    /// <param name="save">Writes the profile, says so when that fails, and returns whether it was written.</param>
    public ProfileFormViewModel(
        string title,
        string initialName,
        IEnumerable<string> takenNames,
        ProfileEditorViewModel editor,
        IDialogService dialogs,
        Func<BackupProfile, Task<bool>> save)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(initialName);
        ArgumentNullException.ThrowIfNull(takenNames);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(save);

        Title = title;
        Editor = editor;
        _initialName = initialName;
        _takenNames = new HashSet<string>(takenNames, StringComparer.OrdinalIgnoreCase);
        _dialogs = dialogs;
        _save = save;

        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => CanSave);
        LeaveCommand = new AsyncRelayCommand(OnLeaveAsync);

        Name = initialName;
        Validate();
        Editor.Changed += (_, _) => Validate();
    }

    /// <summary>The dialog's title.</summary>
    public string Title { get; }

    /// <summary>What the profile holds.</summary>
    public ProfileEditorViewModel Editor { get; }

    /// <summary>The profile's name, as it is being typed.</summary>
    public string Name
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                Validate();
            }
        }
    } = string.Empty;

    /// <summary>
    /// Why the name cannot be used, or <see langword="null"/> when it can. A name that is missing is only
    /// mentioned once there is something to save.
    /// </summary>
    public string? ValidationMessage
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Whether the name can be used, which is all a profile needs to be saved.</summary>
    public bool CanSave
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                SaveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Whether anything was changed since the form opened.</summary>
    public bool IsDirty => Editor.IsDirty || !string.Equals(Name.Trim(), _initialName, StringComparison.Ordinal);

    /// <summary>The name the profile was saved under, or <see langword="null"/> while it was not.</summary>
    public string? SavedName { get; private set; }

    /// <summary>Whether the dialog can close and lose nothing: the form is finished, or nothing was changed.</summary>
    public bool MayClose => SavedName is not null || _discarded || !(IsDirty || SaveCommand.IsRunning);

    /// <summary>Saves the profile and closes the dialog; when the store refuses, the form stays as it is.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Closes the dialog without saving, after asking when that would lose something.</summary>
    public AsyncRelayCommand LeaveCommand { get; }

    private void Validate()
    {
        string candidate = Name.Trim();

        ValidationMessage = candidate switch
        {
            "" when IsDirty => "Give the profile a name.",
            "" => null,
            _ when !ProfileName.IsValid(candidate) =>
                $"A profile name can be up to {ProfileName.MaxLength} characters and cannot contain " +
                @"< > : "" / \ | ? * or end with a dot.",
            _ when _takenNames.Contains(candidate) => $"A profile named '{candidate}' already exists.",
            _ => null,
        };

        CanSave = candidate.Length > 0 && ValidationMessage is null;
    }

    private async Task OnSaveAsync()
    {
        string name = Name.Trim();

        if (CanSave && await _save(Editor.ToProfile(name)))
        {
            SavedName = name;
            RequestClose();
        }
    }

    private async Task OnLeaveAsync()
    {
        // A save under way finishes the form by itself, or says why it could not.
        if (SaveCommand.IsRunning)
        {
            return;
        }

        if (IsDirty && !await _dialogs.ConfirmAsync("Discard the changes?", "This profile has changes that were not saved.", "Discard"))
        {
            return;
        }

        _discarded = true;
        RequestClose();
    }
}
