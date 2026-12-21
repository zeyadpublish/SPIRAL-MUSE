using System.Collections.Generic;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Real rigidbody pushable: mass/friction come from the Rigidbody and
    /// its PhysicsMaterial. Heavy objects need two children pushing at
    /// once — a lone pusher strains (object barely creeps) instead of
    /// sliding it like a hockey puck. Forces are applied in FixedUpdate
    /// so they are continuous regardless of render frame rate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PushableBody : MonoBehaviour
    {
        [Tooltip("Children required to move this at full push speed.")]
        public int requiredPushers = 1;
        [Tooltip("Push force (N) one child can apply at the contact point.")]
        public float pushForcePerChild = 150f;

        private Rigidbody _rb;
        private struct Push { public Vector3 dir; public Vector3 point; public float seen; }
        private readonly Dictionary<int, Push> _pushes = new Dictionary<int, Push>();

        public Rigidbody Body => _rb;
        public int ActivePushers => _pushes.Count;
        public bool HasEnoughPushers => _pushes.Count >= requiredPushers;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.sleepThreshold = 0.05f;
        }

        /// <summary>Called by a child controller while it pushes into us.</summary>
        public void ApplyPush(int pusherId, Vector3 direction, Vector3 contactPoint)
        {
            _pushes[pusherId] = new Push
            {
                dir = direction.normalized,
                point = contactPoint,
                seen = Time.time
            };
            _rb.WakeUp();
        }

        private void FixedUpdate()
        {
            var stale = new List<int>();
            foreach (var kv in _pushes)
                if (Time.time - kv.Value.seen > 0.25f) stale.Add(kv.Key);
            foreach (var id in stale) _pushes.Remove(id);
            if (_pushes.Count == 0) return;

            // Cap push speed to child pace — heavy things lumber.
            Vector3 hv = _rb.linearVelocity; hv.y = 0f;
            if (hv.magnitude > 0.6f)
            {
                hv = hv.normalized * 0.6f;
                _rb.linearVelocity = new Vector3(hv.x, _rb.linearVelocity.y, hv.z);
            }
            float scale = HasEnoughPushers ? 1f : 0.12f; // strain creep
            foreach (var kv in _pushes)
                _rb.AddForceAtPosition(kv.Value.dir * pushForcePerChild * scale,
                    kv.Value.point, ForceMode.Force);
        }
    }
}
