using System;
using System.Buffers;
using System.Collections.Generic;
using Microsoft.Extensions.FileSystemGlobbing;

namespace Enigma.Backup.Core.Scanning;

/// <summary>
/// Answers what a <see cref="Matcher"/> answers, without asking it about a path that cannot match.
/// </summary>
/// <remarks>
/// <see cref="Matcher"/> builds a small directory tree for every path it is asked about, which took about
/// half the time of a scan with excludes. Most globs spell out some text that a matching path has to
/// contain — <c>.tmp</c> for <c>**/*.tmp</c>, <c>bin</c> for <c>**/bin/**</c> — and looking for it costs next
/// to nothing. It only ever rules a path out: one that contains such a text is still for the matcher to
/// decide.
/// </remarks>
internal sealed class GlobMatcher
{
    private readonly Matcher _matcher;

    /// <summary>The texts of which a matching path contains at least one, or <see langword="null"/> when a glob has none.</summary>
    private readonly SearchValues<string>? _required;

    /// <summary>Creates a matcher for paths that any of the globs matches.</summary>
    /// <param name="globs">The globs, with <c>/</c> separators.</param>
    /// <param name="comparison">How names are compared: ordinal, with or without case.</param>
    public GlobMatcher(IReadOnlyCollection<string> globs, StringComparison comparison)
    {
        _matcher = new Matcher(comparison);
        HashSet<string> required = [];
        bool everyGlobHasOne = true;

        foreach (string glob in globs)
        {
            _matcher.AddInclude(glob);

            if (FindRequiredText(glob) is { } text)
            {
                required.Add(text);
            }
            else
            {
                everyGlobHasOne = false;
            }
        }

        _required = everyGlobHasOne ? SearchValues.Create([.. required], comparison) : null;
    }

    /// <summary>Tells whether any of the globs matches a path.</summary>
    /// <param name="relativePath">The path, relative and with <c>/</c> separators.</param>
    public bool IsMatch(string relativePath) =>
        (_required is null || relativePath.AsSpan().ContainsAny(_required)) && _matcher.Match(relativePath).HasMatches;

    /// <summary>
    /// The longest text a path has to contain for the glob to match it, or <see langword="null"/> when there
    /// is none to rely on.
    /// </summary>
    private static string? FindRequiredText(string glob)
    {
        string longest = string.Empty;

        foreach (string segment in glob.Split('/', '\\'))
        {
            // The matcher takes "*.*" and "**.*" as "any name", with or without a dot, and "." as no
            // segment at all.
            if (segment is "*.*" or "**.*" or ".")
            {
                continue;
            }

            foreach (string text in segment.Split('*'))
            {
                if (text.Length > longest.Length)
                {
                    longest = text;
                }
            }
        }

        return longest.Length > 0 ? longest : null;
    }
}
