using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spiral.Coop
{
    /// <summary>Anything that can hear a callout (AI companion, enemies).</summary>
    public interface ICalloutListener
    {
        void OnCalloutHeard(Vector3 origin, float radius, GameObject caller);
    }

    /// <summary>
    /// Callout/whistle ping: notifies ICalloutListeners within radius
    /// (partner AI comes / enemy investigates). Visual is a light pulse
    /// (statue glow) — no primitive ring mesh. Audio is a stub hook.
    /// </summary>
    public class Callout : MonoBehaviour
    {
        public float radius = 9f;
        [Tooltip("Light pulsed on ping (e.g. Spiral statue glow).")]
        public Light pulseLight;
        public float pulseIntensity = 14f;
        public float pulseSeconds = 0.9f;
        [Tooltip("Whistle clip stub — assign when Sketchfab/audio pass lands.")]
        public AudioSource audioStub;

        public int Pings { get; private set; }
        public event Action<Vector3, float> OnCallout;

        private float _pulseT = -1f;
        private float _baseIntensity;

        private void Awake()
        {
            if (pulseLight != null) _baseIntensity = pulseLight.intensity;
        }

        public int Ping()
        {
            Pings++;
            Vector3 origin = transform.position;
            int heard = 0;
            foreach (var listener in CalloutListener.Registry.ToArray())
            {
                if (listener != null && listener.gameObject != gameObject &&
                    Vector3.Distance(origin, listener.transform.position) <= radius)
                {
                    listener.OnCalloutHeard(origin, radius, gameObject);
                    heard++;
                }
            }
            _pulseT = 0f;
            if (audioStub != null && audioStub.clip != null) audioStub.Play();
            OnCallout?.Invoke(origin, radius);
            return heard;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
                Ping();
            if (_pulseT >= 0f && pulseLight != null)
            {
                _pulseT += Time.deltaTime;
                float t = _pulseT / pulseSeconds;
                if (t >= 1f)
                {
                    pulseLight.intensity = _baseIntensity;
                    _pulseT = -1f;
                }
                else
                {
                    pulseLight.intensity = _baseIntensity +
                        pulseIntensity * Mathf.Sin(t * Mathf.PI);
                }
            }
        }
    }
}
