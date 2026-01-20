using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ExpressBooks.Transfer;
using Xunit;

namespace ExpressBooks.Infrastructure.Tests;

public class TransferPackageServiceTests
{
    [Fact]
    public async Task Roundtrips_payload_and_attachments()
    {
        var service = new TransferPackageService();
        var (pub, priv) = CryptoHelpers.CreateRsaKeyPair();
        var (recipientPub, recipientPriv) = CryptoHelpers.CreateRsaKeyPair();

        var input = new TransferPackageInput(
            CompanyId: "company-1",
            CompanyName: "Acme",
            Version: "1.0.0",
            SchemaVersion: "v1",
            SourceApp: "Client",
            Sender: "Client",
            Recipient: "Accountant",
            PayrollIncluded: true,
            PayloadBytes: Encoding.UTF8.GetBytes("payload"),
            Attachments: new[] { new TransferAttachment("docs/readme.txt", Encoding.UTF8.GetBytes("hello")) },
            RecipientPublicKey: recipientPub,
            SenderPrivateKey: priv);

        var envelope = await service.CreateAsync(input);

        var content = await service.ReadAsync(envelope.PackageBytes, recipientPriv, pub);

        Assert.Equal(input.CompanyId, content.Metadata.CompanyId);
        Assert.Equal(input.PayloadBytes, content.PayloadBytes);
        Assert.Single(content.Attachments);
        Assert.Equal("docs/readme.txt", content.Attachments[0].Path);
        Assert.Equal("hello", Encoding.UTF8.GetString(content.Attachments[0].Content));
    }

    [Fact]
    public async Task Throws_when_attachment_hash_is_tampered()
    {
        var service = new TransferPackageService();
        var (pub, priv) = CryptoHelpers.CreateRsaKeyPair();
        var (recipientPub, recipientPriv) = CryptoHelpers.CreateRsaKeyPair();

        var input = new TransferPackageInput(
            CompanyId: "company-1",
            CompanyName: "Acme",
            Version: "1.0.0",
            SchemaVersion: "v1",
            SourceApp: "Client",
            Sender: "Client",
            Recipient: "Accountant",
            PayrollIncluded: true,
            PayloadBytes: Encoding.UTF8.GetBytes("payload"),
            Attachments: new[] { new TransferAttachment("docs/readme.txt", Encoding.UTF8.GetBytes("hello")) },
            RecipientPublicKey: recipientPub,
            SenderPrivateKey: priv);

        var envelope = await service.CreateAsync(input);

        // Tamper with payload.bin inside the package to break attachment hash validation
        byte[] tamperedPackageBytes;
        using (var ms = new MemoryStream())
        {
            ms.Write(envelope.PackageBytes, 0, envelope.PackageBytes.Length);
            ms.Position = 0;
            using (var archive = new ZipArchive(ms, ZipArchiveMode.Update, leaveOpen: true))
            {
                var payloadEntry = archive.GetEntry("payload.bin")!;
                using var entryStream = payloadEntry.Open();
                using var bufferStream = new MemoryStream();
                entryStream.CopyTo(bufferStream);
                var buffer = bufferStream.ToArray();
                buffer[0] ^= 0xFF; // flip a byte to invalidate hash
                entryStream.SetLength(0);
                entryStream.Position = 0;
                entryStream.Write(buffer, 0, buffer.Length);
            }

            tamperedPackageBytes = ms.ToArray();
        }

        await Assert.ThrowsAnyAsync<CryptographicException>(() => service.ReadAsync(tamperedPackageBytes, recipientPriv, pub));
    }
}
