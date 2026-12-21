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
        void Start() { _t = 0.5f; }
        void Update()
        {
            if (_pause > 0f) { _pause -= Time.deltaTime; return; }
            float len = Vector3.Distance(pointA, pointB);
            if (len < 0.01f) return;
            _t += (_toB ? 1f : -1f) * speed * Time.deltaTime / len;
            if (_t >= 1f) { _t = 1f; _toB = false; _pause = pauseSeconds; }
            if (_t <= 0f) { _t = 0f; _toB = true; _pause = pauseSeconds; }
            Vector3 pos = Vector3.Lerp(pointA, pointB, _t);
            Vector3 dir = (pointB - pointA).normalized * (_toB ? 1f : -1f);
            transform.position = pos;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), Time.deltaTime * 1.5f);
        }
    }
}
