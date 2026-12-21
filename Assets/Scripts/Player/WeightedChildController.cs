using Spiral.Coop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Player
{
    /// <summary>
    /// Weighted miniature-child controller: acceleration/deceleration curves
    /// give inertia (no instant starts/stops), crouch-stealth speed, jump,
    /// ledge grab/climb stub, push/pull speed penalty stub.
    /// Animation comes only from downloaded Sketchfab clips via Animator
    /// params Speed (m/s), Crouch, Grounded. No procedural bobbing.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WeightedChildController : MonoBehaviour
    {
        [Header("Speeds (m/s, child is ~0.75-0.95 m)")]
        public float walkSpeed = 1.15f;
        public float runSpeed = 2.3f;
        public float crouchSpeed = 0.55f;
        public float pushPullSpeed = 0.45f;

        [Header("Weight / inertia")]
        [Tooltip("Horizontal acceleration toward target velocity (m/s^2).")]
        public float acceleration = 4.5f;
        [Tooltip("Deceleration when input released — lower = more slide.")]
        public float deceleration = 6.5f;
        public float turnSpeed = 500f; // deg/s, weighty but responsive
        [Tooltip("Yaw offset applied to the model child if the mesh forward differs from root forward.")]
        public float modelYawOffset = 0f;
        public Transform modelRoot;

        [Header("Jump / gravity")]
        public float jumpHeight = 0.42f;
        public float gravity = -16f;
        public float coyoteTime = 0.12f;

        [Header("Ledge grab (stub)")]
        public float ledgeReach = 0.35f;
        public float ledgeMaxHeight = 0.85f;

        [Header("Input")]
        public InputActionAsset inputActions; // Player map: Move/Jump/Crouch/Sprint

        private CharacterController _cc;
        private Animator _animator;
        private InputAction _move, _jump, _crouch, _sprint;
        private Vector3 _velocity;      // horizontal, world
        private float _verticalVel;
        private float _lastGroundedTime = -10f;
        private bool _hanging;
        private Vector3 _externalVel; // knockback / glide momentum, decays by drag
        private float _animSpeed;
        private float _animSpeedVel;
        private static int _nextPusherId = 1;
        private int _pusherId;
        private Vector3 _hangPoint;

        // Test hook: programmatic input for headless Play Mode smoke tests.
        private bool _testMode;
        private Vector2 _testMove;
        private bool _testJump, _testCrouch, _testSprint;

        // Tool hooks (bow aim slow, umbrella glide, co-op boost). Set by
        // tool components; defaults are neutral.
        [HideInInspector] public float speedMultiplier = 1f;
        [HideInInspector] public float maxFallSpeed = 999f;
        [HideInInspector] public Vector3 driftVelocity = Vector3.zero;

        public float CurrentSpeed => new Vector3(_velocity.x, 0f, _velocity.z).magnitude;
        public Vector3 HorizontalVelocity => _velocity + _externalVel;
        /// <summary>Add momentum (glide steering, knockback). Decays via drag.</summary>
        public void AddHorizontalVelocity(Vector3 delta) => _externalVel += delta;
        public void SetHorizontalVelocity(Vector3 v) { _velocity = v; _externalVel = Vector3.zero; }
        public float VerticalVelocity => _verticalVel;

        /// <summary>External vertical launch (co-op boost, bounce pads).</summary>
        public void Launch(float verticalVelocity)
        {
            _verticalVel = verticalVelocity;
            _lastGroundedTime = -10f;
        }
        public bool IsCrouching { get; private set; }
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public bool IsHanging => _hanging;
        public bool IsPushing { get; private set; }
        /// <summary>Handle currently grabbed (LN grammar: push/pull only
        /// while grabbing a designated handle).</summary>
        public PushHandle GrabbedHandle { get; private set; }
        public bool IsGrabbing => GrabbedHandle != null;
        private PushHandle _nearHandle;
        private bool _grabHeld, _grabWasHeld;
        private bool _testGrab;
        /// <summary>Test hook: hold/release the grab button.</summary>
        public void SetTestGrab(bool held) { _testMode = true; _testGrab = held; }

        public void SetTestInput(Vector2 move, bool jump = false, bool crouch = false, bool sprint = false)
        {
            _testMode = true;
            _testMove = move; _testJump = jump; _testCrouch = crouch; _testSprint = sprint;
        }
        public void ClearTestInput() => _testMode = false;

        /// <summary>Fire a tool/action animator trigger (BowShoot, Melee,
        /// Throw, Hit, Die...) if the controller defines it.</summary>
        public void PlayAction(string trigger)
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator == null) return;
            foreach (var p in _animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == trigger)
                { _animator.SetTrigger(trigger); return; }
        }

        public void SetAnimatorBool(string name, bool value)
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator == null) return;
            foreach (var p in _animator.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == name)
                { _animator.SetBool(name, value); return; }
        }

        private void Awake()
        {
            _pusherId = _nextPusherId++;
            _cc = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            if (inputActions != null)
            {
                var map = inputActions.FindActionMap("Player", false);
                if (map != null)
                {
                    _move = map.FindAction("Move", false);
                    _jump = map.FindAction("Jump", false);
                    _crouch = map.FindAction("Crouch", false);
                    _sprint = map.FindAction("Sprint", false);
                    map.Enable();
                }
            }
        }

        private void OnDisable()
        {
            if (inputActions != null)
                inputActions.FindActionMap("Player", false)?.Disable();
        }

        private void ReadInput(out Vector2 move, out bool jump, out bool crouch, out bool sprint)
        {
            if (_testMode)
            {
                move = _testMove; jump = _testJump; crouch = _testCrouch; sprint = _testSprint;
                return;
            }
            move = _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
            jump = _jump != null && _jump.WasPressedThisFrame();
            crouch = _crouch != null && _crouch.IsPressed();
            sprint = _sprint != null && _sprint.IsPressed();

            // Keyboard/gamepad fallback if the asset yields nothing.
            if (move.sqrMagnitude < 0.001f && Keyboard.current != null)
            {
                var k = Keyboard.current;
                move = new Vector2(
                    (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) -
                    (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f),
                    (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) -
                    (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f));
                jump |= k.spaceKey.wasPressedThisFrame;
                crouch |= k.leftCtrlKey.isPressed || k.cKey.isPressed;
                sprint |= k.leftShiftKey.isPressed;
            }
            if (move.sqrMagnitude < 0.001f && Gamepad.current != null)
            {
                move = Gamepad.current.leftStick.ReadValue();
                jump |= Gamepad.current.buttonSouth.wasPressedThisFrame;
                crouch |= Gamepad.current.buttonEast.isPressed;
                sprint |= Gamepad.current.leftStickButton.isPressed;
            }
            move = Vector2.ClampMagnitude(move, 1f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); // hitch-proof
            ReadInput(out Vector2 move, out bool jump, out bool crouch, out bool sprint);
            IsCrouching = crouch && _cc.isGrounded;

            if (_hanging)
            {
                UpdateHang(jump, move);
                UpdateAnimator();
                return;
            }

            // Diorama mapping: input X = along corridor (world X),
            // input Y = depth (world Z). Camera-relative refinement later.
            Vector3 wishDir = new Vector3(move.x, 0f, move.y);
            float maxSpeed = (IsCrouching ? crouchSpeed : (sprint ? runSpeed : walkSpeed)) * speedMultiplier;

            // --- Grab-handle system (LN grammar) ---
            _grabHeld = _testMode ? _testGrab
                : (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                  (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
            _nearHandle = FindNearHandle();
            if (_grabHeld && !_grabWasHeld && GrabbedHandle == null && _nearHandle != null)
                GrabbedHandle = _nearHandle;
            if (!_grabHeld) GrabbedHandle = null;
            _grabWasHeld = _grabHeld;
            UpdateGrabPrompt();

            IsPushing = false;
            Vector3 faceDir = wishDir;
            if (GrabbedHandle != null && GrabbedHandle.body != null)
            {
                // Hands on handle: face the object, move only along its
                // push axis. Forward input pushes, backward input pulls.
                Vector3 axis = GrabbedHandle.Axis;
                float along = Vector3.Dot(wishDir, axis);
                faceDir = axis; // always face object/handle, never reverse-walk
                maxSpeed = pushPullSpeed *
                    (GrabbedHandle.body.HasEnoughPushers ||
                     GrabbedHandle.body.requiredPushers <= 1 ? 1f : 0.18f);
                wishDir = axis * along;
                if (Mathf.Abs(along) > 0.05f)
                {
                    IsPushing = true;
                    GrabbedHandle.body.ApplyPush(_pusherId,
                        axis * Mathf.Sign(along), GrabbedHandle.GrabPoint);
                }
                // Stay glued to the handle (hands-on), slide with object.
                Vector3 anchor = GrabbedHandle.GrabPoint - axis * 0.34f;
                anchor.y = transform.position.y;
                Vector3 toAnchor = anchor - transform.position;
                if (toAnchor.magnitude > 0.02f)
                    _cc.Move(Vector3.ClampMagnitude(toAnchor, 0.85f * dt));
            }

            // --- Forward-only locomotion ---
            // Turn FIRST toward input, then move. Velocity is projected
            // onto facing: any component opposite facing is killed, and
            // speed scales with alignment, so the body can NEVER travel
            // backward relative to where it faces (no moonwalk/reverse).
            if (faceDir.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
                Quaternion newRot = Quaternion.RotateTowards(
                    transform.rotation, targetRot, turnSpeed * dt);
                // Carry velocity around with the turn: travel direction
                // rotates with the body, never sideways/backward.
                Quaternion delta = newRot * Quaternion.Inverse(transform.rotation);
                _velocity = delta * _velocity;
                transform.rotation = newRot;
            }
            float align = wishDir.sqrMagnitude > 0.001f
                ? Vector3.Dot(transform.forward, wishDir.normalized) : 1f;
            float speedScale = Mathf.Clamp01((align + 0.15f) / 1.15f);
            Vector3 targetVel = wishDir * (maxSpeed * speedScale);
            float rate = wishDir.sqrMagnitude > 0.001f ? acceleration : deceleration;
            _velocity = Vector3.MoveTowards(_velocity, targetVel, rate * dt);
            float fwdSpeed = Vector3.Dot(_velocity, transform.forward);
            if (fwdSpeed < 0f)
                _velocity -= transform.forward * fwdSpeed; // kill reverse
            if (modelRoot != null)
                modelRoot.localRotation = Quaternion.Euler(0f, modelYawOffset, 0f);

            // Gravity + jump with coyote time.
            if (_cc.isGrounded)
            {
                _lastGroundedTime = Time.time;
                if (_verticalVel < 0f) _verticalVel = -1.5f; // stick to ground
            }
            if (jump && Time.time - _lastGroundedTime <= coyoteTime && !IsCrouching)
            {
                _verticalVel = Mathf.Sqrt(2f * -gravity * jumpHeight);
                _lastGroundedTime = -10f;
            }
            _verticalVel += gravity * dt;
            if (_verticalVel < -maxFallSpeed) _verticalVel = -maxFallSpeed; // umbrella glide

            // Ledge grab stub: airborne, moving into a ledge lip.
            if (!_cc.isGrounded && _verticalVel < 1f && TryGrabLedge(wishDir))
            {
                UpdateAnimator();
                return;
            }

            float drag = _cc.isGrounded ? 6f : 0.55f; // air drag under umbrella
            _externalVel = Vector3.MoveTowards(_externalVel, Vector3.zero,
                drag * _externalVel.magnitude * dt + 0.02f * dt);
            Vector3 motion = _velocity + _externalVel + driftVelocity + Vector3.up * _verticalVel;
            _cc.Move(motion * dt);
            UpdateAnimator();
        }

        private PushHandle FindNearHandle()
        {
            PushHandle best = null; float bestD = float.MaxValue;
            foreach (var h in FindObjectsByType<PushHandle>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(transform.position, h.GrabPoint);
                if (d < h.grabRadius && d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        private bool _promptShown;
        private void UpdateGrabPrompt()
        {
            var ui = Spiral.UI.InGameUI.Instance;
            if (ui == null) return;
            bool show = _nearHandle != null && GrabbedHandle == null;
            if (show && !_promptShown) { ui.ShowPrompt("Hold E - grab handle"); _promptShown = true; }
            else if (!show && _promptShown) { ui.HidePrompt(); _promptShown = false; }
        }

        private PushableBody DetectPushable(Vector3 wishDir, out Vector3 point)
        {
            point = transform.position + Vector3.up * 0.35f;
            if (wishDir.sqrMagnitude < 0.001f) return null;
            Vector3 origin = transform.position + Vector3.up * 0.25f;
            var hits = Physics.SphereCastAll(origin, 0.14f, wishDir.normalized,
                0.4f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                point = hit.point;
                return hit.collider.GetComponentInParent<PushableBody>();
            }
            return null;
        }

        /// <summary>Real contact physics: walking into a rigidbody shoves
        /// it at the contact point (torque included), scaled by mass.</summary>
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic) return;
            if (hit.moveDirection.y < -0.3f) return; // standing on it
            // LN grammar: bumping moves NOTHING. Only a grabbed handle
            // applies force (see Update). Non-pushable props are static.
            return;
        }

        private bool TryGrabLedge(Vector3 wishDir)
        {
            if (wishDir.sqrMagnitude < 0.001f) return false;
            Vector3 dir = wishDir.normalized;
            Vector3 chest = transform.position + Vector3.up * ledgeMaxHeight;
            // Wall ahead at chest height, empty above it => ledge lip.
            if (!Physics.Raycast(chest, dir, ledgeReach, ~0, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 above = chest + Vector3.up * 0.25f;
            if (Physics.Raycast(above, dir, ledgeReach, ~0, QueryTriggerInteraction.Ignore))
                return false;
            _hanging = true;
            _hangPoint = transform.position;
            _velocity = Vector3.zero;
            _verticalVel = 0f;
            return true;
        }

        private void UpdateHang(bool jump, Vector2 move)
        {
            if (jump || move.y > 0.5f) // climb up onto the ledge
            {
                _hanging = false;
                Vector3 fwd = transform.forward;
                _cc.enabled = false;
                transform.position = _hangPoint + fwd * 0.3f + Vector3.up * ledgeMaxHeight;
                _cc.enabled = true;
                _verticalVel = 0f;
            }
            else if (move.y < -0.5f) // drop
            {
                _hanging = false;
                _verticalVel = 0f;
            }
        }

        private void UpdateAnimator()
        {
            if (_animator == null) return;
            float groundSpeed = Mathf.Max(0f,
                Vector3.Dot(HorizontalVelocity, transform.forward));
            _animSpeed = Mathf.SmoothDamp(_animSpeed, groundSpeed,
                ref _animSpeedVel, 0.12f);
            _animator.SetFloat("Speed", _animSpeed);
            // Foot-planting: clips are in-place seamless loops (Blender
            // root-drift removed 2026-12-21). Natural stride speeds at
            // child scale measured from Mixamo cycles: walk 0.80 m/s,
            // run 1.66 m/s, sneak 0.98 m/s, push 0.30 m/s. Scale playback
            // so stride rate matches actual ground speed (no foot slide).
            float nominal;
            if (IsPushing) nominal = 0.30f;
            else if (IsCrouching) nominal = 0.98f;
            else nominal = Mathf.Lerp(0.80f, 1.66f,
                Mathf.InverseLerp(walkSpeed, runSpeed, _animSpeed));
            float ratio = groundSpeed > 0.08f
                ? Mathf.Clamp(groundSpeed / nominal, 0.5f, 1.6f) : 1f;
            _animator.speed = Mathf.Lerp(_animator.speed, ratio, 0.25f);
            SetAnimatorBool("Pushing", IsPushing);
            _animator.SetFloat("VerticalSpeed", _verticalVel);
            _animator.SetBool("Crouch", IsCrouching);
            _animator.SetBool("Grounded", _cc.isGrounded);
        }
    }
}
