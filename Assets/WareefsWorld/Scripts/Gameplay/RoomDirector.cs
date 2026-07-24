#nullable enable
using UnityEngine;
using UnityEngine.EventSystems;
using WareefsWorld.Core;
using WareefsWorld.Platform;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// The room's traffic controller: turns taps into movement, drives the interaction detector, and
    /// commits the character to a station once it arrives.
    /// </summary>
    /// <remarks>
    /// The interaction flow lives here so the pieces stay dumb: <see cref="PlayerController"/> only
    /// knows how to walk, <see cref="RoomStation"/> only knows how to open its panel, and this class
    /// decides <em>when</em>. Two behaviours matter for feel. Approach is interruptible — tapping
    /// elsewhere mid-walk cancels the pending station cleanly rather than opening it on arrival. And a
    /// floor tap only ripples when it actually lands on walkable floor; a wall tap is a silent no-op,
    /// never a false confirmation.
    /// </remarks>
    public sealed class RoomDirector : MonoBehaviour
    {
        [SerializeField] private float _stationTriggerDistance = 0.35f;

        private Camera _camera = null!;
        private PlayerController _player = null!;
        private InteractionDetector _detector = null!;
        private IHapticService? _haptics;

        private RoomStation? _pendingStation;
        private bool _inStation;

        // Reused across taps so ray classification allocates nothing on the hot path.
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        public void Configure(Camera cam, PlayerController player, InteractionDetector detector,
            IHapticService? haptics)
        {
            _camera = cam;
            _player = player;
            _detector = detector;
            _haptics = haptics;
            _player.Arrived += OnArrived;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.Arrived -= OnArrived;
        }

        private void Update()
        {
            // Keep focus current for the highlight/prompt, using the character's facing.
            _detector.Evaluate(_player.transform.position, _player.transform.forward);

            if (_inStation) return; // panel is open; the room ignores taps until it closes

            if (TouchInput.TryGetTap(out Vector2 screen))
                HandleTap(screen);
        }

        private void HandleTap(Vector2 screen)
        {
            if (IsPointerOverUi(screen)) return;

            Ray ray = _camera.ScreenPointToRay(screen);
            int count = Physics.RaycastNonAlloc(ray, _hits, 20f, ~0, QueryTriggerInteraction.Collide);
            if (count == 0) return;

            // Classify hits by component, nearest-first, so a station wins over the floor behind it.
            RoomStation? station = null;
            float stationDist = float.MaxValue;
            bool floorHit = false;
            Vector3 floorPoint = default;
            float floorDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var h = _hits[i];
                var s = h.collider.GetComponentInParent<RoomStation>();
                if (s != null && h.distance < stationDist) { station = s; stationDist = h.distance; }
                if (h.collider.GetComponent<FloorMarker>() != null && h.distance < floorDist)
                {
                    floorHit = true; floorPoint = h.point; floorDist = h.distance;
                }
            }

            if (station != null && stationDist <= floorDist)
            {
                ApproachStation(station);
                return;
            }

            if (floorHit)
            {
                _pendingStation = null; // tapping the floor cancels any pending station (interruptible)
                _player.MoveTo(floorPoint);
                TapRipple.Spawn(floorPoint + Vector3.up * 0.02f);
            }
            // A wall tap or miss: intentionally nothing. Silence beats a fake confirmation.
        }

        private void ApproachStation(RoomStation station)
        {
            _pendingStation = station;
            Transform ap = station.ApproachPoint;
            _player.MoveTo(ap.position, ap.rotation);
            TapRipple.Spawn(ap.position + Vector3.up * 0.02f);
        }

        private void OnArrived(Vector3 position)
        {
            Services.TryGet<EventBus>()?.Publish(new PlayerArrived(position, _pendingStation?.StationId));

            if (_pendingStation == null) return;

            // Guard against arriving somewhere no longer next to the station (interrupted then re-tapped).
            float d = Vector3.Distance(position, _pendingStation.ApproachPoint.position);
            if (d > _stationTriggerDistance)
            {
                _pendingStation = null;
                return;
            }

            _haptics?.Play(HapticKind.LightImpact);
            var station = _pendingStation;
            _pendingStation = null;
            _inStation = true;
            station.Activate(onClosed: () => _inStation = false);
        }

        private static bool IsPointerOverUi(Vector2 screen)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = screen };
            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data, results);
            return results.Count > 0;
        }
    }
}
