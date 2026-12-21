using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Carnevale spotlight: sweeps across the stage floor.
    /// Standing (not crouched) inside the beam = caught by the show.</summary>
    public class SpotlightSweep : MonoBehaviour
    {
        public Light beam;
        public float sweepWidth = 16f, speed = 0.35f, beamRadius = 2.2f;
        public bool Caught { get; private set; }
        private Vector3 _origin; private float _phase;
        void Start() { _origin = transform.position; }
        void Update()
        {
            _phase += Time.deltaTime * speed;
            float x = _origin.x + Mathf.Sin(_phase) * sweepWidth * 0.5f;
            transform.position = new Vector3(x, _origin.y, _origin.z);
            if (beam != null) { beam.transform.position = new Vector3(x, 6f, _origin.z); beam.transform.rotation = Quaternion.Euler(90f, 0f, 0f); }
            Caught = false;
            foreach (var ctrl in FindObjectsByType<Player.WeightedChildController>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(new Vector2(ctrl.transform.position.x, ctrl.transform.position.z),
                                           new Vector2(x, _origin.z));
                if (d < beamRadius && !ctrl.IsCrouching) Caught = true;
            }
        }
    }
}
