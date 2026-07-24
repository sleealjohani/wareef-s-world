#nullable enable
using System;
using System.Security.Cryptography;
using System.Text;

namespace WareefsWorld.Data
{
    /// <summary>Raised when an encrypted blob fails to authenticate or parse.</summary>
    public sealed class CryptoIntegrityException : Exception
    {
        public CryptoIntegrityException(string message) : base(message) { }
    }

    /// <summary>
    /// Authenticated symmetric encryption for save data: AES-256-CBC with encrypt-then-MAC
    /// (HMAC-SHA256).
    /// </summary>
    /// <remarks>
    /// Why CBC+HMAC rather than AES-GCM: GCM is the nicer primitive, but its managed implementation
    /// is inconsistent across the IL2CPP runtime we ship on iOS, and a save system that throws on
    /// some devices and not others is the worst kind of bug. CBC and HMAC-SHA256 are rock-solid
    /// everywhere Unity runs. Encrypt-then-MAC (not MAC-then-encrypt) is the deliberate choice — it
    /// lets us reject a tampered or truncated file <em>before</em> touching the cipher, which is
    /// exactly the corrupt-file path the tests exercise. The 32-byte key comes from the Keychain,
    /// never from disk or a constant; this class only transforms bytes and never sources the key.
    /// </remarks>
    public static class CryptoBox
    {
        private const byte FormatVersion = 1;
        private const int IvLength = 16;
        private const int MacLength = 32;
        private const int KeyLength = 32; // AES-256

        /// <summary>Encrypt UTF-8 <paramref name="plaintext"/> into a self-describing, authenticated blob.</summary>
        public static byte[] Encrypt(string plaintext, byte[] key)
        {
            ValidateKey(key);
            var (aesKey, macKey) = SplitKeys(key);

            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = aesKey;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();

            byte[] iv = aes.IV;
            byte[] cipher;
            using (var enc = aes.CreateEncryptor())
            {
                byte[] data = Encoding.UTF8.GetBytes(plaintext);
                cipher = enc.TransformFinalBlock(data, 0, data.Length);
            }

            // Layout: [version][iv][cipher][mac], MAC covers version||iv||cipher.
            byte[] body = new byte[1 + IvLength + cipher.Length];
            body[0] = FormatVersion;
            Buffer.BlockCopy(iv, 0, body, 1, IvLength);
            Buffer.BlockCopy(cipher, 0, body, 1 + IvLength, cipher.Length);

            byte[] mac = ComputeMac(macKey, body);

            byte[] output = new byte[body.Length + MacLength];
            Buffer.BlockCopy(body, 0, output, 0, body.Length);
            Buffer.BlockCopy(mac, 0, output, body.Length, MacLength);
            return output;
        }

        /// <summary>
        /// Authenticate and decrypt a blob from <see cref="Encrypt"/>. Throws
        /// <see cref="CryptoIntegrityException"/> on any tampering, truncation, wrong key, or
        /// unknown version — the single failure signal the save layer treats as "corrupt".
        /// </summary>
        public static string Decrypt(byte[] blob, byte[] key)
        {
            ValidateKey(key);
            if (blob == null || blob.Length < 1 + IvLength + MacLength)
                throw new CryptoIntegrityException("Blob too short to be valid.");

            var (aesKey, macKey) = SplitKeys(key);

            int bodyLength = blob.Length - MacLength;
            byte[] body = new byte[bodyLength];
            Buffer.BlockCopy(blob, 0, body, 0, bodyLength);

            byte[] presentedMac = new byte[MacLength];
            Buffer.BlockCopy(blob, bodyLength, presentedMac, 0, MacLength);

            byte[] expectedMac = ComputeMac(macKey, body);
            if (!CryptographicOperations.FixedTimeEquals(expectedMac, presentedMac))
                throw new CryptoIntegrityException("Authentication failed (tampered or wrong key).");

            if (body[0] != FormatVersion)
                throw new CryptoIntegrityException($"Unsupported save version {body[0]}.");

            byte[] iv = new byte[IvLength];
            Buffer.BlockCopy(body, 1, iv, 0, IvLength);

            int cipherLength = bodyLength - 1 - IvLength;
            byte[] cipher = new byte[cipherLength];
            Buffer.BlockCopy(body, 1 + IvLength, cipher, 0, cipherLength);

            try
            {
                using var aes = Aes.Create();
                aes.KeySize = 256;
                aes.Key = aesKey;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.IV = iv;
                using var dec = aes.CreateDecryptor();
                byte[] plain = dec.TransformFinalBlock(cipher, 0, cipher.Length);
                return Encoding.UTF8.GetString(plain);
            }
            catch (CryptographicException e)
            {
                // MAC passed but padding failed — treat as corrupt rather than leaking crypto detail.
                throw new CryptoIntegrityException($"Decryption failed: {e.Message}");
            }
        }

        private static void ValidateKey(byte[] key)
        {
            if (key == null || key.Length != KeyLength)
                throw new ArgumentException($"Save key must be {KeyLength} bytes.", nameof(key));
        }

        /// <summary>
        /// Derive independent encryption and MAC keys from the single master key, so the same 32
        /// bytes never serve two cryptographic roles directly.
        /// </summary>
        private static (byte[] aesKey, byte[] macKey) SplitKeys(byte[] master)
        {
            using var kdf = new HMACSHA256(master);
            byte[] aesKey = kdf.ComputeHash(Encoding.ASCII.GetBytes("wareef-aes"));
            byte[] macKey = kdf.ComputeHash(Encoding.ASCII.GetBytes("wareef-mac"));
            return (aesKey, macKey);
        }

        private static byte[] ComputeMac(byte[] macKey, byte[] data)
        {
            using var hmac = new HMACSHA256(macKey);
            return hmac.ComputeHash(data);
        }
    }
}
