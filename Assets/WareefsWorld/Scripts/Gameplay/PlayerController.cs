#nullable enable
using System;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// Moves the character toward a destination and reports arrival.
    /// </summary>
    /// <remarks>
    /// This is the hand-rolled baseline the movement work package upgrades: it walks in a straight
    /// line via a <see cref="CharacterController"/>, turning to face travel and easing the last half
    /// metre so it settles rather than stops dead. It intentionally has no path-finding yet — it will
    /// walk into furniture — because the NavMesh layer is added deliberately on top of this feel, not
    /// as a replacement for it. Motion stays on the CharacterController so the character keeps its
    /// weight; a NavMeshAgent only ever supplies the <em>path</em>.
    /// </remarks>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 1.6f;      // gentle, room-scale pace
        [SerializeField] private float _turnSpeed = 540f;      // deg/sec
        [SerializeField] private float _arriveRadius = 0.08f;
        [SerializeField] private float _easeDistance = 0.5f;   // start decelerating this far out
        [SerializeField] private float _gravity = -9.81f;

        private CharacterController _cc = null!;
        private Vector3 _destination;
        private bool _hasDestination;
        private float _verticalVelocity;
        private Quaternion? _faceOnArrive;

        /// <summary>Fires when the character settles at its destination. Argument is the arrival point.</summary>
        public event Action<Vector3>? Arrived;

        public bool IsMoving => _hasDestination;
        public float NormalizedSpeed { get; private set; } // 0..1, for the locomotion blend

        private void Awake() => _cc = GetComponent<CharacterController>();

        /// <summary>
        /// Send the character to <paramref name="point"/>. If <paramref name="faceOnArrive"/> is set,
        /// the character rotates to that orientation as it settles — used so it faces a station.
        /// </summary>
        public void MoveTo(Vector3 point, Quaternion? faceOnArrive = null)
        {
            _destination = point;
            _hasDestination = true;
            _faceOnArrive = faceOnArrive;
        }

        /// <summary>Abandon the current move without arriving — used when an approach is interrupted.</summary>
        public void Stop()
        {
            _hasDestination = false;
            NormalizedSpeed = 0f;
        }

        private void Update()
        {
            ApplyGravity();

            if (!_hasDestination)
            {
                NormalizedSpeed = Mathf.MoveTowards(NormalizedSpeed, 0f, Time.deltaTime * 4f);
                _cc.Move(new Vector3(0, _verticalVelocity, 0) * Time.deltaTime);
                SettleFacing();
                return;
            }

            Vector3 flat = _destination - transform.position;
            flat.y = 0f;
            float distance = flat.magnitude;

            if (distance <= _arriveRadius)
            {
                _hasDestination = false;
                NormalizedSpeed = 0f;
                Arrived?.Invoke(transform.position);
                return;
            }

            // Ease the final approach on a smooth curve so the stop reads as deliberate.
            float speedScale = distance < _easeDistance
                ? Mathf.SmoothStep(0.15f, 1f, distance / _easeDistance)
                : 1f;
            float speed = _moveSpeed * speedScale;
            NormalizedSpeed = speed / _moveSpeed;

            Vector3 dir = flat.normalized;
            FaceDirection(dir);

            Vector3 motion = dir * speed;
            motion.y = _verticalVelocity;
            _cc.Move(motion * Time.deltaTime);
        }

        private void SettleFacing()
        {
            if (_faceOnArrive is { } target)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * Time.deltaTime);
                if (Quaternion.Angle(transform.rotation, target) < 0.5f) _faceOnArrive = null;
            }
        }

        private void FaceDirection(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            var target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * Time.deltaTime);
        }

        private void ApplyGravity()
        {
            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -1f;
            else _verticalVelocity += _gravity * Time.deltaTime;
        }
    }
}
