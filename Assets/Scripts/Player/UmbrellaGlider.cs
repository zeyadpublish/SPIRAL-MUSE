using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Player
{
    /// <summary>
    /// Umbrella glider, drag physics edition: the open Sketchfab canopy
    /// is held overhead (handle anchored to the hand bone, canopy kept
    /// upright with input sway). Descent is capped by canopy drag to a
    /// terminal velocity; horizontal motion is ONLY the momentum you
    /// jumped with plus gentle steering — no self-propelled forward dash.
    /// Landing folds the umbrella closed.
    /// </summary>
    public class UmbrellaGlider : MonoBehaviour
    {
        [Header("Visuals (Sketchfab CORE_Tool_Umbrella)")]
        public GameObject openVisual;
        public GameObject closedVisual;
        [Tooltip("Root that gets positioned/tilted (parent of open+closed).")]
        public Transform visualRoot;
        [Tooltip("Hand bone the handle anchors to (optional).")]
        public Transform handAnchor;

        [Header("Drag physics")]
        [Tooltip("Terminal descent speed under canopy (m/s).")]
        public float terminalFallSpeed = 1.2f;
        [Tooltip("Steering acceleration from input while gliding (m/s^2).")]
        public float steerAcceleration = 0.85f;
        [Tooltip("Max horizontal speed the canopy can sustain (m/s).")]
        public float maxGlideSpeed = 1.7f;
        public float openTime = 0.28f;

        public bool IsGliding { get; private set; }
        public event Action<bool> OnGlideChanged;

        private WeightedChildController _controller;
        private bool _testHold;
        private Vector2 _testSteer;
        private float _openAmount; // 0 closed .. 1 open
        private Vector3 _visualBaseScale = Vector3.one;
        private Quaternion _visualBaseRot = Quaternion.identity;

        private void Awake()
        {
            _controller = GetComponent<WeightedChildController>();
            if (visualRoot != null)
            {
                _visualBaseScale = visualRoot.localScale;
                _visualBaseRot = visualRoot.localRotation;
            }
            SetVisuals(false);
        }

        /// <summary>Programmatic hold for tests / AI companion.</summary>
        public void SetHold(bool hold) => _testHold = hold;
        public void SetSteer(Vector2 steer) => _testSteer = steer;

        private void SetVisuals(bool open)
        {
            if (openVisual != null) openVisual.SetActive(open);
            if (closedVisual != null) closedVisual.SetActive(!open);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool hold = _testHold ||
                (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
            bool canGlide = _controller != null && !_controller.IsGrounded &&
                            _controller.VerticalVelocity < 0.5f;
            bool glide = hold && canGlide;
            if (visualRoot != null)
                visualRoot.gameObject.SetActive(hold || glide);

            if (glide != IsGliding)
            {
                IsGliding = glide;
                SetVisuals(glide);
                OnGlideChanged?.Invoke(glide);
                if (!glide && _controller != null)
                    _controller.maxFallSpeed = 999f;
            }

            // Canopy opens/folds with a quick scale bloom.
            _openAmount = Mathf.MoveTowards(_openAmount, IsGliding ? 1f : 0f,
                dt / Mathf.Max(0.05f, openTime));
            if (visualRoot != null)
            {
                float s = Mathf.Lerp(0.25f, 1f, _openAmount);
                visualRoot.localScale = new Vector3(
                    _visualBaseScale.x * s, _visualBaseScale.y,
                    _visualBaseScale.z * s);
            }

            if (_controller == null) return;
            if (IsGliding)
            {
                // Drag: cap descent at terminal velocity (approach, not snap).
                _controller.maxFallSpeed = terminalFallSpeed;
                // Steering only: input accelerates gently, momentum decays
                // by air drag in the controller. No forward auto-drift.
                Vector2 steer = _testSteer;
                if (steer.sqrMagnitude < 0.001f && Keyboard.current != null)
                {
                    var k = Keyboard.current;
                    steer = new Vector2(
                        (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f),
                        (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f));
                }
                if (steer.sqrMagnitude > 0.001f &&
                    _controller.HorizontalVelocity.magnitude < maxGlideSpeed)
                {
                    Vector3 accel = new Vector3(steer.x, 0f, steer.y).normalized
                                    * steerAcceleration * dt;
                    _controller.AddHorizontalVelocity(accel);
                }
                _controller.driftVelocity = Vector3.zero;
            }
        }

        private void LateUpdate()
        {
            if (visualRoot == null) return;
            // Handle in hand, canopy overhead and upright with sway from
            // horizontal velocity + steering tilt.
            // Canopy center above the head; the handle (built into the
            // visual, extending below its origin) reaches toward the hand.
            visualRoot.position = transform.position + Vector3.up * 1.05f
                + transform.forward * 0.05f;
        }
    }
}
