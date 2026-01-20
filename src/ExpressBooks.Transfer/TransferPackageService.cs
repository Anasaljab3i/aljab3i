using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ExpressBooks.Transfer;

/// <summary>
/// Basic transfer package service with envelope encryption (AES-GCM) and RSA wrapping for the symmetric key.
/// Builds a ZIP container with metadata.json, payload.bin (encrypted content + nonce), key.bin, and signature.bin.
/// NOTE: Key formats and error handling should be hardened for production.
/// </summary>
public class TransferPackageService
{
    private static readonly HashSet<string> SupportedSchemaVersions = new(StringComparer.OrdinalIgnoreCase)
    {
        "v1"
    };

    public async Task<TransferPackageEnvelope> CreateAsync(TransferPackageInput input, CancellationToken cancellationToken = default)
    {
        var contentArchive = BuildContentArchive(input.PayloadBytes, input.Attachments);
        var metadata = BuildMetadata(input, contentArchive);

        // Generate symmetric key and nonce
        var aesKey = RandomNumberGenerator.GetBytes(32);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var encryptedPayload = EncryptPayload(contentArchive, aesKey, nonce);

        // Wrap symmetric key with recipient RSA public key
        var wrappedKey = WrapKeyWithRsa(aesKey, input.RecipientPublicKey);

        // Sign metadata + payload hash with sender private key
        var signature = SignMetadata(metadata, input.SenderPrivateKey);

        // Combine nonce and ciphertext for transport
        var payloadWithNonce = Combine(nonce, encryptedPayload);

        var packageBytes = BuildPackage(metadata, payloadWithNonce, wrappedKey, signature);

        return await Task.FromResult(new TransferPackageEnvelope(metadata, payloadWithNonce, wrappedKey, signature, packageBytes));
    }

