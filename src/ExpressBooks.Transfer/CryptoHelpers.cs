using System.Security.Cryptography;

namespace ExpressBooks.Transfer;

public static class CryptoHelpers
{
    public static (byte[] PublicKey, byte[] PrivateKey) CreateRsaKeyPair(int keySize = 2048)
    {
        using var rsa = RSA.Create(keySize);
        var publicKey = rsa.ExportSubjectPublicKeyInfo();
        var privateKey = rsa.ExportPkcs8PrivateKey();
        return (publicKey, privateKey);
    }
}
