#nullable enable
using System;
using System.Collections.Generic;

namespace WareefsWorld.Data
{
    /// <summary>
    /// Turns completed effort into XP and coins, with anti-farming decay.
    /// </summary>
    /// <remarks>
    /// The design rule is the whole point: rewards follow real effort, never app time. There is no
    /// login bonus and no streak reward — the only way to earn is to finish something real. The decay
    /// exists to stop the obvious exploit (spawn a trivial task, complete it, repeat) from inflating
    /// progress, and it is deliberately <em>gentle</em>: a genuinely productive burst of a few tasks
    /// is barely dented, while a farming spree flattens toward a small floor. It never goes to zero,
    /// because punishing productivity would be its own kind of anxiety. Decay recovers over time, so
    /// spreading real work across a day is always rewarded normally.
    /// </remarks>
    public sealed class ProgressionService
    {
        private const int BaseXp = 12;
        private const int BaseCoins = 3;
        private const int MinXp = 3;   // reward floor — effort is never worth nothing
        private const int MinCoins = 1;
        private const double DecayPerCompletion = 0.82; // each recent completion softens the next
        private const int WindowMinutes = 60;           // completions older than this stop counting

        private readonly Func<DateTime> _nowUtc;
        private readonly List<DateTime> _recentCompletions = new();

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int Coins { get; private set; }

        public ProgressionService(int level, int xp, int coins, Func<DateTime>? nowUtc = null)
        {
            Level = Math.Max(1, level);
            Xp = Math.Max(0, xp);
            Coins = Math.Max(0, coins);
            _nowUtc = nowUtc ?? (() => DateTime.UtcNow);
        }

        /// <summary>Total XP required to advance <em>from</em> the given level to the next.</summary>
        public static int XpForLevel(int level) => 50 + (level - 1) * 40;

        /// <summary>
        /// Award progression for completing a task and return the reward actually granted (after
        /// decay), so the UI can animate the real number rather than the pre-decay base.
        /// </summary>
        public (int xp, int coins, bool leveledUp) AwardForTaskCompletion()
        {
            DateTime now = _nowUtc();
            PruneWindow(now);

            int recent = _recentCompletions.Count;
            double factor = Math.Pow(DecayPerCompletion, recent);

            int xp = Math.Max(MinXp, (int)Math.Round(BaseXp * factor));
            int coins = Math.Max(MinCoins, (int)Math.Round(BaseCoins * factor));

            _recentCompletions.Add(now);

            Xp += xp;
            Coins += coins;

            bool leveledUp = false;
            while (Xp >= XpForLevel(Level))
            {
                Xp -= XpForLevel(Level);
                Level++;
                leveledUp = true;
            }

            return (xp, coins, leveledUp);
        }

        /// <summary>Number of completions still counting toward decay — exposed for tests and tuning.</summary>
        public int RecentCompletionCount
        {
            get
            {
                PruneWindow(_nowUtc());
                return _recentCompletions.Count;
            }
        }

        private void PruneWindow(DateTime now)
        {
            var cutoff = now.AddMinutes(-WindowMinutes);
            _recentCompletions.RemoveAll(t => t < cutoff);
        }
    }
}
