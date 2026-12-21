using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Player
{
    /// <summary>
    /// Archer's bow: hold aim (movement slows, character faces aim),
    /// release to loose a physical arrow (Sketchfab arrow mesh clone,
    /// gravity arc) that cuts RopeTargets / hits distant switches.
    /// No bow draw/aim animation clip exists yet in the Sketchfab set —
    /// the bow visual pitches with aim; character clip gap is tracked.
    /// Network-ready: plain component + events, no singletons.
    /// </summary>
    public class BowTool : MonoBehaviour
    {
        [Header("Visuals (Sketchfab CORE_Tool_BowArrow)")]
        public Transform bowVisual;
        [Tooltip("Inactive arrow mesh cloned per shot.")]
        public GameObject arrowTemplate;
        public Transform muzzle;

        [Header("Tuning")]
        public float arrowSpeed = 13f;
        public float aimSpeedMultiplier = 0.35f;
        public float cooldown = 0.45f;

        public bool IsAiming { get; private set; }
        public Vector3 AimDirection { get; private set; } = Vector3.right;
        public int ArrowsShot { get; private set; }
        public ArrowProjectile LastArrow { get; private set; }
        public string LastArrowHit { get; private set; }

        public event Action<ArrowProjectile> OnShot;

        private WeightedChildController _controller;
        private float _nextShotTime;
        private bool _testAim;
        private Vector3 _testAimDir = Vector3.right;

        private void Awake() => _controller = GetComponent<WeightedChildController>();

        /// <summary>Programmatic aim for tests / AI companion.</summary>
        public void SetAim(bool aiming, Vector3 direction)
        {
            _testAim = aiming;
            if (direction.sqrMagnitude > 0.001f) _testAimDir = direction.normalized;
        }

        public bool Shoot()
        {
            if (arrowTemplate == null || Time.time < _nextShotTime) return false;
            _nextShotTime = Time.time + cooldown;
            Vector3 origin = muzzle != null
                ? muzzle.position
                : transform.position + Vector3.up * 0.55f + AimDirection * 0.25f;
            var arrow = Instantiate(arrowTemplate, origin,
                Quaternion.LookRotation(AimDirection, Vector3.up));
            arrow.SetActive(true);
            var proj = arrow.GetComponent<ArrowProjectile>();
            if (proj == null) proj = arrow.AddComponent<ArrowProjectile>();
            proj.Launch(AimDirection * arrowSpeed, GetComponent<Collider>());
            LastArrow = proj;
            proj.OnHit += h => LastArrowHit = h.collider.name;
            ArrowsShot++;
            OnShot?.Invoke(proj);
            return true;
        }

        private void Update()
        {
            bool aimInput = _testAim;
            Vector3 dir = _testAimDir;
            if (!_testAim && Mouse.current != null)
            {
                aimInput = Mouse.current.rightButton.isPressed;
                if (aimInput)
                {
                    // Aim along facing with slight pitch from mouse Y is a
                    // later refinement; diorama aim is mostly horizontal.
                    dir = transform.forward;
                    if (Mouse.current.leftButton.wasPressedThisFrame) Shoot();
                }
            }

            IsAiming = aimInput;
            if (IsAiming)
            {
                AimDirection = dir.normalized;
                if (_controller != null) _controller.speedMultiplier = aimSpeedMultiplier;
                Vector3 flat = new Vector3(AimDirection.x, 0f, AimDirection.z);
                if (flat.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                if (bowVisual != null)
                {
                    float pitch = -Mathf.Asin(Mathf.Clamp(AimDirection.y, -1f, 1f)) * Mathf.Rad2Deg;
                    bowVisual.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
            }
            else if (_controller != null && _controller.speedMultiplier == aimSpeedMultiplier)
            {
                _controller.speedMultiplier = 1f;
            }
        }
    }
}
