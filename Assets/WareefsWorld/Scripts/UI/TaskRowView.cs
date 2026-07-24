#nullable enable
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WareefsWorld.Data;

namespace WareefsWorld.UI
{
    /// <summary>
    /// One pooled row in the task list: title, a due/overdue caption, and a complete control.
    /// </summary>
    /// <remarks>
    /// Pooled and rebound rather than recreated per refresh, so scrolling a full day of tasks costs no
    /// allocations. Overdue is communicated as the <em>word</em> "Overdue" (and a weight change), never
    /// by colour alone — a colour-blind player reads the same state everyone else does. The completion
    /// affordance is a plain button in the foundation; the UI work package adds the swipe gesture and
    /// the satisfying check animation on top of this same bind path.
    /// </remarks>
    public sealed class TaskRowView
    {
        public readonly RectTransform Transform;
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _caption;
        private readonly Button _complete;
        private readonly ThemeTokens _theme;
        private Action? _onComplete;

        private TaskRowView(RectTransform root, TextMeshProUGUI title, TextMeshProUGUI caption, Button complete, ThemeTokens theme)
        {
            Transform = root;
            _title = title;
            _caption = caption;
            _complete = complete;
            _theme = theme;
            _complete.onClick.AddListener(() => _onComplete?.Invoke());
        }

        public static TaskRowView Create(Transform parent, ThemeTokens t)
        {
            var row = UiKit.Panel(parent, t, "TaskRow", new Vector2(0, 64));
            row.GetComponent<Image>().color = t.Surface;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 64;

            var title = UiKit.Text(row, t, "", t.TypeBody, t.Ink, TextAlignmentOptions.MidlineLeft);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = new Vector2(0, 0.5f);
            trt.anchorMax = new Vector2(0.65f, 1f);
            trt.offsetMin = new Vector2(t.Space3, 0);
            trt.offsetMax = new Vector2(0, 0);

            var caption = UiKit.Text(row, t, "", t.TypeCaption, t.InkSoft, TextAlignmentOptions.BottomLeft);
            var crt = (RectTransform)caption.transform;
            crt.anchorMin = new Vector2(0, 0);
            crt.anchorMax = new Vector2(0.65f, 0.5f);
            crt.offsetMin = new Vector2(t.Space3, t.Space2);
            crt.offsetMax = Vector2.zero;

            var done = UiKit.Button(row, t, "Done", new Vector2(88, 40), t.Success);
            var drt = (RectTransform)done.transform;
            drt.anchorMin = new Vector2(1, 0.5f);
            drt.anchorMax = new Vector2(1, 0.5f);
            drt.pivot = new Vector2(1, 0.5f);
            drt.anchoredPosition = new Vector2(-t.Space3, 0);

            return new TaskRowView(row, title, caption, done, t);
        }

        public void Bind(TaskItem task, DateTime nowUtc, Action onComplete)
        {
            _onComplete = onComplete;
            _title.text = string.IsNullOrWhiteSpace(task.Title) ? "Untitled" : task.Title;

            if (task.IsOverdue(nowUtc))
            {
                _caption.text = "Overdue";
                _caption.fontStyle = FontStyles.Bold;
                _caption.color = _theme.Accent;
            }
            else
            {
                _caption.fontStyle = FontStyles.Normal;
                _caption.color = _theme.InkSoft;
                _caption.text = task.DueUtc is { } due
                    ? $"Due {due.ToLocalTime():ddd HH:mm}"
                    : task.Category.ToString();
            }
        }

        public void SetActive(bool active) => Transform.gameObject.SetActive(active);
    }
}
