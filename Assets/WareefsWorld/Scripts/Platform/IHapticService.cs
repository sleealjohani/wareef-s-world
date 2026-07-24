#nullable enable

namespace WareefsWorld.Platform
{
    /// <summary>The tactile feedback vocabulary the game uses. Kept small and semantic.</summary>
    public enum HapticKind
    {
        /// <summary>A soft tap — arriving at a station.</summary>
        LightImpact,
        /// <summary>A selection tick — completing a task, toggling a control.</summary>
        Selection,
        /// <summary>A gentle success shape — a level-up or a finished focus session.</summary>
        Success,
    }

    /// <summary>
    /// Abstraction over device haptics, so callers request a <em>meaning</em> (arrival, selection)
    /// rather than a raw motor pattern.
    /// </summary>
    /// <remarks>
    /// Wrapping <see cref="UnityEngine.iOS.Device"/> behind an interface buys two things: the setting
    /// toggle is honored in exactly one place (a disabled player never feels a buzz, no matter which
    /// system fires), and tests run against a no-op or recording fake instead of real hardware. Haptics
    /// are an accent, never load-bearing — every haptic here pairs with a visible or audible cue, so a
    /// player with haptics off loses nothing.
    /// </remarks>
    public interface IHapticService
    {
        /// <summary>Whether haptics are currently enabled by the player's setting.</summary>
        bool Enabled { get; set; }

        /// <summary>Play the feedback for a semantic event, if enabled and supported.</summary>
        void Play(HapticKind kind);
    }
}
