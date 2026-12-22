using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Giant doll silhouette patrol: slow translation between two
    /// points, facing travel. Body animation comes from its Animator clip.</summary>
    public class DollPatrol : MonoBehaviour
    {
        public Vector3 pointA, pointB;
        public float speed = 0.35f;
        public float pauseSeconds = 2.5f;
        private float _t, _pause; private bool _toB = true;
        private float _baseYaw, _scanPhase;
        void Start() { _t = 0.5f; _baseYaw = transform.eulerAngles.y; }
        void Update()
        {
            // Pose variation (static mesh, no rig): while paused the doll
            // slowly scans the room with a whole-body yaw sway + slight
            // forward lean, so it never reads as a frozen gliding statue.
            if (_pause > 0f)
            {
                _pause -= Time.deltaTime;
                _scanPhase += Time.deltaTime * 0.55f;
                float scan = Mathf.Sin(_scanPhase) * 28f;
                transform.rotation = Quaternion.Euler(4f, _baseYaw + scan, 0f);
                return;
            }
            float len = Vector3.Distance(pointA, pointB);
            if (len < 0.01f) return;
            // Ease in/out at patrol ends (iter6): heavy body accelerates
            // and settles, never constant-speed glide.
            float ease = 0.35f + 0.65f * Mathf.Sin(Mathf.Clamp01(_t) * Mathf.PI);
            _t += (_toB ? 1f : -1f) * speed * ease * Time.deltaTime / len;
            if (_t >= 1f) { _t = 1f; _toB = false; _pause = pauseSeconds; }
            if (_t <= 0f) { _t = 0f; _toB = true; _pause = pauseSeconds; }
            Vector3 pos = Vector3.Lerp(pointA, pointB, _t);
            // Kneeling drag bob + side-to-side weight shift synced to travel.
            pos.y += Mathf.Abs(Mathf.Sin(Time.time * 2.2f)) * 0.03f;
            Vector3 dir = (pointB - pointA).normalized * (_toB ? 1f : -1f);
            transform.position = pos;
            if (dir.sqrMagnitude > 0.01f)
            {
                _baseYaw = Quaternion.LookRotation(dir).eulerAngles.y;
                float roll = Mathf.Sin(Time.time * 2.2f) * 2.5f; // weight shift
                float yawWobble = Mathf.Sin(Time.time * 1.1f) * 3f;
                var target = Quaternion.Euler(6f, _baseYaw + yawWobble, roll);
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    target, Time.deltaTime * 1.5f);
            }
        }
    }
}
