using System;
using System.Collections.Generic;

namespace ExpressBooks.Transfer;

public record TransferFileHash(string Path, string Algorithm, string Hash);

public record TransferPackageMetadata(
    Guid PackageId,
    string CompanyId,
    string CompanyName,
    string Version,
    string SchemaVersion,
    DateTimeOffset CreatedUtc,
    string SourceApp,
    string Sender,
    string Recipient,
    bool PayrollIncluded,
    string PayloadHash,
    string PayloadHashAlgorithm,
    IReadOnlyList<TransferFileHash> FileHashes);

public record TransferPackageEnvelope(
    TransferPackageMetadata Metadata,
    byte[] EncryptedPayload,
    byte[] EncryptedSymmetricKey,
    byte[] Signature,
    byte[] PackageBytes);

public record TransferPackageInput(
    string CompanyId,
    string CompanyName,
    string Version,
    string SchemaVersion,
    string SourceApp,
    string Sender,
    string Recipient,
    bool PayrollIncluded,
    byte[] PayloadBytes,
    IReadOnlyList<TransferAttachment> Attachments,
    byte[] RecipientPublicKey,
    byte[] SenderPrivateKey);

public record TransferAttachment(string Path, byte[] Content, string? ContentType = null);

public record TransferPackageContent(
    TransferPackageMetadata Metadata,
    byte[] PayloadBytes,
    IReadOnlyList<TransferAttachment> Attachments);
