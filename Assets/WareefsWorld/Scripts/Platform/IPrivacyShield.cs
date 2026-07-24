#nullable enable

namespace WareefsWorld.Platform
{
    /// <summary>
    /// Controls the app-switcher privacy cover. Armed while the diary is on screen so its contents
    /// never appear in the iOS multitasking snapshot.
    /// </summary>
    /// <remarks>
    /// The native side always installs its resign-active observer; this interface only arms and
    /// disarms it. The diary panel arms it on open and disarms on close — belt-and-braces alongside
    /// the diary being dropped from memory on background, because a shield the OS honors instantly is
    /// a stronger guarantee than any in-engine teardown that races the snapshot.
    /// </remarks>
    public interface IPrivacyShield
    {
        void SetArmed(bool armed);
    }

    /// <summary>iOS privacy shield; a no-op everywhere else.</summary>
    public sealed class PrivacyShield : IPrivacyShield
    {
        public void SetArmed(bool armed)
        {
#if UNITY_IOS && !UNITY_EDITOR
            WareefPrivacyShield_SetEnabled(armed ? 1 : 0);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void WareefPrivacyShield_SetEnabled(int enabled);
#endif
    }
}
