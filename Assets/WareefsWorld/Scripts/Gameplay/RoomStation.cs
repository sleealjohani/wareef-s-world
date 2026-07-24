#nullable enable
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// A point of interaction on a piece of furniture — the room's unit of navigation.
    /// </summary>
    /// <remarks>
    /// Every feature in the app is a station: there is no menu that duplicates one. A station knows
    /// where the character should stand to use it (<see cref="ApproachPoint"/>), what verb to show
    /// ("Sit", "Open"), whether it is currently available, and which panel it opens. It deliberately
    /// does not know <em>how</em> the panel is drawn — that is the UI's job, reached through the
    /// <see cref="PanelService"/> by id. Availability is surfaced, never silent: a locked station
    /// shows a muted state and gives a reason when tapped rather than doing nothing.
    /// </remarks>
    public class RoomStation : MonoBehaviour
    {
        [SerializeField, RequiredField("Unique id; must be one of StationIds.All")]
        private string _stationId = string.Empty;

        [SerializeField] private string _displayName = "Station";
        [SerializeField] private string _verb = "Use";

        [SerializeField, RequiredField("Where the character stands to use this station")]
        private Transform? _approachPoint;

        [SerializeField, Tooltip("Anchor the station camera frames on.")]
        private Transform? _cameraAnchor;

        [SerializeField] private bool _available = true;
        [SerializeField] private string _unavailableReason = string.Empty;

        public string StationId => _stationId;
        public string DisplayName => _displayName;
        public string Verb => _verb;
        public Transform ApproachPoint => _approachPoint != null ? _approachPoint : transform;
        public Transform CameraAnchor => _cameraAnchor != null ? _cameraAnchor : transform;
        public bool IsAvailable => _available;
        public string UnavailableReason => _unavailableReason;

        private PanelService? _panels;
        private bool _focused;

        /// <summary>Injected at build time so the station can open its panel by id.</summary>
        public void Configure(PanelService panels) => _panels = panels;

        /// <summary>Runtime configuration used when a station is created procedurally.</summary>
        public void Initialize(string id, string displayName, string verb, Transform approach, Transform cameraAnchor)
        {
            _stationId = id;
            _displayName = displayName;
            _verb = verb;
            _approachPoint = approach;
            _cameraAnchor = cameraAnchor;
        }

        public void SetAvailability(bool available, string reason = "")
        {
            _available = available;
            _unavailableReason = reason;
        }

        /// <summary>Called by the detector when this station gains or loses highlight focus.</summary>
        public virtual void SetFocused(bool focused)
        {
            _focused = focused;
        }

        public bool IsFocused => _focused;

        /// <summary>
        /// The player committed to this station. Base behaviour opens the registered panel; specific
        /// stations override to add their own approach effects (a chair pull-out, a lamp flick).
        /// </summary>
        public virtual void Activate(System.Action onClosed)
        {
            if (!_available)
            {
                Log.Info($"Station '{_stationId}' unavailable: {_unavailableReason}");
                Services.TryGet<EventBus>()?.Publish(new StationClosed(_stationId));
                onClosed();
                return;
            }

            var panel = _panels?.Resolve(_stationId);
            if (panel == null)
            {
                Log.Warn($"No panel registered for station '{_stationId}'.");
                onClosed();
                return;
            }

            Services.TryGet<EventBus>()?.Publish(new StationOpened(_stationId));
            panel.Open(() =>
            {
                Services.TryGet<EventBus>()?.Publish(new StationClosed(_stationId));
                onClosed();
            });
        }
    }
}
