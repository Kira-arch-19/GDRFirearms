using System.Security.Cryptography;
using System.Text;

namespace GDRFireArms.Infrastructure.Security;

// Version 1: magic || random 96-bit nonce || 128-bit tag || ciphertext.
// Purpose binds the encrypted value to its record or stored file name.
public static class GdrVault
{
    private static readonly byte[] Magic = "GDRVAULT1\0"u8.ToArray();
    private const int NonceSize = 12, TagSize = 16;
    private static readonly int HeaderSize = Magic.Length + NonceSize + TagSize;
    private static readonly Lazy<byte[]> Key = new(LoadKey);
    public static string KeyPath => Environment.GetEnvironmentVariable("GDR_VAULT_KEY_FILE") is { Length: > 0 } path
        ? Path.GetFullPath(path)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GDRFireArms", "Keys", "vault-v1.key");
    private static byte[] LoadKey()
    {
        var key = File.ReadAllBytes(KeyPath);
        if (key.Length != 32) throw new CryptographicException("Chiave vault non valida. Non crearne una nuova su dati esistenti.");
        return key;
    }
    public static void EnsureKey() { _ = Key.Value; }
    public static bool IsSealed(byte[] data) => data.AsSpan().StartsWith(Magic);
    private static byte[] Aad(string purpose) => Encoding.UTF8.GetBytes("GDRVault/v1/" + purpose);
    public static byte[] Seal(byte[] plain, string purpose)
    {
        var result = new byte[checked(HeaderSize + plain.Length)];
        Magic.CopyTo(result, 0);
        var nonce = result.AsSpan(Magic.Length, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(Key.Value, TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(HeaderSize), result.AsSpan(Magic.Length + NonceSize, TagSize), Aad(purpose));
        return result;
    }
    public static byte[] Open(byte[] data, string purpose)
    {
        if (!IsSealed(data) || data.Length < HeaderSize) throw new CryptographicException("Dato non cifrato o formato vault non valido.");
        var plain = new byte[data.Length - HeaderSize];
        using var aes = new AesGcm(Key.Value, TagSize);
        aes.Decrypt(data.AsSpan(Magic.Length, NonceSize), data.AsSpan(HeaderSize), data.AsSpan(Magic.Length + NonceSize, TagSize), plain, Aad(purpose));
        return plain;
    }
    public static void SelfTest()
    {
        var plain = "GDR synthetic test"u8.ToArray();
        var a = Seal(plain, "selftest");
        var b = Seal(plain, "selftest");
        if (a.AsSpan().SequenceEqual(b) || !Open(a, "selftest").AsSpan().SequenceEqual(plain)) throw new CryptographicException("Roundtrip/nonce fallito.");
        void MustFail(byte[] value, string purpose)
        {
            try { _ = Open(value, purpose); }
            catch (CryptographicException) { return; }
            throw new CryptographicException("Dato alterato accettato.");
        }
        MustFail(a, "wrong-purpose");
        var damaged = a.ToArray(); damaged[^1] ^= 1; MustFail(damaged, "selftest");
        MustFail(plain, "selftest");
        MustFail(a[..(a.Length-1)], "selftest");
    }
}