#nullable enable
using System;

namespace WareefsWorld.Data
{
    /// <summary>How often a task repeats. <see cref="None"/> is a one-shot task.</summary>
    public enum RecurrenceKind
    {
        None = 0,
        Daily = 1,
        Weekly = 1 << 1,
        Weekdays = 1 << 2,   // the region's working week (Sun–Thu here), not Mon–Fri
        Weekends = 1 << 3,   // Fri–Sat in this locale
        Monthly = 1 << 4,
    }

    /// <summary>A soft grouping for a task, surfaced as a colored chip in the UI.</summary>
    public enum TaskCategory
    {
        Personal = 0,
        Study = 1,
        Health = 2,
        Home = 3,
        Social = 4,
    }

    /// <summary>
    /// A single to-do. Immutable-by-convention: mutations go through methods that return a new
    /// instance, so the repository controls when state is persisted and the UI never mutates a row
    /// it is mid-render on.
    /// </summary>
    /// <remarks>
    /// The recurrence model is the sharp edge here. The audience's working week is Sunday–Thursday
    /// with a Friday/Saturday weekend, so "weekdays" and "weekends" cannot borrow the Western
    /// Mon–Fri assumption baked into most calendar code. <see cref="CreateNextOccurrence"/> is unit
    /// tested against month and year boundaries and against both weekend definitions precisely
    /// because getting this subtly wrong is invisible until a user's Thursday task reappears on
    /// their day off.
    /// </remarks>
    [Serializable]
    public sealed class TaskItem
    {
        public string Id;
        public string Title;
        public string Notes;
        public TaskCategory Category;
        public RecurrenceKind Recurrence;
        public bool IsCompleted;

        /// <summary>Due instant in UTC ticks, or 0 for an undated task. Stored as ticks for save stability.</summary>
        public long DueUtcTicks;

        /// <summary>When the task was completed (UTC ticks), for history and streak math. 0 if open.</summary>
        public long CompletedUtcTicks;

        public string CreatedUtcIso;

        public TaskItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = string.Empty;
            Notes = string.Empty;
            Category = TaskCategory.Personal;
            Recurrence = RecurrenceKind.None;
            CreatedUtcIso = DateTime.UtcNow.ToString("O");
        }

        /// <summary>True when the task has a due date in the past and is still open.</summary>
        public bool IsOverdue(DateTime nowUtc)
            => !IsCompleted && DueUtcTicks != 0 && DueUtcTicks < nowUtc.Ticks;

        public DateTime? DueUtc => DueUtcTicks == 0 ? null : new DateTime(DueUtcTicks, DateTimeKind.Utc);

        /// <summary>
        /// For a recurring task, produce the next occurrence after this one is completed. Returns
        /// null for a non-recurring task (it simply stays completed).
        /// </summary>
        /// <remarks>
        /// The next due date is computed from the <em>previous due date</em>, not from "now", so a
        /// task completed late does not drift its whole future schedule. Weekday/weekend variants
        /// skip forward to the next matching day. A task with no due date but a recurrence rolls
        /// forward from today, because "every day" needs an anchor.
        /// </remarks>
        public TaskItem? CreateNextOccurrence(DateTime completionUtc)
        {
            if (Recurrence == RecurrenceKind.None) return null;

            var anchor = DueUtc ?? completionUtc;
            DateTime next = Recurrence switch
            {
                RecurrenceKind.Daily => anchor.AddDays(1),
                RecurrenceKind.Weekly => anchor.AddDays(7),
                RecurrenceKind.Monthly => AddMonthClamped(anchor, 1),
                RecurrenceKind.Weekdays => NextMatchingDay(anchor, IsWorkingDay),
                RecurrenceKind.Weekends => NextMatchingDay(anchor, IsWeekendDay),
                _ => anchor.AddDays(1),
            };

            return new TaskItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Title = Title,
                Notes = Notes,
                Category = Category,
                Recurrence = Recurrence,
                IsCompleted = false,
                DueUtcTicks = DueUtcTicks == 0 ? 0 : next.Ticks,
                CompletedUtcTicks = 0,
                CreatedUtcIso = DateTime.UtcNow.ToString("O"),
            };
        }

        /// <summary>The working week for this locale: Sunday through Thursday.</summary>
        private static bool IsWorkingDay(DayOfWeek d)
            => d != DayOfWeek.Friday && d != DayOfWeek.Saturday;

        /// <summary>The weekend for this locale: Friday and Saturday.</summary>
        private static bool IsWeekendDay(DayOfWeek d)
            => d == DayOfWeek.Friday || d == DayOfWeek.Saturday;

        private static DateTime NextMatchingDay(DateTime from, Func<DayOfWeek, bool> matches)
        {
            var d = from.AddDays(1);
            // A weekend/weekday set always contains a match within 7 days, so this terminates.
            for (int i = 0; i < 7; i++)
            {
                if (matches(d.DayOfWeek)) return d;
                d = d.AddDays(1);
            }
            return from.AddDays(1); // unreachable in practice; keeps the method total.
        }

        /// <summary>
        /// Add months without throwing on short months: Jan 31 + 1 month clamps to Feb 28/29,
        /// and the year rolls over correctly. <see cref="DateTime.AddMonths"/> already does this,
        /// but wrapping it names the intent and gives the tests a single seam.
        /// </summary>
        private static DateTime AddMonthClamped(DateTime from, int months) => from.AddMonths(months);
    }
}
