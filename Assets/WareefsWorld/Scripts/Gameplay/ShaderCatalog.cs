#nullable enable
using UnityEngine;
using UnityEngine.Rendering;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// Picks shaders that match whichever render pipeline is actually active.
    /// </summary>
    /// <remarks>
    /// The trap this avoids: a URP shader found by name but rendered while no URP asset is assigned
    /// draws magenta. Until the rendering work package generates and assigns the URP pipeline asset, the
    /// project may boot under the built-in pipeline, so procedural materials must ask for the Standard
    /// shader in that case and only reach for "Universal Render Pipeline/Lit" once URP is truly live.
    /// One check, in one place, keeps the grey-box room rendering correctly either way.
    /// </remarks>
    public static class ShaderCatalog
    {
        private static bool UrpActive => GraphicsSettings.currentRenderPipeline != null;

        public static Shader Lit()
            => UrpActive
                ? (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
                : (Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));

        public static Shader Unlit()
            => UrpActive
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"))
                : (Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"));
    }
}
