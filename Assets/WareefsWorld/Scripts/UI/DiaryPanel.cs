#nullable enable
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WareefsWorld.Core;
using WareefsWorld.Data;
using WareefsWorld.Platform;

namespace WareefsWorld.UI
{
    /// <summary>
    /// The diary: Face ID-gated on every open, privacy-shielded, and dropped from memory the instant
    /// the app backgrounds.
    /// </summary>
    /// <remarks>
    /// The sensitivity rules are enforced by construction, not convention. Opening runs a biometric
    /// prompt before a single entry is decrypted; success arms the app-switcher shield and unlocks the
    /// repository with the biometric-gated Keychain key; closing locks the repository (scrubbing the key
    /// and clearing entries) and disarms the shield. A failed or unavailable prompt leaves the panel on
    /// a locked screen — there is no path that shows content without a fresh identity check. Nothing here
    /// touches analytics, and the debounced autosave lives in the repository, not the UI. The mood
    /// picker, trend chart and search rendering are expanded in the UI work package on top of this gate.
    /// </remarks>
    public sealed class DiaryPanel : StationPanel
    {
        private UiContext _ctx = null!;
        private RectTransform _content = null!;
        private GameObject _lockedView = null!;
        private GameObject _unlockedView = null!;
        private RectTransform _entryList = null!;
        private readonly List<GameObject> _entryPool = new();

        protected override string Title => "Diary";

        public void Configure(UiContext ctx)
        {
            _ctx = ctx;
            Initialize(ctx.Theme);
            // Drop the diary from memory whenever the app backgrounds — belt to the privacy shield's braces.
            _ctx.Bus.Subscribe<AppBackgrounded>(_ => ForceLock());
        }

        protected override void BuildContent(RectTransform content)
        {
            _content = content;

            _lockedView = BuildLockedView(content);
            _unlockedView = BuildUnlockedView(content);
            _unlockedView.SetActive(false);
        }

        private GameObject BuildLockedView(RectTransform parent)
        {
            var view = new GameObject("Locked", typeof(RectTransform)).GetComponent<RectTransform>();
            view.SetParent(parent, false);
            UiKit.Fill(view);

            UiKit.Text(view, Theme, "Your diary is private.", Theme.TypeTitle, Theme.Ink, TextAlignmentOptions.Center);
            var unlock = UiKit.Button(view, Theme, "Unlock with Face ID", new Vector2(280, 56));
            var urt = (RectTransform)unlock.transform;
            urt.anchorMin = urt.anchorMax = new Vector2(0.5f, 0.5f);
            urt.anchoredPosition = new Vector2(0, -40);
            unlock.onClick.AddListener(RequestUnlock);

            return view.gameObject;
        }

        private GameObject BuildUnlockedView(RectTransform parent)
        {
            var view = new GameObject("Unlocked", typeof(RectTransform)).GetComponent<RectTransform>();
            view.SetParent(parent, false);
            UiKit.Fill(view);

            var col = UiKit.Column(view, Theme, Theme.Space2);
            UiKit.Fill((RectTransform)col.transform);
            _entryList = (RectTransform)col.transform;

            var add = UiKit.Button(_entryList, Theme, "Write today's entry", new Vector2(0, 52));
            add.onClick.AddListener(AddQuickEntry);
            return view.gameObject;
        }

        protected override void OnWillOpen()
        {
            // Always start locked; require a fresh biometric check each time the panel opens.
            _ctx.PrivacyShield.SetArmed(true);
            ShowLocked();
        }

        private void RequestUnlock()
        {
            if (!_ctx.Biometrics.CanAuthenticate)
            {
                Log.Warn("Biometrics unavailable; diary stays locked.");
                return;
            }

            _ctx.Biometrics.Authenticate("Unlock your diary", result =>
            {
                if (result != BiometricResult.Success)
                {
                    Log.Info($"Diary unlock denied: {result}");
                    return;
                }

                byte[] key = _ctx.Keys.GetOrCreateDiaryKey();
                if (_ctx.Diary.Unlock(key))
                {
                    ShowUnlocked();
                    RefreshEntries();
                }
            });
        }

        private void AddQuickEntry()
        {
            if (!_ctx.Diary.IsUnlocked) return;
            _ctx.Diary.Add(new DiaryEntry { Body = "…", Mood = Mood.Okay, TimestampUtcTicks = _ctx.Now().Ticks });
            RefreshEntries();
        }

        private void RefreshEntries()
        {
            var entries = _ctx.Diary.Entries;
            while (_entryPool.Count < entries.Count)
            {
                var card = UiKit.Panel(_entryList, Theme, "Entry", new Vector2(0, 72));
                card.GetComponent<Image>().color = Theme.Surface;
                card.gameObject.AddComponent<LayoutElement>().minHeight = 72;
                UiKit.Text(card, Theme, "", Theme.TypeBody, Theme.Ink, TextAlignmentOptions.TopLeft);
                _entryPool.Add(card.gameObject);
            }

            for (int i = 0; i < _entryPool.Count; i++)
            {
                bool used = i < entries.Count;
                _entryPool[i].SetActive(used);
                if (used)
                {
                    var e = entries[i];
                    var text = _entryPool[i].GetComponentInChildren<TextMeshProUGUI>();
                    text.text = $"{e.TimestampUtc.ToLocalTime():MMM d}  ·  {e.Mood}\n{e.Body}";
                }
            }
        }

        private void ShowLocked()
        {
            _lockedView.SetActive(true);
            _unlockedView.SetActive(false);
        }

        private void ShowUnlocked()
        {
            _lockedView.SetActive(false);
            _unlockedView.SetActive(true);
        }

        private void ForceLock()
        {
            _ctx.Diary.Lock();
            ShowLocked();
            if (IsOpen) Close();
        }

        // On close, always lock the repository and disarm the shield.
        private void OnDisable()
        {
            if (_ctx == null) return; // disabled before Configure ran
            _ctx.Diary.Lock();
            _ctx.PrivacyShield.SetArmed(false);
        }
    }
}
