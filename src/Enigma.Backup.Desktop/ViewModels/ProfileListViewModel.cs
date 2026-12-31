using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Enigma.Backup.Desktop.ViewModels;

/// <summary>
/// A list of the saved profiles that can be searched, with one of them selected: what the Profiles page
/// shows, and what the Backup page's chooser asks with.
/// </summary>
/// <remarks>
/// It shows the catalog as it was at the last <see cref="Reload"/>. It does not follow the catalog by itself:
/// a chooser is over once it is closed, and the catalog, which lives as long as the app, would keep it.
/// </remarks>
public sealed class ProfileListViewModel : ObservableObject
{
    private readonly ProfileCatalog _catalog;
    private IReadOnlyList<ProfileSummary> _all = [];

    /// <summary>Creates a list of every profile, with the first one selected.</summary>
    /// <param name="catalog">The saved profiles.</param>
    public ProfileListViewModel(ProfileCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        _catalog = catalog;
        Reload();
    }

    /// <summary>What is searched for. Every word has to be in a profile for it to stay in the list.</summary>
    public string SearchText
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                ShowMatches(Selected?.Name, fallbackIndex: 0);
            }
        }
    } = string.Empty;

    /// <summary>The profiles the search leaves, in name order.</summary>
    public IReadOnlyList<ProfileSummary> Items
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>The selected profile, or <see langword="null"/> when none is.</summary>
    public ProfileSummary? Selected
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>How many profiles there are, and how many of them the search leaves.</summary>
    public string CountText => SearchText.Trim().Length == 0
        ? DisplayFormat.Count(_all.Count, "profile", "profiles")
        : $"{Items.Count:N0} of {DisplayFormat.Count(_all.Count, "profile", "profiles")}";

    /// <summary>Why the list is empty, or <see langword="null"/> when it is not.</summary>
    public string? EmptyMessage => (_all.Count, Items.Count) switch
    {
        (0, _) => "There is no profile yet.",
        (_, 0) => $"No profile matches “{SearchText.Trim()}”.",
        _ => null,
    };

    /// <summary>
    /// Shows the catalog as it is now. The selected profile stays selected; when it is gone, the one that
    /// took its place in the list is.
    /// </summary>
    public void Reload()
    {
        int index = Selected is ProfileSummary selected ? IndexOf(selected.Name) : 0;

        _all = [.. _catalog.Profiles.Select(static profile => new ProfileSummary(profile))];

        ShowMatches(Selected?.Name, index);
    }

    /// <summary>Selects a profile by name, and drops a search that hides it.</summary>
    /// <param name="name">The profile's name; one there is no profile of selects nothing else.</param>
    public void Show(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (IndexOf(name) < 0)
        {
            SearchText = string.Empty;
        }

        int index = IndexOf(name);
        if (index >= 0)
        {
            Selected = Items[index];
        }
    }

    /// <summary>Selects a profile further down or up the list, stopping at its ends.</summary>
    /// <param name="offset">How many rows to move by; negative is up.</param>
    public void MoveSelection(int offset)
    {
        if (Items.Count == 0)
        {
            return;
        }

        int index = Selected is ProfileSummary selected ? IndexOf(selected.Name) + offset : 0;

        Selected = Items[Math.Clamp(index, 0, Items.Count - 1)];
    }

    private void ShowMatches(string? name, int fallbackIndex)
    {
        string[] words = SearchText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        IReadOnlyList<ProfileSummary> items = words.Length == 0 ? _all : [.. _all.Where(profile => profile.Matches(words))];

        // Nothing is selected while the rows change. A list view whose selected row goes away says so by
        // selecting nothing, and that must not be what is left once the new rows are in.
        Selected = null;
        Items = items;

        int index = name is null ? -1 : IndexOf(name);
        if (items.Count > 0)
        {
            Selected = items[index >= 0 ? index : Math.Clamp(fallbackIndex, 0, items.Count - 1)];
        }

        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    /// <summary>Where a profile is in <see cref="Items"/>, by name as the store compares them, or -1.</summary>
    private int IndexOf(string name)
    {
        for (int index = 0; index < Items.Count; index++)
        {
            if (string.Equals(Items[index].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }
}
