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
    /// The study-desk task list: shows open tasks, lets the player add and complete them, and awards
    /// progression on completion.
    /// </summary>
    /// <remarks>
    /// This is the functional core the UI work package dresses up (swipe-to-complete, an inline
    /// date/time picker, category chips, a completion animation). It already keeps row views pooled so
    /// a long list never thrashes the GC, sorts overdue-first without encoding urgency in colour alone
    /// (the word "overdue" is shown, per the colour-blind rule), and routes completion through the
    /// repository so recurrence spawns the next occurrence. Rewards come only from real completion —
    /// there is no time-based or login reward path anywhere near this panel.
    /// </remarks>
    public sealed class TaskPanel : StationPanel
    {
        private UiContext _ctx = null!;
        private RectTransform _list = null!;
        private readonly List<TaskRowView> _pool = new();
        private TextMeshProUGUI? _empty;

        protected override string Title => "Today";

        public void Configure(UiContext ctx)
        {
            _ctx = ctx;
            Initialize(ctx.Theme);
        }

        protected override void BuildContent(RectTransform content)
        {
            var col = UiKit.Column(content, Theme, Theme.Space2);
            UiKit.Fill((RectTransform)col.transform);
            _list = (RectTransform)col.transform;

            _empty = UiKit.Text(_list, Theme, "A calm, empty desk.\nTap + to add your first task.",
                Theme.TypeBody, Theme.InkSoft, TextAlignmentOptions.Center);
            _empty.gameObject.SetActive(false);

            var add = UiKit.Button(_list, Theme, "+  Add a task", new Vector2(0, 52));
            add.onClick.AddListener(AddQuickTask);
        }

        protected override void OnWillOpen() => Refresh();

        private void AddQuickTask()
        {
            // Foundation stub: a real inline date/time picker + category chips land in the UI work
            // package. For now this seeds a dated task so the flow is exercisable end to end.
            var task = new TaskItem
            {
                Title = "New task",
                Category = TaskCategory.Personal,
                DueUtcTicks = _ctx.Now().AddHours(3).Ticks,
            };
            _ctx.Tasks.Add(task);
            Refresh();
        }

        private void Refresh()
        {
            var now = _ctx.Now();
            var open = new List<TaskItem>(_ctx.Tasks.OpenSorted(now));

            // Grow the pool to fit; hide the surplus rather than destroy (row pooling).
            while (_pool.Count < open.Count)
                _pool.Add(TaskRowView.Create(_list, Theme));

            for (int i = 0; i < _pool.Count; i++)
            {
                if (i < open.Count)
                {
                    var task = open[i];
                    _pool[i].Bind(task, now, () => Complete(task));
                    _pool[i].SetActive(true);
                    _pool[i].Transform.SetSiblingIndex(i);
                }
                else _pool[i].SetActive(false);
            }

            _empty?.gameObject.SetActive(open.Count == 0);
        }

        private void Complete(TaskItem task)
        {
            _ctx.Tasks.Complete(task.Id, _ctx.Now());

            var reward = _ctx.Progression.AwardForTaskCompletion();
            _ctx.Profile.ApplyProgression(_ctx.Progression.Level, _ctx.Progression.Xp, _ctx.Progression.Coins);
            _ctx.Profile.RecordActiveDay(_ctx.Now());

            _ctx.Haptics.Play(HapticKind.Selection);
            _ctx.Bus.Publish(new TaskCompleted(task.Id, reward.xp));
            _ctx.Bus.Publish(new ProgressionChanged(_ctx.Progression.Level, _ctx.Progression.Xp, _ctx.Progression.Coins));

            Refresh();
        }
    }
}
