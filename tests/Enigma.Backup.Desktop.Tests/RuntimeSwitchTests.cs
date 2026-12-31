using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace Enigma.Backup.Desktop.Tests;

/// <summary>The runtime switch without which a gzip archive that was cut short reads as a complete one.</summary>
/// <remarks>
/// It is a line in the executable's <c>runtimeconfig.json</c>, so nothing in the code fails when it goes
/// missing. The Desktop project's file lands beside this assembly, as everything it outputs does.
/// </remarks>
public sealed class RuntimeSwitchTests
{
    private const string Switch = "System.IO.Compression.UseStrictValidation";

    [Fact]
    public void TheAppChecksTheEndOfEveryCompressedStream()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Enigma.Backup.Desktop.runtimeconfig.json");
        using JsonDocument configuration = JsonDocument.Parse(File.ReadAllText(path));

        Assert.True(configuration.RootElement
            .GetProperty("runtimeOptions")
            .GetProperty("configProperties")
            .GetProperty(Switch)
            .GetBoolean());
    }

    [Fact]
    public void SoDoTheTests() => Assert.True(AppContext.TryGetSwitch(Switch, out bool enabled) && enabled);
}
