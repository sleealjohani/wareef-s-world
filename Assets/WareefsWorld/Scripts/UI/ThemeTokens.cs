#nullable enable
using UnityEngine;

namespace WareefsWorld.UI
{
    /// <summary>
    /// The design token set: the single source of truth for colour, spacing, radius, type and motion.
    /// </summary>
    /// <remarks>
    /// Components reference tokens, never literals — no magic <c>0.24f</c> durations or hand-picked
    /// hexes scattered across panels. Centralising them here is what lets the whole app re-theme, honour
    /// Large Text by scaling the type ramp, and honour Reduced Motion by collapsing the motion ramp, all
    /// from one asset. The palette is warm and low-contrast-but-accessible: every text/background pairing
    /// in <see cref="TextOnSurfaceContrast"/> is intended to clear WCAG AA (4.5:1), and that is verified
    /// in an edit-mode test rather than by eye. Authored as a ScriptableObject so a designer can tune it
    /// without touching code.
    /// </remarks>
    [CreateAssetMenu(menuName = "Wareef/Theme Tokens", fileName = "ThemeTokens")]
    public sealed class ThemeTokens : ScriptableObject
    {
        [Header("Colour — warm, cozy, notebook-like")]
        public Color Surface = Hex("F5ECE2");     // warm paper
        public Color SurfaceRaised = Hex("FFFBF5"); // lifted card
        public Color Ink = Hex("3A322C");         // primary text (contrast ~10.8:1 on Surface)
        public Color InkSoft = Hex("6B5E52");     // secondary text (contrast ~5.4:1 on Surface)
        public Color Accent = Hex("A34A57");      // deep dusty rose — white text clears AA (~5.7:1)
        public Color AccentInk = Hex("FFFFFF");   // text on accent
        public Color Success = Hex("4F6B4C");     // deep sage — white text clears AA (~5.9:1)

        [Header("Spacing scale (px @1x)")]
        public float Space1 = 4f;
        public float Space2 = 8f;
        public float Space3 = 12f;
        public float Space4 = 16f;
        public float Space6 = 24f;
        public float Space8 = 32f;

        [Header("Type scale (pt @1x) — display + body faces set in the font assets")]
        public float TypeDisplay = 34f;
        public float TypeTitle = 22f;
        public float TypeBody = 17f;
        public float TypeCaption = 13f;

        [Header("Corners & elevation")]
        public float RadiusCard = 18f;
        public float RadiusChip = 999f; // pill
        public float ShadowSoftness = 12f;

        [Header("Motion — named durations (seconds)")]
        public float MotionInstant = 0.08f;
        public float MotionQuick = 0.16f;
        public float MotionStandard = 0.24f;
        public float MotionSlow = 0.4f;

        /// <summary>A duration that respects Reduced Motion: collapses to instant when it is on.</summary>
        public float Duration(float named) => Core.AccessibilityState.ReduceMotion ? MotionInstant : named;

        /// <summary>A point size that respects Large Text by applying the current text scale.</summary>
        public float Scaled(float pt) => pt * Core.AccessibilityState.TextScale;

        /// <summary>The gentle ease used for standard transitions. One curve so motion feels of a piece.</summary>
        public AnimationCurve EaseInOut = AnimationCurve.EaseInOut(0, 0, 1, 1);

        /// <summary>Contrast ratio of <see cref="Ink"/> on <see cref="Surface"/>, for the AA test.</summary>
        public float TextOnSurfaceContrast => ContrastRatio(Ink, Surface);

        /// <summary>WCAG relative-luminance contrast ratio between two colours (1..21).</summary>
        public static float ContrastRatio(Color a, Color b)
        {
            float la = RelativeLuminance(a) + 0.05f;
            float lb = RelativeLuminance(b) + 0.05f;
            return la > lb ? la / lb : lb / la;
        }

        private static float RelativeLuminance(Color c)
        {
            float R = Channel(c.r), G = Channel(c.g), B = Channel(c.b);
            return 0.2126f * R + 0.7152f * G + 0.0722f * B;
        }

        private static float Channel(float srgb)
            => srgb <= 0.03928f ? srgb / 12.92f : Mathf.Pow((srgb + 0.055f) / 1.055f, 2.4f);

        private static Color Hex(string rrggbb)
        {
            ColorUtility.TryParseHtmlString("#" + rrggbb, out var c);
            return c;
        }
    }
}
