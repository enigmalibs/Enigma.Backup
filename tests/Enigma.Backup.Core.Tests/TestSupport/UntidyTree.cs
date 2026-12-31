using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Versioning;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>
/// The kind of folder people really have: names from other systems, dates from broken clocks, files that are no
/// files. A backup has to bring all of it back, except the one entry that cannot be archived.
/// </summary>
public sealed class UntidyTree
{
    /// <summary>The longest name most file systems take.</summary>
    private const int LongestName = 255;

    private UntidyTree(string root, string? pipe)
    {
        Contents = FileTree.Snapshot(root);
        Details = FileTree.Details(root);
        Root = root;
        Pipe = pipe;
    }

    /// <summary>The folder itself.</summary>
    public string Root { get; }

    /// <summary>What a restore has to bring back, as <see cref="FileTree.Snapshot"/> says it.</summary>
    public SortedDictionary<string, string> Contents { get; }

    /// <summary>The dates and modes it has to bring back where the format has them, as <see cref="FileTree.Details"/> says it.</summary>
    public SortedDictionary<string, string> Details { get; }

    /// <summary>The named pipe that is to be left out, or <see langword="null"/> where there is no such thing.</summary>
    public string? Pipe { get; }

    /// <summary>Makes the folder <c>untidy</c>.</summary>
    /// <param name="temp">Where to make it. The file its link leads to is put beside it.</param>
    public static UntidyTree Create(TempDirectory temp)
    {
        ArgumentNullException.ThrowIfNull(temp);

        string root = temp.CreateDirectory("untidy");
        temp.CreateDirectory("untidy/empty folder");
        Write(temp, "untidy/empty.bin", string.Empty);
        Write(temp, "untidy/.hidden");
        Write(temp, "untidy/no extension.");
        Write(temp, "untidy/-rf.txt");
        Write(temp, "untidy/100% #1 & 'more' $HOME.txt");
        Write(temp, "untidy/名前 🗄️ ünïcodé.txt");
        Write(temp, $"untidy/{new string('n', LongestName - 4)}.txt");
        Write(temp, $"untidy/{string.Join('/', new string('d', 90), new string('e', 90), new string('f', 90))}/deep.txt");

        // One letter, or a letter and its accent: to the file system these are two names.
        Write(temp, "untidy/caf\u00e9.txt", "one character");
        Write(temp, "untidy/cafe\u0301.txt", "two characters");

        string readOnly = Write(temp, "untidy/read-only.txt");
        File.SetAttributes(readOnly, FileAttributes.ReadOnly);

        File.SetLastWriteTimeUtc(Write(temp, "untidy/before 1970.txt"), new DateTime(1965, 5, 4, 3, 2, 1, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(Write(temp, "untidy/far ahead.txt"), new DateTime(2200, 6, 15, 12, 0, 1, DateTimeKind.Utc));

        string? pipe = null;

        if (OperatingSystem.IsLinux())
        {
            AddWhatOnlyLinuxAllows(temp, root);
            pipe = temp.Resolve("untidy/pipe");
        }

        // Last, because every file made in a folder changes the folder's date.
        DateTime folderDate = new(2003, 2, 1, 4, 5, 6, DateTimeKind.Utc);
        foreach (string folder in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
        {
            Directory.SetLastWriteTimeUtc(folder, folderDate);
        }

        Directory.SetLastWriteTimeUtc(temp.Resolve("untidy/empty folder"), new DateTime(1965, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        Directory.SetLastWriteTimeUtc(root, folderDate);
        UntidyTree tree = new(root, pipe);

        if (pipe is not null)
        {
            // Only now: describing a tree reads its files, and this one never ends.
            NamedPipe.CreateOrSkip(pipe);
            Directory.SetLastWriteTimeUtc(root, folderDate);
        }

        return tree;
    }

    [SupportedOSPlatform("linux")]
    private static void AddWhatOnlyLinuxAllows(TempDirectory temp, string root)
    {
        Write(temp, "untidy/back\\slash.txt");
        Write(temp, "untidy/colon: \"quoted\" <why?> | *.txt");
        Write(temp, "untidy/ spaces around ");
        Write(temp, "untidy/dots...");
        Write(temp, "untidy/CON");
        Write(temp, "untidy/case.txt", "lower");
        Write(temp, "untidy/CASE.txt", "upper");
        Write(temp, "untidy/tab\t.txt");
        Write(temp, "untidy/line\nbreak.txt");
        Write(temp, "untidy/C:\\folder\nwith everything /inside.txt");
        File.CreateSymbolicLink(Path.Combine(root, "link"), Write(temp, "elsewhere.txt", "what the link leads to"));

        // One mode the file's owner alone has, and one with a bit of each kind.
        File.SetUnixFileMode(Path.Combine(root, ".hidden"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.SetUnixFileMode(Path.Combine(root, "case.txt"), (UnixFileMode)0b111_101_001);
    }

    private static string Write(TempDirectory temp, string relativePath, string contents = "some contents")
    {
        string path = temp.WriteFile(relativePath, contents);

        // Whole seconds, which is all that some headers hold.
        File.SetLastWriteTimeUtc(path, new DateTime(2020, 2, 29, 23, 59, 58, DateTimeKind.Utc));

        return path;
    }
}
