using System;
using System.Runtime.InteropServices;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>Makes the special file any user may make, and the one that hurts: opening it waits for a writer.</summary>
public static class NamedPipe
{
    private const uint OwnerReadWrite = 0x180;

    /// <summary>Makes a named pipe, or skips the test where there is no such thing.</summary>
    /// <param name="path">Its full path.</param>
    public static string CreateOrSkip(string path)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux has named pipes in its folders.");
        Assert.SkipUnless(MakeFifo(path, OwnerReadWrite) == 0, "This file system takes no named pipes.");

        return path;
    }

    [DllImport("libc", EntryPoint = "mkfifo", SetLastError = true)]
    private static extern int MakeFifo([MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint mode);
}
