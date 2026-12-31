using Enigma.Core.KeyDerivation;

namespace Enigma.Backup.Core.Encryption;

/// <summary>The <see cref="IKeyDerivation"/> of every archive there is: Argon2id, version 1.3.</summary>
public sealed class Argon2idKeyDerivation : IKeyDerivation
{
    /// <inheritdoc />
    public byte[] DeriveKey(byte[] password, byte[] salt, int memoryKiB, int iterations, int parallelism) =>
        new Argon2ServiceFactory().CreateArgon2Service().DeriveKey(
            password,
            salt,
            iterations,
            memoryKiB,
            parallelism,
            IKeyDerivation.KeyLength,
            Argon2Variant.Argon2id,
            Argon2Version.Version13);
}
