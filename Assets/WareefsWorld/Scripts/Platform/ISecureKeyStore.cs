#nullable enable

namespace WareefsWorld.Platform
{
    /// <summary>
    /// Source of the 32-byte encryption keys used by the save and the diary.
    /// </summary>
    /// <remarks>
    /// The save key lives in the iOS Keychain and never anywhere else — not in PlayerPrefs, not in a
    /// file, not in a constant. That is the hard rule behind "no localStorage-style shortcuts on
    /// secrets": PlayerPrefs is world-readable on a jailbroken device, so a key there is no key at all.
    /// The diary key is additionally gated by biometric authentication (see
    /// <see cref="IBiometricService"/>) so that even with the device unlocked, the diary requires a
    /// deliberate Face ID confirmation to decrypt.
    /// </remarks>
    public interface ISecureKeyStore
    {
        /// <summary>
        /// Return the persistent 32-byte save key, generating and storing a fresh random one on first
        /// run. Backed by the Keychain with device-only accessibility.
        /// </summary>
        byte[] GetOrCreateSaveKey();

        /// <summary>
        /// Return the 32-byte diary key. The caller must have passed biometric authentication first;
        /// the key is stored under a Keychain item flagged for biometric access control.
        /// </summary>
        byte[] GetOrCreateDiaryKey();
    }
}
