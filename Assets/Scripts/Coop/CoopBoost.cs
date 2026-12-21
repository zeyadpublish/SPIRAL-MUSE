using System;
using System.Collections;
using Spiral.Player;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Co-op boost: booster crouches (clip gap — logic only), partner is
    /// launched up to a ledge marker and drifts onto it. Works for the
    /// solo AI companion as booster or boosted. Network-ready events.
    /// </summary>
    public class CoopBoost : MonoBehaviour
    {
        [Tooltip("Partner being boosted (has WeightedChildController).")]
        public WeightedChildController partner;
        [Tooltip("Top-of-ledge landing marker.")]
        public Transform ledgeTarget;
        public float maxPartnerDistance = 1.6f;
        [Tooltip("Extra height above ledge at launch apex.")]
        public float apexClearance = 0.35f;

        public bool IsBoosting { get; private set; }
        public event Action OnBoostStarted;
        public event Action<bool> OnBoostFinished;

        public bool TryBoost()
        {
            if (IsBoosting || partner == null || ledgeTarget == null) return false;
            if (Vector3.Distance(transform.position, partner.transform.position) >
                maxPartnerDistance)
                return false;
            StartCoroutine(BoostRoutine());
            return true;
        }

        private IEnumerator BoostRoutine()
        {
            IsBoosting = true;
            OnBoostStarted?.Invoke();

            var cc = partner.GetComponent<CharacterController>();
            Vector3 start = partner.transform.position;
            Vector3 ledge = ledgeTarget.position;
            float rise = Mathf.Max(0.3f, ledge.y - start.y + apexClearance);
            // v = sqrt(2*g*h) with controller gravity 16.
            float vy = Mathf.Sqrt(2f * 16f * rise);
            float flightTime = vy / 16f + Mathf.Sqrt(2f * apexClearance / 16f);
            Vector3 horizontal = new Vector3(ledge.x - start.x, 0f, ledge.z - start.z);

            partner.Launch(vy);
            partner.driftVelocity = horizontal / Mathf.Max(0.2f, flightTime);

            float timeout = flightTime + 1.2f;
            float t = 0f;
            while (t < timeout)
            {
                t += Time.deltaTime;
                Vector3 p = partner.transform.position;
                bool overLedge = Vector2.Distance(
                    new Vector2(p.x, p.z), new Vector2(ledge.x, ledge.z)) < 0.35f;
                if (overLedge && p.y >= ledge.y - 0.05f &&
                    partner.VerticalVelocity < 0.5f)
                    break;
                yield return null;
            }

            // Settle onto the ledge top.
            partner.driftVelocity = Vector3.zero;
            if (cc != null) cc.enabled = false;
            partner.transform.position = new Vector3(ledge.x, ledge.y + 0.02f, ledge.z);
            if (cc != null) cc.enabled = true;
            partner.Launch(0f);

            IsBoosting = false;
            bool reached = Mathf.Abs(partner.transform.position.y - ledge.y) < 0.15f;
            OnBoostFinished?.Invoke(reached);
        }
    }
}
