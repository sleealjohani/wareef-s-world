#nullable enable
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WareefsWorld.Core;
using WareefsWorld.Gameplay;

namespace WareefsWorld.UI
{
    /// <summary>
    /// Base for every station panel: manages show/hide, the dimmed backdrop, the close affordance, and
    /// the animation that respects Reduced Motion.
    /// </summary>
    /// <remarks>
    /// Subclasses fill in content by overriding <see cref="BuildContent"/>; everything about
    /// appearing, dismissing and being an <see cref="IStationPanel"/> is handled once here. The
    /// entrance is a short fade-and-rise on the standard motion token, which collapses to an instant
    /// cut under Reduced Motion — the panel still appears, just without travel. Closing always routes
    /// through <see cref="Close"/> so the station's <c>onClosed</c> callback fires exactly once, which
    /// is what lets an interrupted approach and a normal dismissal share one path.
    /// </remarks>
    public abstract class StationPanel : MonoBehaviour, IStationPanel
    {
        protected ThemeTokens Theme = null!;
        private CanvasGroup _group = null!;
        private RectTransform _card = null!;
        private Action? _onClosed;
        private Coroutine? _anim;

        public bool IsOpen { get; private set; }

        /// <summary>The station name shown in the panel header.</summary>
        protected abstract string Title { get; }

        public void Initialize(ThemeTokens theme)
        {
            Theme = theme;
            _group = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

            // A full-screen dim backdrop that closes the panel when tapped outside the card.
            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var brt = (RectTransform)backdrop.transform;
            brt.SetParent(transform, false);
            UiKit.Fill(brt);
            var bimg = backdrop.GetComponent<Image>();
            bimg.color = new Color(0.15f, 0.12f, 0.10f, 0.35f);
            backdrop.GetComponent<Button>().onClick.AddListener(Close);

            _card = UiKit.Panel(transform, Theme, "Card", new Vector2(520, 720));
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 0.5f);
            _card.anchoredPosition = Vector2.zero;

            var header = UiKit.Text(_card, Theme, Title, Theme.TypeTitle, Theme.Ink, TMPro.TextAlignmentOptions.TopLeft);
            var hrt = (RectTransform)header.transform;
            hrt.anchorMin = new Vector2(0, 1);
            hrt.anchorMax = new Vector2(1, 1);
            hrt.pivot = new Vector2(0.5f, 1);
            hrt.anchoredPosition = new Vector2(0, -Theme.Space4);
            hrt.offsetMin = new Vector2(Theme.Space6, hrt.offsetMin.y);
            hrt.offsetMax = new Vector2(-Theme.Space6, hrt.offsetMax.y);
            hrt.sizeDelta = new Vector2(hrt.sizeDelta.x, 40);

            var close = UiKit.Button(_card, Theme, "×", new Vector2(44, 44), Theme.Surface);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(1, 1);
            crt.anchoredPosition = new Vector2(-Theme.Space3, -Theme.Space3);
            close.GetComponentInChildren<TMPro.TextMeshProUGUI>().color = Theme.InkSoft;
            close.onClick.AddListener(Close);

            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(_card, false);
            UiKit.Fill(content, Theme.Space6);
            content.offsetMax = new Vector2(content.offsetMax.x, -70); // clear the header

            BuildContent(content);

            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        /// <summary>Subclass hook: populate the scrollable content area of the panel.</summary>
        protected abstract void BuildContent(RectTransform content);

        /// <summary>Called each time the panel opens, before it animates in. Refresh dynamic data here.</summary>
        protected virtual void OnWillOpen() { }

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            IsOpen = true;
            gameObject.SetActive(true);
            OnWillOpen();
            StartAnim(show: true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            StartAnim(show: false);
        }

        private void StartAnim(bool show)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(Animate(show));
        }

        private IEnumerator Animate(bool show)
        {
            _group.blocksRaycasts = show;
            _group.interactable = show;

            float dur = Theme.Duration(Theme.MotionStandard);
            float from = _group.alpha;
            float to = show ? 1f : 0f;
            Vector2 fromPos = _card.anchoredPosition;
            Vector2 toPos = show ? Vector2.zero : new Vector2(0, -18);

            if (dur <= 0.001f)
            {
                _group.alpha = to;
                _card.anchoredPosition = toPos;
            }
            else
            {
                float e = 0f;
                while (e < dur)
                {
                    e += Time.unscaledDeltaTime;
                    float k = Theme.EaseInOut.Evaluate(Mathf.Clamp01(e / dur));
                    _group.alpha = Mathf.Lerp(from, to, k);
                    _card.anchoredPosition = Vector2.Lerp(fromPos, toPos, k);
                    yield return null;
                }
            }

            if (!show)
            {
                gameObject.SetActive(false);
                var cb = _onClosed;
                _onClosed = null;
                cb?.Invoke();
            }
        }
    }
}
