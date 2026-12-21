using System;
using Spiral.Coop;
using UnityEngine;

namespace Spiral.Player
{
    /// <summary>
    /// Real rigidbody arrow: gravity arc, continuous collision, sticks
    /// into wood (parented to the hit body, so a shot crate carries the
    /// arrow), bounces/drops off stone and metal, cuts RopeTargets.
    /// Visual is the Sketchfab arrow mesh.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ArrowProjectile : MonoBehaviour
    {
        public float lifetime = 8f;

        public Vector3 Velocity => _rb != null ? _rb.linearVelocity : Vector3.zero;
        public bool HasHit { get; private set; }
        public bool Stuck { get; private set; }
        public string LastHitName { get; private set; }

        public event Action<Collision> OnHit;

        private Rigidbody _rb;
        private Collider _col;
        private float _age;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
        }

        public void Launch(Vector3 velocity, Collider ignore = null)
        {
            if (_rb == null) Awake();
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.linearDamping = 0f;
            _rb.WakeUp();
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = Vector3.zero;
            if (ignore != null && _col != null)
                Physics.IgnoreCollision(_col, ignore, true);
            // Spawn grace: arrow mesh collider overlaps floor/props at the
            // muzzle; enable collision once clear of the bow.
            if (_col != null) _col.enabled = false;
            _age = 0f;
            Orient();
        }

        private void FixedUpdate()
        {
            _age += Time.fixedDeltaTime;
            if (_col != null && !_col.enabled && _age > 0.18f && !Stuck) _col.enabled = true;
            if (_age > lifetime && !Stuck) { Destroy(gameObject); return; }
            if (!HasHit) Orient();
        }

        private void Orient()
        {
            Vector3 v = _rb.linearVelocity;
            if (v.sqrMagnitude > 0.04f)
                transform.rotation = Quaternion.LookRotation(v.normalized, Vector3.up);
        }

        private void OnTriggerEnter(Collider other)
        {
            var rope = other.GetComponentInParent<RopeTarget>();
            if (rope != null && !HasHit)
            {
                HasHit = true;
                LastHitName = other.name;
                rope.Cut();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Stuck) return;
            var other = collision.collider;
            if (other.GetComponentInParent<WeightedChildController>() != null)
                return; // never stick in a child
            HasHit = true;
            LastHitName = other.name;
            OnHit?.Invoke(collision);

            string matName = other.sharedMaterial != null
                ? other.sharedMaterial.name.ToLowerInvariant() : "";
            bool wood = matName.Contains("wood") ||
                        other.GetComponentInParent<PushableBody>() != null ||
                        other.name.ToLowerInvariant().Contains("crate") ||
                        other.name.ToLowerInvariant().Contains("cart");
            float speed = collision.relativeVelocity.magnitude;
            if (wood && speed > 2.5f)
            {
                // Stick: freeze into the wood, carried by its body.
                Stuck = true;
                Vector3 point = collision.GetContact(0).point;
                transform.position = point - transform.forward * 0.06f;
                _rb.isKinematic = true;
                _rb.useGravity = false;
                if (_col != null) _col.enabled = false;
                transform.SetParent(other.transform, true);
                Destroy(gameObject, 20f);
            }
            else
            {
                // Stone/metal: clatter and drop (physics keeps simulating).
                _rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 6f;
                Destroy(gameObject, 6f);
            }
        }
    }
}
