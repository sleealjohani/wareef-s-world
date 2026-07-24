#nullable enable
using System;

namespace WareefsWorld.Platform
{
    /// <summary>Result of a biometric prompt, distinguishing "said no" from "cannot ask".</summary>
    public enum BiometricResult
    {
        Success,
        Failed,        // presented and rejected (wrong face / cancelled)
        Unavailable,   // no Face ID / Touch ID enrolled or hardware absent
    }

    /// <summary>
    /// Face ID / Touch ID gate in front of the diary.
    /// </summary>
    /// <remarks>
    /// The diary is the one place in the app that demands a fresh identity check every time it opens.
    /// This interface exists so that policy is testable and so the fallback for a device without
    /// biometrics is a deliberate product decision (a device passcode prompt), not an accidental open
    /// door. A caller must treat <see cref="BiometricResult.Unavailable"/> as "keep the diary closed
    /// unless the passcode fallback also succeeds", never as "allow through".
    /// </remarks>
    public interface IBiometricService
    {
        /// <summary>True if the device has an enrolled biometric or a passcode fallback available.</summary>
        bool CanAuthenticate { get; }

        /// <summary>
        /// Present the biometric prompt with a human-readable <paramref name="reason"/> and invoke
        /// <paramref name="onComplete"/> on the main thread with the outcome.
        /// </summary>
        void Authenticate(string reason, Action<BiometricResult> onComplete);
    }
}
