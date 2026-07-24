#nullable enable
using System;

namespace WareefsWorld.Data
{
    /// <summary>
    /// Whole-day helpers built on <see cref="DateTime"/>, standing in for .NET 6's DateOnly which is
    /// not present in Unity's .NET Standard 2.1 profile.
    /// </summary>
    /// <remarks>
    /// The one operation the streak and trend logic needs is a monotonic day index so "yesterday" is a
    /// simple <c>-1</c> across month and year boundaries. <c>DateTime.Date</c> gives the day; the tick
    /// count divided by ticks-per-day gives the index. Centralising it keeps that arithmetic in one
    /// tested place instead of scattered subtractions.
    /// </remarks>
    public static class DayMath
    {
        /// <summary>A monotonic index for the calendar day of <paramref name="dt"/> (UTC date).</summary>
        public static int DayNumber(DateTime dt) => (int)(dt.ToUniversalTime().Date.Ticks / TimeSpan.TicksPerDay);

        /// <summary>Days from <paramref name="from"/> to <paramref name="to"/> (positive if to is later).</summary>
        public static int DaysBetween(DateTime from, DateTime to) => DayNumber(to) - DayNumber(from);
    }
}
