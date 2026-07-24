#nullable enable
using NUnit.Framework;
using UnityEngine;
using WareefsWorld.UI;

namespace WareefsWorld.Tests
{
    /// <summary>
    /// Verifies the theme's text pairings clear WCAG AA (4.5:1) rather than trusting the eye — the
    /// palette is warm and low-contrast by intent, which is exactly where a pairing can slip below
    /// legibility without anyone noticing until a low-vision player can't read a task.
    /// </summary>
    public sealed class ThemeContrastTests
    {
        private static ThemeTokens Theme() => ScriptableObject.CreateInstance<ThemeTokens>();

        [Test]
        public void Ink_OnSurface_MeetsAA()
        {
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.Ink, t.Surface), 4.5f);
        }

        [Test]
        public void Ink_OnRaisedSurface_MeetsAA()
        {
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.Ink, t.SurfaceRaised), 4.5f);
        }

        [Test]
        public void InkSoft_OnSurface_MeetsAA()
        {
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.InkSoft, t.Surface), 4.5f);
        }

        [Test]
        public void AccentInk_OnAccent_MeetsAA()
        {
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.AccentInk, t.Accent), 4.5f);
        }

        [Test]
        public void AccentInk_OnSuccess_MeetsAA()
        {
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.AccentInk, t.Success), 4.5f);
        }

        [Test]
        public void Accent_AsText_OnSurface_MeetsAA()
        {
            // The "Overdue" caption paints Accent on a Surface row — it must be legible too.
            var t = Theme();
            Assert.GreaterOrEqual(ThemeTokens.ContrastRatio(t.Accent, t.Surface), 4.5f);
        }
    }
}
