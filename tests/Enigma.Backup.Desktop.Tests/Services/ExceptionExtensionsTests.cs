using System;
using System.Collections.Generic;
using System.IO;
using Enigma.Backup.Core.Archiving;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Services;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.Services;

/// <summary>What a failure says to whoever is using the app: Core's words, or the app's, never the runtime's.</summary>
public sealed class ExceptionExtensionsTests
{
    /// <summary>Every kind of exception Core has of its own.</summary>
    public static IEnumerable<TheoryDataRow<Exception>> CoresOwn =>
    [
        new(new BackupFailedException("The archive '/x' could not be written: no space.", new IOException())),
        new(new ArchiveFormatException("'x' is not an archive.")),
        new(new EncryptedArchiveException(EncryptedArchiveProblem.PasswordRequired, "A password is needed.")),
        new(new ProfileFormatException("'x' is not a profile.")),
        new(new ProfileAlreadyExistsException("Documents")),
        new(new ProfileNotFoundException("Documents")),
    ];

    [Theory]
    [MemberData(nameof(CoresOwn), DisableDiscoveryEnumeration = true)]
    public void WhatCoreWorded_IsShownAsItIs(Exception exception) => Assert.Equal(exception.Message, exception.UserMessage);

    [Fact]
    public void WhatTheRuntimeWorded_IsSaidInTheAppsOwnWords()
    {
        const string Runtime = "0x80131620: the runtime's words";

        Assert.Equal("'/backups/x.zip' does not exist.", new FileNotFoundException(Runtime, "/backups/x.zip").UserMessage);
        Assert.Equal("The file or folder does not exist.", new FileNotFoundException(Runtime).UserMessage);
        Assert.Equal("The file or folder does not exist.", new DirectoryNotFoundException(Runtime).UserMessage);
        Assert.Equal("Access to the file or folder was denied.", new UnauthorizedAccessException(Runtime).UserMessage);
        Assert.Equal("The disk or folder could not be accessed. The log has the details.", new IOException(Runtime).UserMessage);
        Assert.Equal("Something unexpected happened. The log has the details.", new InvalidOperationException(Runtime).UserMessage);
    }

    [Theory]
    [InlineData(28)]
    [InlineData(unchecked((int)0x80070070))]
    [InlineData(unchecked((int)0x80070027))]
    public void AFullDisk_IsNamed(int code) =>
        Assert.Equal("There is no space left on the disk.", new IOException("No space left on device", code).UserMessage);

    /// <remarks>The codes above are the documented ones; this is the one the system really gives.</remarks>
    [Fact]
    public void AFullDisk_IsNamed_AsThisSystemReportsIt()
    {
        Assert.SkipUnless(File.Exists("/dev/full"), "Only Linux has a device that is always full.");

        using FileStream full = new("/dev/full", FileMode.Open, FileAccess.Write, FileShare.ReadWrite, bufferSize: 0);

        Assert.Equal("There is no space left on the disk.", Assert.ThrowsAny<IOException>(() => full.Write([1])).UserMessage);
    }
}
