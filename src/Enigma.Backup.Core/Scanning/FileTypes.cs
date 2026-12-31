using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Enigma.Backup.Core.Scanning;

/// <summary>
/// Tells a file from what only looks like one: a named pipe, a socket or a device has a name in a folder and
/// is a plain, empty file to .NET, but opening it can wait forever, and reading it can never end.
/// </summary>
/// <remarks>
/// The answer comes from <c>statx</c>, which opens nothing: opening a device can already have an effect. A
/// Windows file system holds no such entries, and where the call does not exist everything counts as a file.
/// </remarks>
internal static class FileTypes
{
    private const int CurrentDirectory = -100;
    private const uint TypeOnly = 0x1;
    private const int BufferSize = 256;
    private const int ModeOffset = 28;
    private const int TypeMask = 0xF000;

    /// <summary>Says what a path leads to when that is not a file, links followed.</summary>
    /// <param name="path">The full path.</param>
    /// <returns>
    /// What it is, as a noun with its article, or <see langword="null"/> for a file and for whatever cannot
    /// be asked about: opening it says what is wrong with it.
    /// </returns>
    public static string? DescribeSpecial(string path)
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        byte[] status = new byte[BufferSize];

        try
        {
            if (Statx(CurrentDirectory, path, flags: 0, TypeOnly, status) != 0)
            {
                return null;
            }
        }
        catch (Exception exception) when (exception is EntryPointNotFoundException or DllNotFoundException)
        {
            return null;
        }

        ushort mode = BitConverter.IsLittleEndian
            ? BinaryPrimitives.ReadUInt16LittleEndian(status.AsSpan(ModeOffset))
            : BinaryPrimitives.ReadUInt16BigEndian(status.AsSpan(ModeOffset));

        return (mode & TypeMask) switch
        {
            0x1000 => "a named pipe",
            0x2000 or 0x6000 => "a device",
            0xC000 => "a socket",
            _ => null,
        };
    }

    [DllImport("libc", EntryPoint = "statx")]
    private static extern int Statx(
        int directory,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        uint mask,
        [Out] byte[] status);
}
