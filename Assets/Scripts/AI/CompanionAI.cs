using Spiral.Coop;
using Spiral.Player;
using UnityEngine;

namespace Spiral.AI
{
    /// <summary>
    /// Solo-mode AI companion: follows the human player by driving its own
    /// WeightedChildController with synthetic input (same weighted movement
    /// + Mixamo clips as a human partner), catches up by teleport when left
    /// far behind, waits at puzzle points, answers Callout by coming to the
    /// player, crouches when the player crouches, and can boost / be
    /// boosted via CoopBoost. Steering is corridor/rail friendly: seek the
    /// follow point behind the player, stop inside the comfort radius.
    /// </summary>
    [RequireComponent(typeof(WeightedChildController))]
    public class CompanionAI : MonoBehaviour
    {
        public enum State { Follow, WaitAtPuzzle, ComeToPlayer, Boosting }

        [Header("Follow")]
        public Transform player;
        public float followDistance = 1.1f;   // comfort radius behind player
        public float runDistance = 2.2f;      // beyond this, sprint
        public float teleportDistance = 14f;  // catch-up teleport threshold
        public float arriveRadius = 0.45f;

        [Header("Puzzle wait")]
        public Transform puzzleWaitPoint;

        public State CurrentState { get; private set; } = State.Follow;
        public int Teleports { get; private set; }
        public int CalloutsAnswered { get; private set; }
        public float DistanceToPlayer =>
            player == null ? -1f : Vector3.Distance(transform.position, player.position);

        [Header("LN3 grammar: posture copy + hand-hold sync")]
        public float crouchCopyDelay = 0.25f;  // follower copies crouch a beat late
        public float handHoldDistance = 1.4f;  // inside this, speeds sync (holding hands)
        public bool IsHandHolding { get; private set; }
        public bool CopiedCrouch { get; private set; }
        private bool _crouchTarget;
        private float _crouchTimer;

        private WeightedChildController _ctrl;
        private WeightedChildController _playerCtrl;
        private CalloutListener _listener;
        private Vector3 _comeTarget;
        private bool _hasComeTarget;

        private void Awake()
        {
            _ctrl = GetComponent<WeightedChildController>();
            _listener = GetComponent<CalloutListener>();
            if (_listener == null) _listener = gameObject.AddComponent<CalloutListener>();
            _listener.OnHeard += OnCalloutHeard;
            if (player != null) _playerCtrl = player.GetComponent<WeightedChildController>();
        }

        private void OnDestroy()
        {
            if (_listener != null) _listener.OnHeard -= OnCalloutHeard;
        }

        public void SetPlayer(Transform p)
        {
            player = p;
            _playerCtrl = p != null ? p.GetComponent<WeightedChildController>() : null;
        }

        public void WaitAtPuzzle(Transform point)
        {
            puzzleWaitPoint = point;
            CurrentState = State.WaitAtPuzzle;
        }

        public void ResumeFollow() => CurrentState = State.Follow;

        private void OnCalloutHeard(Vector3 origin)
        {
            _comeTarget = origin;
            _hasComeTarget = true;
            CurrentState = State.ComeToPlayer;
            CalloutsAnswered++;
        }

        /// <summary>Boost the player (companion as booster) via CoopBoost.</summary>
        public bool BoostPlayer(Transform ledge)
        {
            var boost = GetComponent<CoopBoost>();
            if (boost == null) boost = gameObject.AddComponent<CoopBoost>();
            boost.partner = _playerCtrl;
            boost.ledgeTarget = ledge;
            bool ok = boost.TryBoost();
            if (ok) CurrentState = State.Boosting;
            return ok;
        }

        private void Update()
        {
            if (player == null) return;
            float dist = DistanceToPlayer;

            // Catch-up teleport: never leave the companion stranded.
            if (dist > teleportDistance)
            {
                TeleportNearPlayer();
                return;
            }

            Vector3 target;
            float stopRadius;
            switch (CurrentState)
            {
                case State.WaitAtPuzzle:
                    if (puzzleWaitPoint == null) { CurrentState = State.Follow; return; }
                    target = puzzleWaitPoint.position;
                    stopRadius = arriveRadius;
                    break;
                case State.ComeToPlayer:
                    target = _hasComeTarget ? _comeTarget : player.position;
                    stopRadius = arriveRadius;
                    if (Vector3.Distance(transform.position, target) < arriveRadius + 0.15f)
                    {
                        CurrentState = State.Follow;
                        _hasComeTarget = false;
                    }
                    break;
                case State.Boosting:
                    _ctrl.SetTestInput(Vector2.zero, crouch: true);
                    if (GetComponent<CoopBoost>() is { IsBoosting: false })
                        CurrentState = State.Follow;
                    return;
                default: // Follow: point behind the player
                    target = player.position - player.forward * followDistance;
                    stopRadius = 0.35f;
                    break;
            }

            Vector3 to = target - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            bool playerCrouchRaw = _playerCtrl != null && _playerCtrl.IsCrouching;
            // Follower crouch copy with short delay (posture reads as imitation).
            if (playerCrouchRaw != _crouchTarget) { _crouchTarget = playerCrouchRaw; _crouchTimer = crouchCopyDelay; }
            if (_crouchTimer > 0f) _crouchTimer -= Time.deltaTime;
            else CopiedCrouch = _crouchTarget;
            bool playerCrouch = CopiedCrouch;
            // Hand-holding sync: close + player moving => match player speed.
            float playerSpeed = _playerCtrl != null ? _playerCtrl.HorizontalVelocity.magnitude : 0f;
            IsHandHolding = dist < handHoldDistance && playerSpeed > 0.25f && !playerCrouchRaw;
            if (d <= stopRadius)
            {
                _ctrl.speedMultiplier = 1f;
                _ctrl.SetTestInput(Vector2.zero, crouch: playerCrouch);
                return;
            }
            Vector2 move = new Vector2(to.x, to.z).normalized;
            bool sprint = dist > runDistance && !playerCrouch;
            // Catch-up boost so companion can close on a sprinting player.
            // Hand-holding: shared pace, no rubber-banding while together.
            _ctrl.speedMultiplier = IsHandHolding
                ? Mathf.Clamp(playerSpeed / 1.15f, 0.6f, 2.2f)
                : sprint ? 1.45f : 1f;
            if (IsHandHolding) sprint = playerSpeed > 1.6f;
            // Ease in near the target so the weighted controller settles.
            if (d < 0.8f) move *= Mathf.Clamp01(d / 0.8f) * 0.7f + 0.3f;
            _ctrl.SetTestInput(move, crouch: playerCrouch, sprint: sprint);
        }

        public void TeleportNearPlayer()
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 behind = player.position - player.forward * followDistance;
            transform.position = new Vector3(behind.x, player.position.y + 0.02f, behind.z);
            transform.rotation = player.rotation;
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
            _ctrl.Launch(0f);
            Teleports++;
            CurrentState = State.Follow;
        }
    }
}
