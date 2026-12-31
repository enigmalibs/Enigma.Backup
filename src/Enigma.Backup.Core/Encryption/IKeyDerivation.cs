namespace Enigma.Backup.Core.Encryption;

/// <summary>Turns a password into the key of one encrypted archive.</summary>
/// <remarks>
/// This is a seam for tests and not a choice of algorithm: version 1 of the container is Argon2id, whatever is
/// registered here, and an archive written with anything else could not be opened by any released build.
/// Implementations are called on a thread of their own and may take as long as they need.
/// </remarks>
public interface IKeyDerivation
{
    /// <summary>The length, in bytes, of every key: AES-256.</summary>
    const int KeyLength = 32;

    /// <summary>Derives a key.</summary>
    /// <param name="password">The password's bytes, which the caller wipes afterwards.</param>
    /// <param name="salt">The archive's salt.</param>
    /// <param name="memoryKiB">How much memory the derivation takes, in KiB.</param>
    /// <param name="iterations">How many passes it makes over that memory.</param>
    /// <param name="parallelism">How many lanes it uses.</param>
    /// <returns>A key of <see cref="KeyLength"/> bytes, which the caller owns and wipes.</returns>
    byte[] DeriveKey(byte[] password, byte[] salt, int memoryKiB, int iterations, int parallelism);
}
