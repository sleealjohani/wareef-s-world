#nullable enable

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// The canonical station identifiers. Stringly-typed ids are error-prone, so they live here as
    /// constants — the scene validator checks that every station's id is one of these and that none
    /// is duplicated or empty.
    /// </summary>
    /// <remarks>
    /// The room is the navigation layer: every feature is a station on a piece of furniture, and this
    /// list <em>is</em> the app's feature set. If a feature is not here, it does not exist in the room,
    /// and by the project's first constraint it does not ship.
    /// </remarks>
    public static class StationIds
    {
        public const string StudyDesk = "study_desk"; // tasks + focus timer
        public const string Bed = "bed";              // rest / end-of-day
        public const string Wardrobe = "wardrobe";    // outfits (art-dependent, stubbed)
        public const string Window = "window";        // weather / time-of-day
        public const string Diary = "diary";          // the sensitive one
        public const string Bookshelf = "bookshelf";  // reserved alias for the diary nook

        /// <summary>Every known id, for validation.</summary>
        public static readonly string[] All =
        {
            StudyDesk, Bed, Wardrobe, Window, Diary, Bookshelf,
        };
    }
}
