using System.Security.Cryptography;
using System.Text;

namespace Pane.Services.CloudSync;

internal static class SyncCrypto
{
    const byte Format = 1;
    const int NonceSize = 12;
    const int TagSize = 16;
    const int HeaderSize = 17;
    // Wire format: version, RFC 4122 key ID, nonce, ciphertext, GCM authentication tag.
    internal static byte[] Encrypt(SyncCredentials credentials, ReadOnlySpan<byte> plaintext, string kind, string entity, string field)
    {
        var cipher = Seal(credentials.Key, plaintext, Aad(credentials.Space, kind, entity, field));
        var envelope = new byte[HeaderSize + cipher.Length];
        envelope[0] = Format;
        credentials.KeyId.TryWriteBytes(envelope.AsSpan(1, 16), bigEndian: true, out _);
        cipher.CopyTo(envelope, HeaderSize);
        return envelope;
    }

    internal static byte[] Decrypt(SyncCredentials credentials, ReadOnlySpan<byte> envelope, string kind, string entity, string field)
    {
        if (envelope.Length < HeaderSize + NonceSize + TagSize || envelope[0] != Format ||
            new Guid(envelope.Slice(1, 16), bigEndian: true) != credentials.KeyId)
            throw new CryptographicException("Unsupported sync envelope");
        return Open(credentials.Key, envelope[HeaderSize..], Aad(credentials.Space, kind, entity, field));
    }

    static byte[] Aad(params string[] fields) => Encoding.UTF8.GetBytes(string.Join('\0', fields));

    static byte[] Seal(byte[] key, ReadOnlySpan<byte> plaintext, byte[] aad)
    {
        var result = new byte[NonceSize + plaintext.Length + TagSize];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plaintext, result.AsSpan(NonceSize, plaintext.Length), result.AsSpan(^TagSize), aad);
        return result;
    }

    static byte[] Open(byte[] key, ReadOnlySpan<byte> cipher, byte[] aad)
    {
        if (cipher.Length < NonceSize + TagSize) throw new CryptographicException("Invalid sync cipher");
        var result = new byte[cipher.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(cipher[..NonceSize], cipher[NonceSize..^TagSize], cipher[^TagSize..], result, aad);
        return result;
    }
}
