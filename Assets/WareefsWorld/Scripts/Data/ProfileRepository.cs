#nullable enable
using System;

namespace WareefsWorld.Data
{
    /// <summary>
    /// Owns the <see cref="PlayerProfile"/> and persists changes to it.
    /// </summary>
    /// <remarks>
    /// A thin wrapper, but it keeps the persist-on-change discipline in one place: nothing outside
    /// this repository mutates the profile without the save following. The streak logic lives on the
    /// profile itself; the repository just decides when to record a day and when to write.
    /// </remarks>
    public sealed class ProfileRepository
    {
        private readonly PlayerProfile _profile;
        private readonly Action _persist;

        public ProfileRepository(PlayerProfile profile, Action persist)
        {
            _profile = profile ?? new PlayerProfile();
            _persist = persist ?? (() => { });
        }

        public PlayerProfile Profile => _profile;

        /// <summary>Record that the player was active on the given day and persist any streak change.</summary>
        public void RecordActiveDay(DateTime nowUtc)
        {
            int before = _profile.CurrentStreakDays;
            long beforeDay = _profile.LastActiveDayUtcTicks;
            _profile.RegisterActivity(nowUtc);
            if (_profile.CurrentStreakDays != before || _profile.LastActiveDayUtcTicks != beforeDay)
                _persist();
        }

        public void SetPreferences(bool haptics, bool reduceMotion, float textScale, string locale)
        {
            _profile.HapticsEnabled = haptics;
            _profile.ReduceMotion = reduceMotion;
            _profile.TextScale = textScale;
            _profile.LocaleCode = locale;
            _persist();
        }

        public void ApplyProgression(int level, int xp, int coins)
        {
            _profile.Level = level;
            _profile.Xp = xp;
            _profile.Coins = coins;
            _persist();
        }
    }
}
