using System.Security.Cryptography;
using System.Text;

namespace Carnicerias.Bootstrap;

public sealed record CloudEncryptedTransfer(int Version, byte[] WrappedKey, byte[] Nonce, byte[] Tag, byte[] Ciphertext);

public static class CloudIntegrationEnvelope
{
    private static readonly byte[] Context = Encoding.UTF8.GetBytes("Carnicerias.CloudLab.Integrations.v1");

    public static CloudEncryptedTransfer Seal(byte[] plaintext, RSA destination)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentNullException.ThrowIfNull(destination);
        if (destination.KeySize < 3072) throw new CryptographicException("Destination key is too small.");
        var key = RandomNumberGenerator.GetBytes(32);
        try
        {
            var nonce = RandomNumberGenerator.GetBytes(12);
            var tag = new byte[16];
            var ciphertext = new byte[plaintext.Length];
            using var aes = new AesGcm(key, tag.Length);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, Context);
            return new(1, destination.Encrypt(key, RSAEncryptionPadding.OaepSHA256), nonce, tag, ciphertext);
        }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    public static byte[] Open(CloudEncryptedTransfer transfer, RSA destination)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(destination);
        if (transfer.Version != 1 || destination.KeySize < 3072 || transfer.Nonce.Length != 12 || transfer.Tag.Length != 16)
            throw new CryptographicException("Unsupported integration transfer.");
        var key = destination.Decrypt(transfer.WrappedKey, RSAEncryptionPadding.OaepSHA256);
        var plaintext = new byte[transfer.Ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, transfer.Tag.Length);
            aes.Decrypt(transfer.Nonce, transfer.Ciphertext, transfer.Tag, plaintext, Context);
            return plaintext;
        }
        catch { CryptographicOperations.ZeroMemory(plaintext); throw; }
        finally { CryptographicOperations.ZeroMemory(key); }
    }
}
