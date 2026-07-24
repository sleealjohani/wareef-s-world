#nullable enable
using System.Collections.Generic;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// Chooses which station the player is "aimed at", blending how near it is with how directly the
    /// character faces it.
    /// </summary>
    /// <remarks>
    /// The score is <c>lerp(proximity, facing, 0.55)</c> — facing weighs slightly more than distance,
    /// because in a small room almost everything is near and orientation is the clearer signal of
    /// intent. The subtle part is stability: without hysteresis the highlight flickers when the player
    /// stands between the desk and the chair. A candidate must beat the <em>current</em> focus by a
    /// margin (<see cref="FocusHysteresis"/>) before it steals focus, so a tie resolves to "leave it
    /// where it is" rather than strobing. Focus changes publish <see cref="StationFocusChanged"/> so
    /// the prompt and outline react without polling.
    /// </remarks>
    public sealed class InteractionDetector : MonoBehaviour
    {
        [SerializeField] private float _maxRange = 2.2f;
        [SerializeField, Range(0f, 1f)] private float _facingWeight = 0.55f;

        /// <summary>Fraction by which a challenger must beat the incumbent to take focus.</summary>
        [SerializeField, Range(0f, 0.5f)] private float _focusHysteresis = 0.15f;

        public float FocusHysteresis => _focusHysteresis;

        private readonly List<RoomStation> _stations = new();
        private RoomStation? _focused;
        private EventBus? _bus;

        public RoomStation? Focused => _focused;

        private void Awake() => _bus = Services.TryGet<EventBus>();

        public void Register(RoomStation station)
        {
            if (!_stations.Contains(station)) _stations.Add(station);
        }

        public void Clear()
        {
            _stations.Clear();
            _focused = null;
        }

        /// <summary>
        /// Re-evaluate focus given the character's position and forward direction. Cheap enough to run
        /// every frame, but the caller may throttle it; the result only changes on a real transition.
        /// </summary>
        public void Evaluate(Vector3 characterPos, Vector3 characterForward)
        {
            RoomStation? best = null;
            float bestScore = 0f;

            foreach (var station in _stations)
            {
                float score = Score(station, characterPos, characterForward);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = station;
                }
            }

            // Nothing in range: drop focus.
            if (best == null || bestScore <= 0f)
            {
                SetFocus(null);
                return;
            }

            // Incumbent keeps focus unless a challenger clears the hysteresis margin.
            if (_focused != null && best != _focused)
            {
                float incumbent = Score(_focused, characterPos, characterForward);
                if (bestScore < incumbent * (1f + _focusHysteresis))
                    return; // challenger not decisively better — hold steady
            }

            SetFocus(best);
        }

        private float Score(RoomStation station, Vector3 pos, Vector3 forward)
        {
            Vector3 to = station.ApproachPoint.position - pos;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > _maxRange) return 0f;

            float proximity = 1f - Mathf.Clamp01(dist / _maxRange);
            float facing = 0.5f;
            if (dist > 0.01f)
                facing = Mathf.Clamp01(Vector3.Dot(forward.normalized, to.normalized) * 0.5f + 0.5f);

            // An unavailable station can still take focus (so its muted state and reason show),
            // but at a discount so an available neighbour wins ties.
            float availability = station.IsAvailable ? 1f : 0.75f;
            return Mathf.Lerp(proximity, facing, _facingWeight) * availability;
        }

        private void SetFocus(RoomStation? next)
        {
            if (next == _focused) return;

            var previous = _focused;
            previous?.SetFocused(false);
            next?.SetFocused(true);
            _focused = next;

            _bus?.Publish(new StationFocusChanged(previous?.StationId, next?.StationId));
        }
    }
}
