using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Player
{
    /// <summary>
    /// Shared flashlight: spotlight beam from the carrier, battery
    /// drains while on and slowly recharges while off (stub tuning).
    /// Beam is a real Spot Light — no cone mesh / primitive fake.
    /// </summary>
    public class FlashlightTool : MonoBehaviour
    {
        public Light beam;
        public GameObject meshVisual;
        [Tooltip("Seconds of beam from full battery.")]
        public float batterySeconds = 150f;
        [Tooltip("Seconds to recharge from empty while off.")]
        public float rechargeSeconds = 240f;
        public float beamIntensity = 26f;

        public bool IsOn { get; private set; }
        public float Battery { get; private set; } = 1f; // 0..1

        public event Action<bool> OnToggled;

        private void Awake()
        {
            if (beam != null)
            {
                beam.type = LightType.Spot;
                beam.enabled = false;
            }
        }

        public void SetOn(bool on)
        {
            if (on && Battery <= 0.01f) on = false;
            if (IsOn == on) return;
            IsOn = on;
            if (beam != null) beam.enabled = on;
            OnToggled?.Invoke(on);
        }

        public void Toggle() => SetOn(!IsOn);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                Toggle();

            if (IsOn)
            {
                Battery = Mathf.Max(0f, Battery - Time.deltaTime / batterySeconds);
                if (beam != null)
                    beam.intensity = beamIntensity * Mathf.Lerp(0.35f, 1f,
                        Mathf.Clamp01(Battery / 0.15f)); // dims as it dies
                if (Battery <= 0f) SetOn(false);
            }
            else
            {
                Battery = Mathf.Min(1f, Battery + Time.deltaTime / rechargeSeconds);
            }
        }
    }
}
