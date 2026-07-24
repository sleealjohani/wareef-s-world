#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WareefsWorld.UI
{
    /// <summary>
    /// Builders for the handful of uGUI primitives the panels are made of, all wired to
    /// <see cref="ThemeTokens"/>.
    /// </summary>
    /// <remarks>
    /// Panels are constructed in code rather than authored as prefabs so the whole UI survives without
    /// an Editor session and so every element pulls colour, spacing and type from tokens by
    /// construction — there is no way to hand-place a magic-numbered element through these helpers.
    /// When an artist and designer take over, these become the spec for the prefab versions; the token
    /// bindings carry across unchanged.
    /// </remarks>
    public static class UiKit
    {
        public static RectTransform Panel(Transform parent, ThemeTokens t, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = t.SurfaceRaised;
            img.raycastTarget = true;
            return rt;
        }

        public static TextMeshProUGUI Text(Transform parent, ThemeTokens t, string content, float pt, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = t.Scaled(pt);
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button Button(Transform parent, ThemeTokens t, string label, Vector2 size, Color? bg = null)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = bg ?? t.Accent;

            var txt = Text(rt, t, label, t.TypeBody, t.AccentInk, TextAlignmentOptions.Center);
            var trt = (RectTransform)txt.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            return go.GetComponent<Button>();
        }

        public static VerticalLayoutGroup Column(Transform parent, ThemeTokens t, float spacing)
        {
            var go = new GameObject("Column", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.padding = new RectOffset((int)t.Space4, (int)t.Space4, (int)t.Space4, (int)t.Space4);
            return v;
        }

        /// <summary>Stretch a RectTransform to fill its parent with optional inset.</summary>
        public static void Fill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
