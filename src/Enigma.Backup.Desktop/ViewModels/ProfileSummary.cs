using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Backup.Core.Profiles;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// What a saved profile does, in words: the row that stands for it in a list of profiles, the summary beside
/// that list, and the summary on the Backup page.
/// </summary>
/// <remarks>Made from a profile as last saved, and never changed: a profile saved again gets a new one.</remarks>
public sealed class ProfileSummary
{
    /// <summary>How many of a profile's items its row names before it only counts them.</summary>
    private const int ItemsInARow = 3;

    /// <summary>Everything a search looks at, one piece per line.</summary>
    private readonly string _searched;

    /// <summary>Sums up a profile.</summary>
    /// <param name="profile">The profile, as last saved.</param>
    public ProfileSummary(BackupProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Name = profile.Name;
        Items =
        [
            .. profile.Inputs,
            .. profile.PatternInputs.Select(static pattern => $"{pattern.Pattern} in {pattern.BaseDirectory}"),
        ];
        Lead = Items.Count == 0
            ? "This profile backs up nothing yet."
            : $"Backs up {DisplayFormat.Count(Items.Count, "item", "items")}, as last saved:";
        Row = Items.Count switch
        {
            0 => "Nothing to back up yet",
            > ItemsInARow => $"{string.Join(", ", Items.Take(ItemsInARow))} and {Items.Count - ItemsInARow:N0} more",
            _ => string.Join(", ", Items),
        };
        Excludes = profile.ExcludeGlobs.Count == 0
            ? null
            : $"Leaves out {string.Join(", ", profile.ExcludeGlobs)}";

        string output = profile.OutputDirectory.Trim();
        OutputDirectory = output.Length == 0 ? "No folder chosen yet" : output;
        Compression = CompressionOption.For(profile.Compression).Label;
        Encryption = profile.Encrypt ? "With a password, asked for at every run" : "None";

        _searched = string.Join('\n', [Name, .. Items, output]);
    }

    /// <summary>The profile's name.</summary>
    public string Name { get; }

    /// <summary>What the profile backs up, in one line, for its row in a list.</summary>
    public string Row { get; }

    /// <summary>What the profile backs up, in a sentence that <see cref="Items"/> completes.</summary>
    public string Lead { get; }

    /// <summary>What the profile backs up: each folder or file, and each pattern as "pattern in folder".</summary>
    public IReadOnlyList<string> Items { get; }

    /// <summary>What the profile leaves out, in a line, or <see langword="null"/> when it leaves nothing out.</summary>
    public string? Excludes { get; }

    /// <summary>The folder its archives are written to, or that there is none yet.</summary>
    public string OutputDirectory { get; }

    /// <summary>The kind of archive it writes.</summary>
    public string Compression { get; }

    /// <summary>Whether its archives are encrypted.</summary>
    public string Encryption { get; }

    /// <summary>
    /// Tells whether the profile is one a search is after: every word of it is somewhere in the profile's
    /// name, in what it backs up or in its output folder, whatever the case.
    /// </summary>
    /// <param name="words">The words searched for; none of them matches every profile.</param>
    public bool Matches(IEnumerable<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        return words.All(word => _searched.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
