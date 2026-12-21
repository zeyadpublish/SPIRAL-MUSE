using System;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Wrench-turned valve wheel (Sketchfab pipe wheel): wheel rotates,
    /// linked gate/blocker prop slides open. One-shot in testbed;
    /// reversible valves can call Turn again later.
    /// </summary>
    public class ValveInteractable : MonoBehaviour
    {
        [Tooltip("Wheel mesh root that visibly rotates.")]
        public Transform wheel;
        public float turnDegrees = 360f;
        public float turnSeconds = 1.6f;

        [Header("Gate")]
        public Transform gate;
        public Vector3 gateOpenOffset = new Vector3(0f, 0f, 1.6f);
        public float gateSeconds = 2f;

        public bool IsTurning { get; private set; }
        public bool IsOpen { get; private set; }
        public float TurnedDegrees { get; private set; }
        public float GateTravel { get; private set; }

        public event Action OnOpened;

        private Vector3 _gateStart;
        private float _t;

        private void Awake()
        {
            if (gate != null) _gateStart = gate.position;
        }

        public bool Turn()
        {
            if (IsTurning || IsOpen) return false;
            IsTurning = true;
            _t = 0f;
            return true;
        }

        private void Update()
        {
            if (!IsTurning) return;
            _t += Time.deltaTime;

            float wheelT = Mathf.Clamp01(_t / turnSeconds);
            float targetDeg = turnDegrees * wheelT;
            float delta = targetDeg - TurnedDegrees;
            TurnedDegrees = targetDeg;
            if (wheel != null && delta != 0f)
                wheel.Rotate(wheel.forward, delta, Space.World);

            float gateT = Mathf.Clamp01(_t / gateSeconds);
            if (gate != null)
            {
                Vector3 pos = Vector3.Lerp(_gateStart, _gateStart + gateOpenOffset, gateT);
                GateTravel = Vector3.Distance(pos, _gateStart);
                gate.position = pos;
            }

            if (wheelT >= 1f && gateT >= 1f)
            {
                IsTurning = false;
                IsOpen = true;
                OnOpened?.Invoke();
                Spiral.Core.SaveSystem.RecordUnique(Spiral.Core.SaveSystem.Current.solvedPuzzles, name);
                Spiral.Core.SaveSystem.RecordProgress("puzzle:valve:"+name);
            }
        }
    }
}