    public async Task<TransferPackageContent> ReadAsync(byte[] packageBytes, byte[] recipientPrivateKey, byte[] senderPublicKey, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(packageBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        var metadataEntry = archive.GetEntry("metadata.json") ?? throw new InvalidDataException("metadata.json missing");
        TransferPackageMetadata? metadata;
        await using (var metaStream = metadataEntry.Open())
        {
            metadata = await JsonSerializer.DeserializeAsync<TransferPackageMetadata>(metaStream, cancellationToken: cancellationToken);
        }

        if (metadata is null)
        {
            throw new InvalidDataException("metadata deserialization failed");
        }

        var keyEntry = archive.GetEntry("key.bin") ?? throw new InvalidDataException("key.bin missing");
        var wrappedKey = await ReadAllBytesAsync(keyEntry, cancellationToken);

        var signatureEntry = archive.GetEntry("signature.bin") ?? throw new InvalidDataException("signature.bin missing");
        var signature = await ReadAllBytesAsync(signatureEntry, cancellationToken);

        var payloadEntry = archive.GetEntry("payload.bin") ?? throw new InvalidDataException("payload.bin missing");
        var payloadWithNonce = await ReadAllBytesAsync(payloadEntry, cancellationToken);

        EnsureSchemaSupported(metadata.SchemaVersion);
        VerifySignature(metadata, signature, senderPublicKey);

        var decrypted = DecryptPayload(payloadWithNonce, wrappedKey, recipientPrivateKey, metadata.PayloadHashAlgorithm);
        ValidateHash(decrypted, metadata.PayloadHash, metadata.PayloadHashAlgorithm);

        var inner = ExtractContentArchive(decrypted);
        ValidateFileHashes(metadata, decrypted, inner.PayloadBytes, inner.Attachments);

        return new TransferPackageContent(metadata, inner.PayloadBytes, inner.Attachments);
    }

    public TransferPackageMetadata BuildMetadata(TransferPackageInput input, byte[] payloadArchive)
    {
        var fileHashes = BuildFileHashes(input, payloadArchive);
        var hash = ComputeHash(payloadArchive);
        return new TransferPackageMetadata(
            PackageId: Guid.NewGuid(),
            CompanyId: input.CompanyId,
            CompanyName: input.CompanyName,
            Version: input.Version,
            SchemaVersion: input.SchemaVersion,
            CreatedUtc: DateTimeOffset.UtcNow,
            SourceApp: input.SourceApp,
            Sender: input.Sender,
            Recipient: input.Recipient,
            PayrollIncluded: input.PayrollIncluded,
            PayloadHash: hash,
            PayloadHashAlgorithm: "SHA256",
            FileHashes: fileHashes);
    }

    public string ComputeHash(byte[] payload)
    {
        using var sha = SHA256.Create();
        var hashBytes = sha.ComputeHash(payload);
        return Convert.ToHexString(hashBytes);
    }

    private void ValidateHash(byte[] payload, string expectedHash, string algorithm)
    {
        if (!algorithm.Equals("SHA256", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Unsupported hash algorithm {algorithm}");
        }

        var actual = ComputeHash(payload);
        if (!actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
        {
            throw new CryptographicException("Payload hash mismatch");
        }
    }

    private void ValidateFileHashes(TransferPackageMetadata metadata, byte[] payloadArchiveBytes, byte[] payloadBytes, IReadOnlyList<TransferAttachment> attachments)
    {
        var hashLookup = metadata.FileHashes.ToDictionary(h => h.Path, h => h, StringComparer.OrdinalIgnoreCase);

        ValidateEntryHash("payload.db", payloadBytes, hashLookup);

        foreach (var attachment in attachments)
        {
            ValidateEntryHash($"attachments/{attachment.Path}", attachment.Content, hashLookup);
        }

        if (hashLookup.TryGetValue("payload-archive.zip", out var archiveHash))
        {
            ValidateAlgorithm(archiveHash.Algorithm);
            var actual = ComputeHash(payloadArchiveBytes);
            if (!actual.Equals(archiveHash.Hash, StringComparison.OrdinalIgnoreCase))
            {
                throw new CryptographicException("Content archive hash mismatch");
            }
        }
    }

    private void ValidateEntryHash(string path, byte[] content, IReadOnlyDictionary<string, TransferFileHash> lookup)
    {
        if (!lookup.TryGetValue(path, out var fileHash))
        {
            throw new InvalidDataException($"Missing hash entry for {path}");
        }

        ValidateAlgorithm(fileHash.Algorithm);
        var actual = ComputeHash(content);
        if (!actual.Equals(fileHash.Hash, StringComparison.OrdinalIgnoreCase))
        {
            throw new CryptographicException($"Hash mismatch for {path}");
        }
    }

    private static void ValidateAlgorithm(string algorithm)
    {
        if (!algorithm.Equals("SHA256", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Unsupported hash algorithm {algorithm}");
        }
    }

    private byte[] EncryptPayload(ReadOnlySpan<byte> payload, ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce)
    {
        using var aes = new AesGcm(key, tagSizeInBytes: 16);
        var ciphertext = new byte[payload.Length];
        var tag = new byte[16];
        aes.Encrypt(nonce, payload, ciphertext, tag);
        return Combine(ciphertext, tag);
    }

    private byte[] DecryptPayload(byte[] payloadWithNonce, byte[] wrappedKey, byte[] recipientPrivateKey, string algorithm)
    {
        ValidateAlgorithm(algorithm);

        // unwrap key
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(recipientPrivateKey, out _);
        var symmetricKey = rsa.Decrypt(wrappedKey, RSAEncryptionPadding.OaepSHA256);

        // split nonce + ciphertext + tag
        var nonce = payloadWithNonce[..12];
        var cipherWithTag = payloadWithNonce[12..];
        var ciphertext = cipherWithTag[..^16];
        var tag = cipherWithTag[^16..];

        var plaintext = new byte[ciphertext.Length];
        using var aes = new AesGcm(symmetricKey, tagSizeInBytes: 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }

    private byte[] WrapKeyWithRsa(byte[] symmetricKey, byte[] recipientPublicKey)
    {
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(recipientPublicKey, out _);
        return rsa.Encrypt(symmetricKey, RSAEncryptionPadding.OaepSHA256);
    }

    private byte[] SignMetadata(TransferPackageMetadata metadata, byte[] senderPrivateKey)
    {
        var serialized = JsonSerializer.SerializeToUtf8Bytes(metadata);
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(senderPrivateKey, out _);
        return rsa.SignData(serialized, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    private void VerifySignature(TransferPackageMetadata metadata, byte[] signature, byte[] senderPublicKey)
    {
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(senderPublicKey, out _);
        var serialized = JsonSerializer.SerializeToUtf8Bytes(metadata);
        var ok = rsa.VerifyData(serialized, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        if (!ok)
        {
            throw new CryptographicException("Signature verification failed");
        }
    }

    private static void EnsureSchemaSupported(string schemaVersion)
    {
        if (!SupportedSchemaVersions.Contains(schemaVersion))
        {
            throw new InvalidDataException($"Unsupported package schema version: {schemaVersion}");
        }
    }

    private byte[] BuildContentArchive(byte[] payloadBytes, IReadOnlyList<TransferAttachment> attachments)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var payloadEntry = archive.CreateEntry("payload.db", CompressionLevel.Optimal);
            using (var entryStream = payloadEntry.Open())
            {
                entryStream.Write(payloadBytes, 0, payloadBytes.Length);
            }

            foreach (var attachment in attachments)
            {
                var entry = archive.CreateEntry($"attachments/{attachment.Path}", CompressionLevel.Optimal);
                using (var attachmentStream = entry.Open())
                {
                    attachmentStream.Write(attachment.Content, 0, attachment.Content.Length);
                }
            }
        }

        return stream.ToArray();
    }

    private (byte[] PayloadBytes, List<TransferAttachment> Attachments) ExtractContentArchive(byte[] archiveBytes)
    {
        using var stream = new MemoryStream(archiveBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        var payloadEntry = archive.GetEntry("payload.db") ?? throw new InvalidDataException("payload.db missing in content archive");
        var payload = ReadAllBytes(payloadEntry);

        var attachments = new List<TransferAttachment>();
        foreach (var entry in archive.Entries.Where(e => e.FullName.StartsWith("attachments/", StringComparison.OrdinalIgnoreCase)))
        {
            var content = ReadAllBytes(entry);
            var relativePath = entry.FullName.Substring("attachments/".Length);
            attachments.Add(new TransferAttachment(relativePath, content));
        }

        return (payload, attachments);
    }

    private byte[] BuildPackage(TransferPackageMetadata metadata, byte[] payloadWithNonce, byte[] wrappedKey, byte[] signature)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var metadataEntry = archive.CreateEntry("metadata.json", CompressionLevel.Optimal);
            using (var metaStream = metadataEntry.Open())
            {
                JsonSerializer.Serialize(metaStream, metadata);
            }

            var payloadEntry = archive.CreateEntry("payload.bin", CompressionLevel.Optimal);
            using (var payloadStream = payloadEntry.Open())
            {
                payloadStream.Write(payloadWithNonce, 0, payloadWithNonce.Length);
            }

            var keyEntry = archive.CreateEntry("key.bin", CompressionLevel.Optimal);
            using (var keyStream = keyEntry.Open())
            {
                keyStream.Write(wrappedKey, 0, wrappedKey.Length);
            }

            var sigEntry = archive.CreateEntry("signature.bin", CompressionLevel.Optimal);
            using (var sigStream = sigEntry.Open())
            {
                sigStream.Write(signature, 0, signature.Length);
            }
        }

        return stream.ToArray();
    }

    private IReadOnlyList<TransferFileHash> BuildFileHashes(TransferPackageInput input, byte[] payloadArchive)
    {
        var hashes = new List<TransferFileHash>
        {
            new("payload.db", "SHA256", ComputeHash(input.PayloadBytes))
        };

        foreach (var attachment in input.Attachments)
        {
            hashes.Add(new TransferFileHash($"attachments/{attachment.Path}", "SHA256", ComputeHash(attachment.Content)));
        }

        hashes.Add(new TransferFileHash("payload-archive.zip", "SHA256", ComputeHash(payloadArchive)));
        return hashes;
    }

    private static byte[] ReadAllBytes(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private static async Task<byte[]> ReadAllBytesAsync(ZipArchiveEntry entry, CancellationToken cancellationToken)
    {
        await using var stream = entry.Open();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        return ms.ToArray();
    }

    private static byte[] Combine(byte[] first, byte[] second)
    {
        var output = new byte[first.Length + second.Length];
        Buffer.BlockCopy(first, 0, output, 0, first.Length);
        Buffer.BlockCopy(second, 0, output, first.Length, second.Length);
        return output;
    }
}
