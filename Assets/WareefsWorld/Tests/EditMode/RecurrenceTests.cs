#nullable enable
using System;
using NUnit.Framework;
using WareefsWorld.Data;

namespace WareefsWorld.Tests
{
    /// <summary>
    /// Tests for <see cref="TaskItem.CreateNextOccurrence"/> — recurrence is where a subtle error hides
    /// for weeks, so it is pinned down here, including the locale's Friday/Saturday weekend and month/
    /// year boundaries.
    /// </summary>
    public sealed class RecurrenceTests
    {
        private static TaskItem Dated(RecurrenceKind kind, DateTime dueUtc) => new()
        {
            Title = "t",
            Recurrence = kind,
            DueUtcTicks = dueUtc.Ticks,
        };

        [Test]
        public void NonRecurring_ReturnsNull()
        {
            var task = Dated(RecurrenceKind.None, new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
            Assert.IsNull(task.CreateNextOccurrence(DateTime.UtcNow));
        }

        [Test]
        public void Daily_AdvancesFromDueDate_NotCompletionDate()
        {
            var due = new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);
            var task = Dated(RecurrenceKind.Daily, due);
            // Completed two days late; next occurrence still anchors to the original due date + 1 day.
            var next = task.CreateNextOccurrence(due.AddDays(2));
            Assert.AreEqual(new DateTime(2026, 3, 11, 9, 0, 0, DateTimeKind.Utc), next!.DueUtc);
        }

        [Test]
        public void Monthly_ClampsAcrossShortMonth()
        {
            var due = new DateTime(2026, 1, 31, 8, 0, 0, DateTimeKind.Utc);
            var next = Dated(RecurrenceKind.Monthly, due).CreateNextOccurrence(due);
            // Jan 31 + 1 month clamps to Feb 28 (2026 is not a leap year).
            Assert.AreEqual(new DateTime(2026, 2, 28, 8, 0, 0, DateTimeKind.Utc), next!.DueUtc);
        }

        [Test]
        public void Weekly_CrossesYearBoundary()
        {
            var due = new DateTime(2026, 12, 29, 7, 0, 0, DateTimeKind.Utc);
            var next = Dated(RecurrenceKind.Weekly, due).CreateNextOccurrence(due);
            Assert.AreEqual(new DateTime(2027, 1, 5, 7, 0, 0, DateTimeKind.Utc), next!.DueUtc);
        }

        [Test]
        public void Weekdays_FromThursday_SkipsFridayAndSaturday_ToSunday()
        {
            // 2026-03-12 is a Thursday. The working week here is Sun–Thu, so the next weekday is Sunday.
            var thursday = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(DayOfWeek.Thursday, thursday.DayOfWeek);
            var next = Dated(RecurrenceKind.Weekdays, thursday).CreateNextOccurrence(thursday);
            Assert.AreEqual(DayOfWeek.Sunday, next!.DueUtc!.Value.DayOfWeek);
            Assert.AreEqual(new DateTime(2026, 3, 15, 9, 0, 0, DateTimeKind.Utc), next.DueUtc);
        }

        [Test]
        public void Weekends_FromFriday_GivesSaturday()
        {
            // 2026-03-13 is a Friday; the weekend here is Fri–Sat, so the next weekend day is Saturday.
            var friday = new DateTime(2026, 3, 13, 20, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(DayOfWeek.Friday, friday.DayOfWeek);
            var next = Dated(RecurrenceKind.Weekends, friday).CreateNextOccurrence(friday);
            Assert.AreEqual(DayOfWeek.Saturday, next!.DueUtc!.Value.DayOfWeek);
        }

        [Test]
        public void Weekends_FromSaturday_WrapsToNextFriday()
        {
            // 2026-03-14 is a Saturday; next weekend day is the following Friday.
            var saturday = new DateTime(2026, 3, 14, 20, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(DayOfWeek.Saturday, saturday.DayOfWeek);
            var next = Dated(RecurrenceKind.Weekends, saturday).CreateNextOccurrence(saturday);
            Assert.AreEqual(DayOfWeek.Friday, next!.DueUtc!.Value.DayOfWeek);
            Assert.AreEqual(new DateTime(2026, 3, 20, 20, 0, 0, DateTimeKind.Utc), next.DueUtc);
        }

        [Test]
        public void UndatedRecurring_StaysUndated()
        {
            var task = new TaskItem { Title = "t", Recurrence = RecurrenceKind.Daily, DueUtcTicks = 0 };
            var next = task.CreateNextOccurrence(DateTime.UtcNow);
            Assert.IsNotNull(next);
            Assert.AreEqual(0, next!.DueUtcTicks);
        }
    }
}
