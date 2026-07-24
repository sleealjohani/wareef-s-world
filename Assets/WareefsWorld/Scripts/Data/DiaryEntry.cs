#nullable enable
using System;

namespace WareefsWorld.Data
{
    /// <summary>A mood on a five-point scale. Numeric so <see cref="DiaryRepository.MoodTrend"/> can average.</summary>
    public enum Mood
    {
        Rough = 1,
        Low = 2,
        Okay = 3,
        Good = 4,
        Bright = 5,
    }

    /// <summary>
    /// One diary entry. The most sensitive object in the app.
    /// </summary>
    /// <remarks>
    /// This type is intentionally plain data — the sensitivity lives in how it is handled, not in
    /// the shape. Entries are only ever held by <see cref="DiaryRepository"/>, which keeps them
    /// encrypted at rest, requires Face ID before decrypt, and drops them from memory on background.
    /// Nothing here may be copied into an analytics payload; there is no telemetry field by design,
    /// and none may be added. If you find yourself passing a <see cref="DiaryEntry"/> anywhere near
    /// the analytics layer, that is the bug.
    /// </remarks>
    [Serializable]
    public sealed class DiaryEntry
    {
        public string Id;
        public string Body;
        public Mood Mood;

        /// <summary>Authored date in UTC ticks. History and the mood chart order by this.</summary>
        public long TimestampUtcTicks;

        public DiaryEntry()
        {
            Id = Guid.NewGuid().ToString("N");
            Body = string.Empty;
            Mood = Mood.Okay;
            TimestampUtcTicks = DateTime.UtcNow.Ticks;
        }

        public DateTime TimestampUtc => new(TimestampUtcTicks, DateTimeKind.Utc);

        /// <summary>The UTC calendar day (time stripped). Used to group and order the trend chart.</summary>
        public DateTime DateUtc => TimestampUtc.Date;
    }
}
