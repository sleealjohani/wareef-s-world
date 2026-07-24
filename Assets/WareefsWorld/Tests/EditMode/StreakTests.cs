#nullable enable
using System;
using NUnit.Framework;
using WareefsWorld.Data;

namespace WareefsWorld.Tests
{
    /// <summary>
    /// Tests for the profile's activity streak, focused on the boundaries where naive day-diff math
    /// breaks: same-day idempotence, month rollover, year rollover, and the no-penalty gap rule.
    /// </summary>
    public sealed class StreakTests
    {
        private static DateTime Utc(int y, int m, int d) => new(y, m, d, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void SameDay_DoesNotDoubleCount()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2026, 3, 10));
            p.RegisterActivity(Utc(2026, 3, 10).AddHours(6));
            Assert.AreEqual(1, p.CurrentStreakDays);
        }

        [Test]
        public void ConsecutiveDays_Increment()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2026, 3, 10));
            p.RegisterActivity(Utc(2026, 3, 11));
            p.RegisterActivity(Utc(2026, 3, 12));
            Assert.AreEqual(3, p.CurrentStreakDays);
        }

        [Test]
        public void StreakContinues_AcrossMonthBoundary()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2026, 2, 28));
            p.RegisterActivity(Utc(2026, 3, 1));
            Assert.AreEqual(2, p.CurrentStreakDays);
        }

        [Test]
        public void StreakContinues_AcrossYearBoundary()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2026, 12, 31));
            p.RegisterActivity(Utc(2027, 1, 1));
            Assert.AreEqual(2, p.CurrentStreakDays);
        }

        [Test]
        public void Gap_RestartsWithoutPenalty()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2026, 3, 10));
            p.RegisterActivity(Utc(2026, 3, 11)); // streak 2
            p.RegisterActivity(Utc(2026, 3, 20)); // 9-day gap
            Assert.AreEqual(1, p.CurrentStreakDays, "A gap simply restarts at 1 — never negative, never a penalty.");
            Assert.AreEqual(2, p.LongestStreakDays, "Longest streak is remembered.");
        }

        [Test]
        public void LeapDay_CountsAsAnOrdinaryConsecutiveDay()
        {
            var p = new PlayerProfile();
            p.RegisterActivity(Utc(2028, 2, 28)); // 2028 is a leap year
            p.RegisterActivity(Utc(2028, 2, 29));
            p.RegisterActivity(Utc(2028, 3, 1));
            Assert.AreEqual(3, p.CurrentStreakDays);
        }
    }
}
