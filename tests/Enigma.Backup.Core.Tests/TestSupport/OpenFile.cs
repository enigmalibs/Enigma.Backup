using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>
/// Makes a file fail while the code under test has it open: the disk that fills up, the drive that is
/// pulled out.
/// </summary>
/// <remarks>
/// Neither can be arranged with files alone, and a mock would test the mock. On Linux the open descriptor
/// itself can be swapped for one on <c>/dev/full</c>, opened for writing only: every further write then
/// fails with "no space left on device", and every further read is refused.
/// </remarks>
public static class OpenFile
{
    private const string FullDevice = "/dev/full";

    /// <summary>Whether this machine can do it.</summary>
    public static bool CanBreak => OperatingSystem.IsLinux() && File.Exists(FullDevice);

    /// <summary>Breaks the one descriptor this process has open on a file.</summary>
    /// <param name="path">The full path of a file that is open now.</param>
    /// <returns>Repairs it, the way freeing some space would. A test that needs no repair leaves it.</returns>
    public static Action Break(string path)
    {
        int descriptor = Directory.GetFiles("/proc/self/fd")
            .Where(link => IsOpenOn(link, path))
            .Select(static link => int.Parse(Path.GetFileName(link), CultureInfo.InvariantCulture))
            .Single();

        int working = Dup(descriptor);
        using SafeFileHandle full = File.OpenHandle(FullDevice, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);

        if (Dup2((int)full.DangerousGetHandle(), descriptor) < 0)
        {
            throw new IOException($"The descriptor of '{path}' could not be replaced (error {Marshal.GetLastPInvokeError()}).");
        }

        return () => Dup2(working, descriptor);
    }

    private static bool IsOpenOn(string link, string path)
    {
        try
        {
            return File.ResolveLinkTarget(link, returnFinalTarget: false)?.FullName == path;
        }
        catch (IOException)
        {
            // Another test closed that one in the meantime.
            return false;
        }
    }

    [DllImport("libc", EntryPoint = "dup", SetLastError = true)]
    private static extern int Dup(int existing);

    [DllImport("libc", EntryPoint = "dup2", SetLastError = true)]
    private static extern int Dup2(int existing, int replaced);
}
