#nullable enable
using UnityEngine;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// A hand-rolled SmoothDamp follow camera with manual wall collision.
    /// </summary>
    /// <remarks>
    /// This is the deliberately plain baseline the camera work package replaces with Cinemachine. It
    /// works — it follows the character and pulls in when a wall would clip — but it is characterless:
    /// one damping value for everything, no look-ahead, no dead zone, a hard SphereCast pull-in that
    /// can pop. Keeping it here (rather than starting from nothing) makes the Cinemachine port a real
    /// before/after, and guarantees the game is navigable even before that port lands.
    /// </remarks>
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private Transform? _target;
        [SerializeField] private Vector3 _offset = new(0f, 3.2f, -3.4f);
        [SerializeField] private float _followSmooth = 0.25f;
        [SerializeField] private float _collisionRadius = 0.25f;
        [SerializeField] private LayerMask _collisionMask = ~0;

        private Vector3 _velocity;
        private Camera? _camera;

        public void SetTarget(Transform target) => _target = target;

        private void Awake() => _camera = GetComponent<Camera>();

        private void LateUpdate()
        {
            if (_target == null) return;

            Vector3 desired = _target.position + _offset;

            // Pull in if a wall sits between the target and the desired camera position.
            Vector3 pivot = _target.position + Vector3.up * 1.2f;
            Vector3 dir = desired - pivot;
            float dist = dir.magnitude;
            if (dist > 0.001f &&
                Physics.SphereCast(pivot, _collisionRadius, dir.normalized, out RaycastHit hit, dist, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                desired = pivot + dir.normalized * Mathf.Max(0.4f, hit.distance - _collisionRadius);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _followSmooth);
            transform.LookAt(pivot);
        }
    }
}
