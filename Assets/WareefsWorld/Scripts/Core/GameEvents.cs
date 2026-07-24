#nullable enable
using UnityEngine;

namespace WareefsWorld.Core
{
    /// <summary>
    /// The vocabulary of things that happen in the room, as struct payloads for <see cref="EventBus"/>.
    /// </summary>
    /// <remarks>
    /// Each event is a value type carrying only what a listener needs, never a live object it could
    /// mutate behind the publisher's back. Keeping them together documents the game's causal surface
    /// in one file: if it is not here, nothing reacts to it.
    /// </remarks>
    public readonly struct StationFocusChanged
    {
        public readonly string? PreviousStationId;
        public readonly string? CurrentStationId;
        public StationFocusChanged(string? previous, string? current)
        {
            PreviousStationId = previous;
            CurrentStationId = current;
        }
    }

    /// <summary>The player committed to a station and its panel is opening.</summary>
    public readonly struct StationOpened
    {
        public readonly string StationId;
        public StationOpened(string stationId) => StationId = stationId;
    }

    /// <summary>A station panel closed and control returned to the room.</summary>
    public readonly struct StationClosed
    {
        public readonly string StationId;
        public StationClosed(string stationId) => StationId = stationId;
    }

    /// <summary>The character finished its walk and settled at a destination.</summary>
    public readonly struct PlayerArrived
    {
        public readonly Vector3 Position;
        public readonly string? StationId; // null when the arrival is an open-floor tap
        public PlayerArrived(Vector3 position, string? stationId)
        {
            Position = position;
            StationId = stationId;
        }
    }

    /// <summary>A task moved to completed. Drives haptics, progression and the completion animation.</summary>
    public readonly struct TaskCompleted
    {
        public readonly string TaskId;
        public readonly int XpAwarded;
        public TaskCompleted(string taskId, int xpAwarded)
        {
            TaskId = taskId;
            XpAwarded = xpAwarded;
        }
    }

    /// <summary>Progression changed (XP or coins). UI reads this rather than polling.</summary>
    public readonly struct ProgressionChanged
    {
        public readonly int Level;
        public readonly int Xp;
        public readonly int Coins;
        public ProgressionChanged(int level, int xp, int coins)
        {
            Level = level;
            Xp = xp;
            Coins = coins;
        }
    }

    /// <summary>Time-of-day phase crossed a boundary; ambience blends its volume/lighting.</summary>
    public readonly struct TimeOfDayChanged
    {
        public readonly float NormalizedTime; // 0..1 across a day
        public TimeOfDayChanged(float normalizedTime) => NormalizedTime = normalizedTime;
    }

    /// <summary>The app moved to background. The diary listens to this and drops from memory.</summary>
    public readonly struct AppBackgrounded { }

    /// <summary>The app returned to foreground.</summary>
    public readonly struct AppForegrounded { }

    /// <summary>An accessibility setting changed (Reduced Motion, Large Text). Systems re-read tokens.</summary>
    public readonly struct AccessibilityChanged
    {
        public readonly bool ReduceMotion;
        public readonly float TextScale;
        public AccessibilityChanged(bool reduceMotion, float textScale)
        {
            ReduceMotion = reduceMotion;
            TextScale = textScale;
        }
    }
}
