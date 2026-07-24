#nullable enable
using TMPro;
using UnityEngine;

namespace WareefsWorld.UI
{
    /// <summary>
    /// A generic read-only panel for stations whose real content depends on art or systems not yet
    /// built (the window's view, the wardrobe's outfits, the bed's end-of-day flow).
    /// </summary>
    /// <remarks>
    /// Rather than have these stations do nothing — which would read as broken — they open a small
    /// panel that names what will live here. It is an honest placeholder: the seam is visible to the
    /// player and to the next engineer, and swapping it for the real panel is a one-line change in the
    /// UI root. It never claims to do something it cannot.
    /// </remarks>
    public sealed class InfoPanel : StationPanel
    {
        private string _title = "Station";
        private string _body = string.Empty;

        protected override string Title => _title;

        public void Configure(ThemeTokens theme, string title, string body)
        {
            _title = title;
            _body = body;
            Initialize(theme);
        }

        protected override void BuildContent(RectTransform content)
        {
            var text = UiKit.Text(content, Theme, _body, Theme.TypeBody, Theme.InkSoft, TextAlignmentOptions.TopLeft);
            UiKit.Fill((RectTransform)text.transform);
        }
    }
}
