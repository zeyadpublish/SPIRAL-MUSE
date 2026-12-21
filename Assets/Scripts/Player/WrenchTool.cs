using System;
using Spiral.Coop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Player
{
    /// <summary>
    /// Tinkerer's heavy wrench: swing interacts with the nearest
    /// BreakableProp (cracked wall/padlock) or ValveInteractable in
    /// range. Tinkerer has no Sketchfab clips yet, so this is tool
    /// logic only — swing animation gap tracked, no procedural fake.
    /// </summary>
    public class WrenchTool : MonoBehaviour
    {
        public Transform wrenchVisual;
        public float range = 0.95f;
        public float cooldown = 0.5f;

        public int Swings { get; private set; }
        public string LastHitName { get; private set; }

        public event Action<GameObject> OnSwingHit;
        public event Action OnSwingMiss;

        private float _nextSwingTime;

        /// <summary>Swing at nearest wrench target in range. True if hit.</summary>
        public bool Swing()
        {
            if (Time.time < _nextSwingTime) return false;
            _nextSwingTime = Time.time + cooldown;
            Swings++;

            Vector3 origin = transform.position + Vector3.up * 0.4f;
            BreakableProp bestBreak = null;
            ValveInteractable bestValve = null;
            float bestDist = range;

            foreach (var b in FindObjectsByType<BreakableProp>(FindObjectsSortMode.None))
            {
                if (b.IsBroken) continue;
                float d = Vector3.Distance(origin, b.transform.position + Vector3.up * 0.3f);
                if (d < bestDist) { bestDist = d; bestBreak = b; bestValve = null; }
            }
            foreach (var v in FindObjectsByType<ValveInteractable>(FindObjectsSortMode.None))
            {
                if (v.IsOpen || v.IsTurning) continue;
                float d = Vector3.Distance(origin, v.transform.position);
                if (d < bestDist) { bestDist = d; bestValve = v; bestBreak = null; }
            }

            if (bestBreak != null)
            {
                LastHitName = bestBreak.name;
                bestBreak.Break();
                OnSwingHit?.Invoke(bestBreak.gameObject);
                return true;
            }
            if (bestValve != null)
            {
                LastHitName = bestValve.name;
                bestValve.Turn();
                OnSwingHit?.Invoke(bestValve.gameObject);
                return true;
            }
            LastHitName = null;
            OnSwingMiss?.Invoke();
            return false;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                Swing();
        }
    }
}
