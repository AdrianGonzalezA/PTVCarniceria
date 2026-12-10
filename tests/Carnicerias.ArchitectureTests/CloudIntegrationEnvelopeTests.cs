using System.Security.Cryptography;
using System.Text;
using Carnicerias.Bootstrap;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudIntegrationEnvelopeTests
{
    [Fact]
    public void OnlyDestinationPrivateKeyCanOpenTransfer()
    {
        using var destination = RSA.Create(3072);
        using var publicKey = RSA.Create();
        publicKey.ImportFromPem(destination.ExportSubjectPublicKeyInfoPem());
        var plain = Encoding.UTF8.GetBytes("fictitious-certificate-and-token");
        var envelope = CloudIntegrationEnvelope.Seal(plain, publicKey);
        Assert.Equal(plain, CloudIntegrationEnvelope.Open(envelope, destination));
        using var otherDestination = RSA.Create(3072);
        Assert.Throws<CryptographicException>(() => CloudIntegrationEnvelope.Open(envelope, otherDestination));
    }

    [Fact]
    public void ModifiedTransferIsRejected()
    {
        using var destination = RSA.Create(3072);
        var envelope = CloudIntegrationEnvelope.Seal([1, 2, 3], destination);
        envelope.Ciphertext[0] ^= 1;
        Assert.ThrowsAny<CryptographicException>(() => CloudIntegrationEnvelope.Open(envelope, destination));
    }

    [Fact]
    public void UnsupportedFormatIsRejected()
    {
        using var destination = RSA.Create(3072);
        var envelope = CloudIntegrationEnvelope.Seal([1], destination) with { Version = 2 };
        Assert.Throws<CryptographicException>(() => CloudIntegrationEnvelope.Open(envelope, destination));
    }
}
