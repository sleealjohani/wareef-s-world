#nullable enable
using System;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// The contract a UI panel fulfils so a station can open and close it without the gameplay
    /// assembly depending on the UI assembly.
    /// </summary>
    /// <remarks>
    /// This is the seam that keeps the dependency arrow pointing one way: UI knows about Gameplay
    /// (it renders station data), but Gameplay only knows this interface. Panels register themselves
    /// with <see cref="PanelService"/> under a station id at startup, and stations look them up by id.
    /// It also means a station can function against a fake panel in a play-mode test.
    /// </remarks>
    public interface IStationPanel
    {
        /// <summary>Show the panel for its station. <paramref name="onClosed"/> fires when it dismisses.</summary>
        void Open(Action onClosed);

        /// <summary>Programmatically close the panel (e.g. the approach was interrupted).</summary>
        void Close();

        bool IsOpen { get; }
    }

    /// <summary>Registry mapping station ids to their panels. Populated by UI, read by stations.</summary>
    public sealed class PanelService
    {
        private readonly System.Collections.Generic.Dictionary<string, IStationPanel> _panels = new();

        public void Register(string stationId, IStationPanel panel) => _panels[stationId] = panel;

        public IStationPanel? Resolve(string stationId)
            => _panels.TryGetValue(stationId, out var p) ? p : null;
    }
}
