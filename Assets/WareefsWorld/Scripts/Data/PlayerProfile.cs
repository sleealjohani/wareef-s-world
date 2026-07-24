#nullable enable
using System;

namespace WareefsWorld.Data
{
    /// <summary>
    /// The player's persistent state: progression, preferences, and a gentle activity streak.
    /// </summary>
    /// <remarks>
    /// The streak here is deliberately declawed. It counts consecutive <em>active</em> days but is
    /// never used to punish a miss: there is no streak-loss penalty, no "you broke your streak"
    /// copy, and no reward that is lost by skipping a day (see the progression rules). It exists
    /// only as a quiet, optional reflection of a habit — calm over compulsion. If a change here
    /// would make someone anxious about opening the app daily, it does not belong.
    /// </remarks>
    [Serializable]
    public sealed class PlayerProfile
    {
        public int Level = 1;
        public int Xp;
        public int Coins;

        /// <summary>Consecutive active days, purely informational. Never gates rewards.</summary>
        public int CurrentStreakDays;
        public int LongestStreakDays;

        /// <summary>The last day the player was active, in UTC ticks at day granularity. 0 = never.</summary>
        public long LastActiveDayUtcTicks;

        // Preferences persisted with the profile so they survive reinstall via save file.
        public bool HapticsEnabled = true;
        public bool ReduceMotion;
        public float TextScale = 1.0f;
        public string LocaleCode = "en";

        /// <summary>
        /// Record activity on <paramref name="dayUtc"/> and update the streak.
        /// </summary>
        /// <remarks>
        /// The comparison is on whole UTC days, which is why we store the day's start ticks rather
        /// than a full timestamp — two sessions on the same calendar day must not double-count, and
        /// a gap of exactly one day must continue the streak across month and year boundaries
        /// (Dec 31 → Jan 1, Feb 28 → Mar 1). <see cref="DateOnly.DayNumber"/> gives us a monotonic
        /// day index that makes "yesterday" a simple <c>-1</c> regardless of month length.
        /// </remarks>
        public void RegisterActivity(DateTime dayUtc)
        {
            var today = DateOnly.FromDateTime(dayUtc.ToUniversalTime());

            if (LastActiveDayUtcTicks != 0)
            {
                var last = DateOnly.FromDateTime(new DateTime(LastActiveDayUtcTicks, DateTimeKind.Utc));
                int gap = today.DayNumber - last.DayNumber;

                if (gap == 0) return;              // already counted today
                if (gap == 1) CurrentStreakDays++; // consecutive day continues the streak
                else CurrentStreakDays = 1;        // a gap simply restarts — no penalty applied
            }
            else
            {
                CurrentStreakDays = 1;
            }

            LongestStreakDays = Math.Max(LongestStreakDays, CurrentStreakDays);

            // Persist the start-of-day so same-day re-entry is idempotent.
            var startOfDay = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            LastActiveDayUtcTicks = startOfDay.Ticks;
        }
    }
}
