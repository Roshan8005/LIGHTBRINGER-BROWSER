using System.Security.Cryptography;
using System.Text;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile.Services;

/// <summary>
/// Encrypts and decrypts admin secrets using an AES-256-GCM key persisted in
/// platform SecureStorage (Android Keystore / iOS Keychain).
/// </summary>
public sealed class MauiSecretProtector : ISecretProtector
{
    private const string KeyStorageName = "lightbringer.admin.aeskey.v1";
    private byte[]? _masterKey;

    public async Task InitializeAsync()
    {
        if (_masterKey is not null)
        {
            return;
        }

        var existing = await SecureStorage.Default.GetAsync(KeyStorageName);
        if (!string.IsNullOrWhiteSpace(existing))
        {
            _masterKey = Convert.FromBase64String(existing);
            return;
        }

        _masterKey = RandomNumberGenerator.GetBytes(32);
        await SecureStorage.Default.SetAsync(KeyStorageName, Convert.ToBase64String(_masterKey));
    }

    public string Protect(string plaintext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);
        var key = _masterKey ?? throw new InvalidOperationException("MauiSecretProtector must be initialized before use.");

        var plainBytes = Encoding.UTF8.GetBytes(plaintext.Trim());
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        var combined = new byte[nonce.Length + tag.Length + cipher.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipher, 0, combined, nonce.Length + tag.Length, cipher.Length);
        return Convert.ToBase64String(combined);
    }

    public string Unprotect(string protectedData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedData);
        var key = _masterKey ?? throw new InvalidOperationException("MauiSecretProtector must be initialized before use.");

        var combined = Convert.FromBase64String(protectedData);
        if (combined.Length < 28)
        {
            throw new CryptographicException("Invalid protected secret payload.");
        }

        var nonce = combined[..12];
        var tag = combined[12..28];
        var cipher = combined[28..];
        var plainBytes = new byte[cipher.Length];

        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plainBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
