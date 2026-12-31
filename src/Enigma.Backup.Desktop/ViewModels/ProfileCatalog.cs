using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// The profiles in the store, as every page sees them: their names, in order, what each one holds as last
/// saved, and every change made to them.
/// </summary>
/// <remarks>
/// <para>
/// One instance for the whole app. Every page lists profiles from here, and the Profiles page changes them
/// here, so a profile saved, renamed or deleted on one page is what every other page shows next: a change
/// that reached the store is always followed by a reload.
/// </para>
/// <para>
/// A change the store refuses is said in a dialog, and reported to the caller as not made.
/// </para>
/// </remarks>
public sealed class ProfileCatalog
{
    private readonly Dictionary<string, BackupProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);

    private readonly IProfileStore _store;
    private readonly IDialogService _dialogs;
    private readonly ILogger<ProfileCatalog> _logger;

    /// <summary>Creates an empty catalog; nothing is read until <see cref="ReloadAsync"/>.</summary>
    /// <param name="store">The store the profiles are read from and written to.</param>
    /// <param name="dialogs">Says when the store, or a profile in it, cannot be read or written.</param>
    /// <param name="logger">Records what was changed, and what failed.</param>
    public ProfileCatalog(IProfileStore store, IDialogService dialogs, ILogger<ProfileCatalog> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);

        _store = store;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <summary>Raised once <see cref="Names"/> and every profile have been read again.</summary>
    public event EventHandler? Reloaded;

    /// <summary>Every readable profile in the store, by name, in name order.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>Every readable profile in the store, as it was last read, in name order.</summary>
    public IEnumerable<BackupProfile> Profiles => Names.Select(name => _profiles[name]);

    /// <summary>Whether a profile of that name was read.</summary>
    /// <param name="name">The profile's name; compared without regard to case, as the store does.</param>
    public bool Contains(string name) => _profiles.ContainsKey(name);

    /// <summary>Finds a profile as it was last read from the store.</summary>
    /// <param name="name">The profile's name.</param>
    /// <param name="profile">The profile, when there is one.</param>
    /// <returns><see langword="true"/> when the store has a readable profile of that name.</returns>
    public bool TryGet(string name, [NotNullWhen(true)] out BackupProfile? profile) => _profiles.TryGetValue(name, out profile);

    /// <summary>Reads the store again.</summary>
    /// <param name="cancellationToken">Stops reading, which leaves everything as it was and says nothing.</param>
    /// <returns><see langword="false"/> when the store itself could not be read, which leaves everything as it was.</returns>
    /// <remarks>
    /// A profile file that cannot be read is left out and named in one warning; one bad file must not
    /// hide every other profile.
    /// </remarks>
    public async Task<bool> ReloadAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, BackupProfile> loaded = new(StringComparer.OrdinalIgnoreCase);
        List<string> unreadable = [];

        try
        {
            foreach (string name in await _store.ListAsync(cancellationToken))
            {
                try
                {
                    loaded[name] = await _store.LoadAsync(name, cancellationToken);
                }
                catch (Exception exception) when (exception is ProfileFormatException or IOException or UnauthorizedAccessException)
                {
                    _logger.LogWarning(exception, "The profile {Profile} could not be read.", name);
                    unreadable.Add($"'{name}': {exception.UserMessage}");
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "The profile folder could not be listed.");
            await _dialogs.ShowMessageAsync(
                "Profiles",
                $"The profile folder '{_store.DirectoryPath}' could not be read: {exception.UserMessage}",
                MessageSeverity.Error);

            return false;
        }

        _profiles.Clear();
        foreach ((string name, BackupProfile profile) in loaded)
        {
            _profiles[name] = profile;
        }

        Names = [.. loaded.Keys.OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)];

        if (unreadable.Count > 0)
        {
            await _dialogs.ShowMessageAsync(
                "Profiles",
                "These profile files could not be read and are not listed:" + Environment.NewLine + string.Join(Environment.NewLine, unreadable),
                MessageSeverity.Warning);
        }

        Reloaded?.Invoke(this, EventArgs.Empty);

        return true;
    }

    /// <summary>Writes a profile under its own name, replacing the one that was there, and reads the store again.</summary>
    /// <param name="profile">The profile to write.</param>
    /// <param name="cancellationToken">Stops the change.</param>
    /// <returns>Whether it was saved.</returns>
    public async Task<bool> SaveAsync(BackupProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!await TryStoreAsync(() => _store.SaveAsync(profile, cancellationToken), "saved", profile.Name, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Saved the profile {Profile}.", profile.Name);
        await ReloadAsync(cancellationToken);

        return true;
    }

    /// <summary>Writes a profile that is there already, under a new name if it was given one, and reads the store again.</summary>
    /// <param name="name">The name the profile has in the store.</param>
    /// <param name="profile">What it now holds, under the name it is to have.</param>
    /// <param name="cancellationToken">Stops the change.</param>
    /// <returns>
    /// Whether all of it was saved. When only the new name was refused, what the profile holds has been saved
    /// under the name it had.
    /// </returns>
    /// <remarks>
    /// What it holds first, then its name: whichever step fails, there is one profile, whole, under a name the
    /// caller knows. The other way round, a failed second step would leave it renamed but not changed.
    /// </remarks>
    public async Task<bool> UpdateAsync(string name, BackupProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        string newName = profile.Name;
        profile.Name = name;

        if (!await TryStoreAsync(() => _store.SaveAsync(profile, cancellationToken), "saved", name, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Saved the profile {Profile}.", name);

        bool done = true;
        if (!string.Equals(newName, name, StringComparison.Ordinal))
        {
            done = await TryStoreAsync(() => _store.RenameAsync(name, newName, cancellationToken), "renamed", name, cancellationToken);
            if (done)
            {
                _logger.LogInformation("Renamed the profile {OldProfile} to {NewProfile}.", name, newName);
            }
        }

        await ReloadAsync(cancellationToken);

        return done;
    }

    /// <summary>Deletes a profile, and reads the store again.</summary>
    /// <param name="name">The profile's name.</param>
    /// <param name="cancellationToken">Stops the change.</param>
    /// <returns>Whether it was deleted.</returns>
    public async Task<bool> DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        if (!await TryStoreAsync(() => _store.DeleteAsync(name, cancellationToken), "deleted", name, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Deleted the profile {Profile}.", name);
        await ReloadAsync(cancellationToken);

        return true;
    }

    /// <summary>Copies a profile file from anywhere on disk into the store, and reads the store again.</summary>
    /// <param name="path">The file to import.</param>
    /// <param name="cancellationToken">Stops the import.</param>
    /// <returns>The name the profile was stored under, or <see langword="null"/> when it was not imported.</returns>
    public async Task<string?> ImportAsync(string path, CancellationToken cancellationToken = default)
    {
        string? name = null;

        if (!await TryStoreAsync(async () => name = (await _store.ImportAsync(path, cancellationToken)).Name, "imported", path, cancellationToken))
        {
            return null;
        }

        _logger.LogInformation("Imported the profile {Profile} from {Path}.", name, path);
        await ReloadAsync(cancellationToken);

        return name;
    }

    /// <summary>Writes a profile, as last saved, to a file anywhere on disk.</summary>
    /// <param name="name">The profile's name.</param>
    /// <param name="path">The file to write.</param>
    /// <param name="cancellationToken">Stops the export.</param>
    /// <returns>Whether it was exported.</returns>
    public async Task<bool> ExportAsync(string name, string path, CancellationToken cancellationToken = default)
    {
        if (!await TryStoreAsync(() => _store.ExportAsync(name, path, cancellationToken), "exported", name, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Exported the profile {Profile} to {Path}.", name, path);

        return true;
    }

    /// <summary>Runs one change to the store, and says so when the store refuses it.</summary>
    /// <param name="operation">The change.</param>
    /// <param name="done">What it does to a profile, as "saved" or "renamed".</param>
    /// <param name="profile">The profile's name, or the file it comes from when it has none yet.</param>
    /// <param name="cancellationToken">What the change was started with: stopped by it, it is not made, and that is not said.</param>
    private async Task<bool> TryStoreAsync(Func<Task> operation, string done, string profile, CancellationToken cancellationToken)
    {
        try
        {
            await operation();

            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception) when (exception
            is ProfileNotFoundException
            or ProfileAlreadyExistsException
            or ProfileFormatException
            or ArgumentException
            or IOException
            or UnauthorizedAccessException)
        {
            // A name already taken or a file that is no profile is an answer, not a fault; a disk that
            // fails is one.
            LogLevel level = exception is IOException or UnauthorizedAccessException ? LogLevel.Error : LogLevel.Warning;
            _logger.Log(level, exception, "The profile {Profile} could not be {Operation}.", profile, done);

            await _dialogs.ShowMessageAsync($"The profile could not be {done}", exception.UserMessage, MessageSeverity.Error);

            return false;
        }
    }
}
