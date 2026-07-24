#nullable enable
using System;
using WareefsWorld.Core;
using WareefsWorld.Data;
using WareefsWorld.Platform;

namespace WareefsWorld.UI
{
    /// <summary>
    /// The bundle of services a panel needs, handed in at construction so panels never reach into a
    /// global locator themselves.
    /// </summary>
    /// <remarks>
    /// Passing this in (rather than each panel calling <c>Services.Get</c>) keeps the panels testable —
    /// a play-mode test builds one with fakes — and makes each panel's dependencies legible at a glance.
    /// The <see cref="Now"/> clock is injected for the same reason the data layer injects it: due-date
    /// and streak behaviour must be reproducible in a test that does not wait for real time to pass.
    /// A plain constructor (not C# 11 <c>required</c> members) keeps this compiling on Unity's C# 9.
    /// </remarks>
    public sealed class UiContext
    {
        public readonly ThemeTokens Theme;
        public readonly EventBus Bus;
        public readonly TaskRepository Tasks;
        public readonly DiaryRepository Diary;
        public readonly ProfileRepository Profile;
        public readonly ProgressionService Progression;
        public readonly IHapticService Haptics;
        public readonly IBiometricService Biometrics;
        public readonly ISecureKeyStore Keys;
        public readonly IPrivacyShield PrivacyShield;
        public readonly Func<DateTime> Now;

        public UiContext(ThemeTokens theme, EventBus bus, TaskRepository tasks, DiaryRepository diary,
            ProfileRepository profile, ProgressionService progression, IHapticService haptics,
            IBiometricService biometrics, ISecureKeyStore keys, IPrivacyShield privacyShield,
            Func<DateTime> now)
        {
            Theme = theme;
            Bus = bus;
            Tasks = tasks;
            Diary = diary;
            Profile = profile;
            Progression = progression;
            Haptics = haptics;
            Biometrics = biometrics;
            Keys = keys;
            PrivacyShield = privacyShield;
            Now = now;
        }
    }
}
