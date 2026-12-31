using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>Runs the programs people have without this app, to see whether they can read what it wrote.</summary>
public static class StockTool
{
    /// <summary>Runs a program to its end, or skips the test where it is not installed.</summary>
    /// <param name="program">Its name.</param>
    /// <param name="arguments">Its arguments, one each.</param>
    /// <returns>What it printed.</returns>
    public static async Task<string> RunOrSkipAsync(string program, params string[] arguments)
    {
        ProcessStartInfo start = new(program, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // UnZip looks for overlapping entries, and gets the 64-bit fields of an entry past 4 GiB wrong: it has
        // unpacked everything by then, and ends with "possible zip bomb". The README says so.
        start.Environment["UNZIP_DISABLE_ZIPBOMB_DETECTION"] = "TRUE";

        using Process? process = Start(start);
        Assert.SkipWhen(process is null, $"'{program}' is not installed here.");

        Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        Task<string> errors = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.True(process.ExitCode == 0, $"{program} ended with {process.ExitCode}: {await errors}");

        return await output;
    }

    private static Process? Start(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }
}
