#nullable enable
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Platform
{
    /// <summary>
    /// iOS Keychain-backed <see cref="ISecureKeyStore"/>. In the editor it falls back to a
    /// per-project file key so the game is playable while developing, and that fallback is loudly
    /// non-secure by design — it must never be the path taken on device.
    /// </summary>
    /// <remarks>
    /// Key generation uses a cryptographic RNG, not <see cref="UnityEngine.Random"/>. Keys are stored
    /// base64 in a Keychain item; the diary item is created with a biometric access-control flag so the
    /// OS itself refuses to return it without a Face ID match. The editor fallback writes to the
    /// project's persistent data path purely so a developer without a device can exercise the flow;
    /// shipping code always compiles to the native path.
    /// </remarks>
    public sealed class KeychainKeyStore : ISecureKeyStore
    {
        private const string SaveKeyAccount = "wareef.save.key.v1";
        private const string DiaryKeyAccount = "wareef.diary.key.v1";

        public byte[] GetOrCreateSaveKey() => GetOrCreate(SaveKeyAccount, biometric: false);
        public byte[] GetOrCreateDiaryKey() => GetOrCreate(DiaryKeyAccount, biometric: true);

        private byte[] GetOrCreate(string account, bool biometric)
        {
            string? existing = KeychainRead(account, biometric);
            if (!string.IsNullOrEmpty(existing))
            {
                try { return Convert.FromBase64String(existing!); }
                catch (FormatException) { Log.Error("Keychain key was malformed; regenerating."); }
            }

            byte[] fresh = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(fresh);
            KeychainWrite(account, Convert.ToBase64String(fresh), biometric);
            return fresh;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern IntPtr WareefKeychain_Read(string account, int biometric);
        [DllImport("__Internal")] private static extern int WareefKeychain_Write(string account, string value, int biometric);

        private static string? KeychainRead(string account, bool biometric)
        {
            IntPtr p = WareefKeychain_Read(account, biometric ? 1 : 0);
            return p == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(p);
        }

        private static void KeychainWrite(string account, string value, bool biometric)
        {
            if (WareefKeychain_Write(account, value, biometric ? 1 : 0) != 0)
                Log.Error($"Keychain write failed for {account}.");
        }
#else
        // Editor / non-iOS fallback — explicitly NOT secure. Present so the game runs while developing.
        private static string EditorPath(string account)
            => System.IO.Path.Combine(Application.persistentDataPath, $"__dev_{account}.b64");

        private static string? KeychainRead(string account, bool biometric)
        {
            var path = EditorPath(account);
            return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : null;
        }

        private static void KeychainWrite(string account, string value, bool biometric)
        {
            Log.Warn("Using NON-SECURE editor key fallback. This path must never ship to device.");
            System.IO.File.WriteAllText(EditorPath(account), value);
        }
#endif
    }
}
