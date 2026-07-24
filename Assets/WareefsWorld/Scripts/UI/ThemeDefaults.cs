#nullable enable
using UnityEngine;

namespace WareefsWorld.UI
{
    /// <summary>
    /// Produces the default <see cref="ThemeTokens"/> at runtime when no authored asset is assigned.
    /// </summary>
    /// <remarks>
    /// The project ships a ThemeTokens asset for designers to tune, but the procedural boot must be
    /// able to run with zero authored assets, so this returns an instance carrying the field defaults.
    /// When a designer creates and assigns a real asset, the boot uses that instead — this is only the
    /// floor, never a competing source of truth.
    /// </remarks>
    public static class ThemeDefaults
    {
        public static ThemeTokens Create()
        {
            var t = ScriptableObject.CreateInstance<ThemeTokens>();
            t.name = "ThemeTokens(runtime-default)";
            return t;
        }
    }
}
