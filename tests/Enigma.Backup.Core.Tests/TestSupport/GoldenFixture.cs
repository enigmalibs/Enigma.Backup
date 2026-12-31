using System;
using System.Collections.Generic;
using System.IO;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>
/// A checked-in archive written by an earlier release, and the tree it was made from.
/// </summary>
/// <remarks>
/// The files live in <c>Fixtures/</c> and are copied beside the test assembly by the project's
/// <c>Content</c> item; <c>Fixtures/README.md</c> records how they were produced and why they must not
/// be regenerated. Everything here is deliberately public knowledge, password included.
/// </remarks>
public sealed class GoldenFixture
{
    private static readonly string _directory = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    private readonly string _treePath;

    private GoldenFixture(string archiveName, string treeName, string? password)
    {
        ArchivePath = Path.Combine(_directory, archiveName);
        _treePath = Path.Combine(_directory, treeName);
        Password = password;
    }

    /// <summary>The archive.</summary>
    public string ArchivePath { get; }

    /// <summary>The <c>.sha256</c> sidecar written beside it.</summary>
    public string SidecarPath => ArchivePath + ".sha256";

    /// <summary>
    /// The password the archive was written with — a throwaway constant, secret from nobody — or
    /// <see langword="null"/> when it is not encrypted.
    /// </summary>
    public string? Password { get; }

    /// <summary>Finds the archive a release wrote.</summary>
    /// <param name="release">The release's version.</param>
    public static GoldenFixture WrittenBy(string release) => release switch
    {
        // Encrypted, and small: it holds the cipher and the key derivation to what 1.0.0 did.
        "1.0.0" => new GoldenFixture("Golden_2026-08-01_120000.tar.zst.enc", "source-tree.txt", "golden-fixture-password"),

        // Not encrypted, and large enough for several zstd blocks of every type: it holds the
        // decompressor to what ZstdSharp.Port 0.8.8 wrote.
        "1.7.0" => new GoldenFixture("Golden_2026-12-31_120000.tar.zst", "source-tree-1.7.0.txt", password: null),

        _ => throw new ArgumentOutOfRangeException(nameof(release), release, "There is no archive of that release."),
    };

    /// <summary>
    /// The tree the archive was made from, in the shape <see cref="FileTree.Snapshot"/> produces, so a
    /// restore can be compared against it with one assertion.
    /// </summary>
    public SortedDictionary<string, string> ExpectedTree()
    {
        SortedDictionary<string, string> tree = new(StringComparer.Ordinal);

        foreach (string line in File.ReadAllLines(_treePath))
        {
            if (line.Length == 0)
            {
                continue;
            }

            string[] parts = line.Split('\t', 2);
            tree[parts[0]] = parts[1];
        }

        return tree;
    }
}
