#nullable enable
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Platform
{
    /// <summary>
    /// Device-backed <see cref="IHapticService"/>. On iOS it drives the Taptic engine; elsewhere it
    /// is a well-behaved no-op so editor and test runs never touch hardware.
    /// </summary>
    /// <remarks>
    /// The iOS Taptic patterns are approximated with the built-in impact/selection generators exposed
    /// through the native bridge; a future pass could route through Core Haptics for richer shapes, but
    /// the semantic surface above would not change. The guard order matters: the setting is checked
    /// before the platform, so flipping haptics off is instant and total.
    /// </remarks>
    public sealed class HapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;

        public void Play(HapticKind kind)
        {
            if (!Enabled) return;

#if UNITY_IOS && !UNITY_EDITOR
            WareefHaptics_Play((int)kind);
#else
            Log.Verbose($"[haptic:{kind}] (no device)");
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void WareefHaptics_Play(int kind);
#endif
    }

    /// <summary>Recording fake used by tests to assert which haptics fired without a device.</summary>
    public sealed class FakeHapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;
        public readonly System.Collections.Generic.List<HapticKind> Played = new();

        public void Play(HapticKind kind)
        {
            if (Enabled) Played.Add(kind);
        }
    }
}
