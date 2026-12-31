using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Backup.Core.Backups;
using Enigma.Backup.Core.Encryption;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Core.Tests.TestSupport;
using Enigma.Backup.Core.Verification;
using Xunit;

namespace Enigma.Backup.Core.Tests.Encryption;

/// <summary>
/// The same password, typed on two systems that write its accents differently.
/// </summary>
public sealed class PasswordFormTests
{
    private const string Composed = "caf\u00e9 cr\u00e8me";
    private const string Decomposed = "cafe\u0301 cre\u0300me";
    private const string Mixed = "caf\u00e9 cre\u0300me";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(Composed, Composed, 1)]
    [InlineData(Composed, Decomposed, 2)]
    [InlineData(Composed, Mixed, 2)]
    [InlineData(Decomposed, Decomposed, 1)]
    [InlineData(Decomposed, Composed, 2)]
    [InlineData(Decomposed, Mixed, 3)]
    public async Task APasswordOpensTheArchive_WhicheverWayItsAccentsAreWritten(string written, string typed, int keys)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, written);
        CountingKeyDerivation derivation = new();

        VerificationResult result = await Pipeline.Verification(keyDerivation: derivation).VerifyAsync(archive, typed, progress: null, Token);
        await Pipeline.Restore().RestoreAsync(
            archive,
            temp.Resolve("restored"),
            typed,
            new ScriptedConflictHandler(RestoreConflictDecision.Abort()),
            new ScriptedErrorHandler(BackupErrorDecision.Abort()),
            progress: null,
            Token);

        Assert.Equal(VerificationOutcome.Succeeded, result.Outcome);
        Assert.Equal(keys, derivation.Calls);
        Assert.Equal("hello", await File.ReadAllTextAsync(temp.Resolve("restored/source/a.txt"), Token));
    }

    /// <remarks>Half of a surrogate pair is not Unicode text, so it has no other form to ask for.</remarks>
    [Theory]
    [InlineData("wrong", 1)]
    [InlineData("\ud800", 1)]
    [InlineData("autre caf\u00e9", 2)]
    public async Task AWrongPassword_CostsAnotherKeyOnlyWhereItHasAnotherForm(string typed, int keys)
    {
        using TempDirectory temp = new();
        string archive = await BackupAsync(temp, Composed);
        CountingKeyDerivation derivation = new();

        VerificationResult result = await Pipeline.Verification(keyDerivation: derivation).VerifyAsync(archive, typed, progress: null, Token);

        Assert.Equal(VerificationOutcome.AuthenticationFailed, result.Outcome);
        Assert.Equal(keys, derivation.Calls);
    }

    [Fact]
    public async Task DamageFurtherOn_IsNotTakenForAWrongPassword()
    {
        using TempDirectory temp = new();
        File.WriteAllBytes(temp.WriteFile("source/noise.bin"), RandomNumberGenerator.GetBytes(64 * 1024));
        string archive = await BackupAsync(temp, Composed);
        IReadOnlyList<Ebk1Chunk> chunks = Ebk1File.ReadChunks(archive);
        Ebk1File.FlipByte(archive, chunks[1].CiphertextOffset);
        CountingKeyDerivation derivation = new();

        VerificationResult result = await Pipeline.Verification(keyDerivation: derivation).VerifyAsync(archive, Composed, progress: null, Token);

        Assert.False(result.PayloadAuthenticated);
        Assert.Equal(1, derivation.Calls);
    }

    private static async Task<string> BackupAsync(TempDirectory temp, string password)
    {
        temp.WriteFile("source/a.txt", "hello");
        BackupProfile profile = Pipeline.Profile("Documents", temp.Resolve("out"), CompressionAlgorithm.Zstd, temp.Resolve("source"));
        profile.Encrypt = true;
        BackupResult result = await Pipeline.Backup()
            .RunAsync(profile, password, new ScriptedErrorHandler(BackupErrorDecision.Abort()), progress: null, Token);

        return result.OutputPath;
    }

    /// <summary>The real key derivation, counted: each call is most of a second with the parameters the app writes.</summary>
    private sealed class CountingKeyDerivation : IKeyDerivation
    {
        private readonly Argon2idKeyDerivation _real = new();

        public int Calls { get; private set; }

        public byte[] DeriveKey(byte[] password, byte[] salt, int memoryKiB, int iterations, int parallelism)
        {
            Calls++;

            return _real.DeriveKey(password, salt, memoryKiB, iterations, parallelism);
        }
    }
}
