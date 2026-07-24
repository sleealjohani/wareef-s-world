#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace WareefsWorld.Data
{
    /// <summary>
    /// In-memory authority for tasks, backed by the encrypted save.
    /// </summary>
    /// <remarks>
    /// The repository owns the list and is the only writer, so the UI can hold read-only enumerations
    /// without fear of a collection-modified exception mid-frame. Completing a recurring task spawns
    /// its next occurrence here rather than in the UI, keeping the recurrence rule in one place and
    /// out of the panel code.
    /// </remarks>
    public sealed class TaskRepository
    {
        private readonly List<TaskItem> _tasks;
        private readonly Action _persist;

        public TaskRepository(List<TaskItem> tasks, Action persist)
        {
            _tasks = tasks ?? new List<TaskItem>();
            _persist = persist ?? (() => { });
        }

        public IReadOnlyList<TaskItem> All => _tasks;

        /// <summary>Open tasks, overdue first, then by due date, then by creation.</summary>
        public IEnumerable<TaskItem> OpenSorted(DateTime nowUtc) => _tasks
            .Where(t => !t.IsCompleted)
            .OrderByDescending(t => t.IsOverdue(nowUtc))
            .ThenBy(t => t.DueUtcTicks == 0 ? long.MaxValue : t.DueUtcTicks)
            .ThenBy(t => t.CreatedUtcIso, StringComparer.Ordinal);

        public IEnumerable<TaskItem> Completed => _tasks.Where(t => t.IsCompleted);

        public TaskItem Add(TaskItem task)
        {
            _tasks.Add(task);
            _persist();
            return task;
        }

        public void Remove(string id)
        {
            _tasks.RemoveAll(t => t.Id == id);
            _persist();
        }

        /// <summary>
        /// Mark a task complete. For a recurring task, its next occurrence is created and added.
        /// </summary>
        /// <returns>The spawned next occurrence, or null for a one-shot task.</returns>
        public TaskItem? Complete(string id, DateTime completionUtc)
        {
            var task = _tasks.FirstOrDefault(t => t.Id == id);
            if (task == null || task.IsCompleted) return null;

            task.IsCompleted = true;
            task.CompletedUtcTicks = completionUtc.Ticks;

            TaskItem? next = task.CreateNextOccurrence(completionUtc);
            if (next != null) _tasks.Add(next);

            _persist();
            return next;
        }

        public TaskItem? Find(string id) => _tasks.FirstOrDefault(t => t.Id == id);
    }
}
