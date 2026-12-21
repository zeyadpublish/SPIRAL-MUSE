using UnityEngine;
using Spiral.Player;

namespace Spiral.Coop
{
    /// <summary>Zipline: grab the handle at the high end, gravity accelerates
    /// the child along the cable to the low end, then release with momentum.
    /// Hands overhead (Climb clip), body hangs below cable.</summary>
    public class ZiplineRide : MonoBehaviour
    {
        public Transform startPoint;
        public Transform endPoint;
        public float hangOffset = 0.85f;
        public float maxSpeed = 6.5f;
        public bool IsRiding { get; private set; }
        public float Progress { get; private set; }
        public bool Completed { get; private set; }

        private Transform _rider;
        private CharacterController _cc;
        private WeightedChildController _ctrl;
        private float _speed;

        public bool StartRide(GameObject rider)
        {
            if (IsRiding || rider == null || startPoint == null || endPoint == null) return false;
            _rider = rider.transform;
            _cc = rider.GetComponent<CharacterController>();
            _ctrl = rider.GetComponent<WeightedChildController>();
            if (_cc != null) _cc.enabled = false;
            Progress = 0f; _speed = 0.6f; Completed = false; IsRiding = true;
            Place();
            return true;
        }

        private void Place()
        {
            Vector3 p = Vector3.Lerp(startPoint.position, endPoint.position, Progress);
            _rider.position = p + Vector3.down * hangOffset;
            Vector3 dir = (endPoint.position - startPoint.position).normalized;
            _rider.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
        }

        private void Update()
        {
            if (!IsRiding) return;
            Vector3 delta = endPoint.position - startPoint.position;
            float len = delta.magnitude;
            float slope = -delta.y / Mathf.Max(0.01f, len); // downhill positive
            _speed = Mathf.Min(maxSpeed, _speed + (2.2f + slope * 14f) * Time.deltaTime);
            Progress += _speed * Time.deltaTime / len;
            if (Progress >= 1f)
            {
                Progress = 1f; Place();
                IsRiding = false; Completed = true;
                if (_cc != null) _cc.enabled = true;
                if (_ctrl != null)
                {
                    Vector3 dir = delta.normalized;
                    _ctrl.SetHorizontalVelocity(new Vector3(dir.x, 0f, dir.z) * _speed * 0.45f);
                    _ctrl.Launch(0.4f);
                }
                return;
            }
            Place();
        }
    }
}
