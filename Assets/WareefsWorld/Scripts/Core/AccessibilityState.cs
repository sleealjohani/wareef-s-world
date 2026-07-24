#nullable enable

namespace WareefsWorld.Core
{
    /// <summary>
    /// The current accessibility settings, readable from anywhere without a service lookup.
    /// </summary>
    /// <remarks>
    /// Reduced Motion and Large Text are not optional toggles that "exist" — every animation and
    /// layout in the game reads these, so they need to be reachable from the deepest helper without
    /// plumbing a service through it. This is a read-mostly snapshot updated in one place (the boot /
    /// settings flow), which also publishes <see cref="AccessibilityChanged"/> for systems that want to
    /// react rather than poll. Kept tiny and dependency-free on purpose.
    /// </remarks>
    public static class AccessibilityState
    {
        /// <summary>When true, animations take their instant/short path and decorative motion is off.</summary>
        public static bool ReduceMotion { get; private set; }

        /// <summary>Multiplier applied to type sizes and, crucially, to the layouts that hold them.</summary>
        public static float TextScale { get; private set; } = 1f;

        /// <summary>Update the snapshot and notify listeners. Called by the boot/settings flow only.</summary>
        public static void Apply(EventBus bus, bool reduceMotion, float textScale)
        {
            ReduceMotion = reduceMotion;
            TextScale = textScale;
            bus.Publish(new AccessibilityChanged(reduceMotion, textScale));
        }
    }
}
