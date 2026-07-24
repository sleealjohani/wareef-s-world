#nullable enable
using System;
using NUnit.Framework;
using WareefsWorld.Data;

namespace WareefsWorld.Tests
{
    /// <summary>
    /// Tests for <see cref="ProgressionService"/>: rewards follow real effort, decay softens farming
    /// but never punishes to zero, and decay recovers once completions leave the window.
    /// </summary>
    public sealed class ProgressionTests
    {
        [Test]
        public void FirstCompletion_AwardsBaseReward()
        {
            var clock = new FakeClock(new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
            var p = new ProgressionService(1, 0, 0, clock.Now);
            var (xp, coins, _) = p.AwardForTaskCompletion();
            Assert.AreEqual(12, xp);
            Assert.AreEqual(3, coins);
        }

        [Test]
        public void RapidCompletions_Decay_ButNeverBelowFloor()
        {
            var clock = new FakeClock(new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
            var p = new ProgressionService(1, 0, 0, clock.Now);

            int last = int.MaxValue;
            for (int i = 0; i < 30; i++)
            {
                var (xp, _, _) = p.AwardForTaskCompletion(); // all within the same minute → same window
                Assert.LessOrEqual(xp, last, "Each rapid completion is worth no more than the previous.");
                Assert.GreaterOrEqual(xp, 3, "Reward never drops below the floor.");
                last = xp;
            }
        }

        [Test]
        public void Decay_Recovers_AfterWindowElapses()
        {
            var clock = new FakeClock(new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
            var p = new ProgressionService(1, 0, 0, clock.Now);

            for (int i = 0; i < 5; i++) p.AwardForTaskCompletion();
            Assert.Greater(p.RecentCompletionCount, 0);

            clock.Advance(TimeSpan.FromMinutes(61)); // move past the 60-minute decay window
            var (xp, _, _) = p.AwardForTaskCompletion();
            Assert.AreEqual(12, xp, "After the window clears, a fresh completion is worth full value again.");
        }

        [Test]
        public void EnoughXp_LevelsUp_AndCarriesRemainder()
        {
            var clock = new FakeClock(new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
            // Level 1 needs 50 XP. Start at 45 so the first (12 XP) award crosses the threshold.
            var p = new ProgressionService(1, 45, 0, clock.Now);
            var (_, _, leveled) = p.AwardForTaskCompletion();
            Assert.IsTrue(leveled);
            Assert.AreEqual(2, p.Level);
            Assert.AreEqual(7, p.Xp, "45 + 12 - 50 = 7 carried into level 2.");
        }

        private sealed class FakeClock
        {
            private DateTime _now;
            public FakeClock(DateTime start) => _now = start;
            public Func<DateTime> Now => () => _now;
            public void Advance(TimeSpan by) => _now += by;
        }
    }
}
