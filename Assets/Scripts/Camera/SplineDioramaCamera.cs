using UnityEngine;
using UnityEngine.Splines;

namespace Spiral.CameraRig
{
    /// <summary>
    /// Diorama camera: projects the players' midpoint onto a SplineContainer
    /// rail, positions itself at rail point + offset (south, elevated), and
    /// dollies out as player separation grows so both stay framed.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SplineDioramaCamera : MonoBehaviour
    {
        [Header("Targets")]
        public Transform[] targets;
        public SplineContainer rail;

        [Header("Framing")]
        [Tooltip("Direction from rail point to camera (normalized internally).")]
        public Vector3 offsetDirection = new Vector3(0f, 0.34f, -1f);
        public float baseDistance = 6.4f;
        public float separationZoom = 0.85f;
        public float minDistance = 4.8f;
        public float maxDistance = 10f;
        public float lookHeight = 0.55f;
        [Header("Interior enclosure")]
        [Tooltip("Keep camera inside the room: max |z|, max height.")]
        public float interiorMaxAbsZ = 3.75f;
        public float interiorMaxY = 3.05f;
        public float interiorMinY = 0.7f;
        [Tooltip("Seconds of midpoint velocity to look ahead by.")]
        public float lookAheadTime = 0.35f;

        [Header("Scale pullback (LN3 grammar, 2026-12-22)")]
        [Tooltip("Extra distance added in pullback zones (resident/scale reveals). 0 = normal framing.")]
        public float pullbackExtra = 0f;
        [Tooltip("Seconds to ease pullback in/out; slow = dread, never a snap zoom.")]
        public float pullbackSmoothTime = 1.6f;
        private float _pullbackCurrent;
        private float _pullbackVelocity;
        private float _baseFov;

        [Header("Smoothing")]
        public float positionSmoothTime = 0.45f;
        public float lookSmoothTime = 0.35f;

        private Vector3 _posVelocity;
        private Vector3 _lookVelocity;
        private Vector3 _smoothedLook;
        private Vector3 _lastMidpoint;
        private bool _initialized;

        /// <summary>Current rail parameter (0..1), for tests/diagnostics.</summary>
        public float RailT { get; private set; }
        public Vector3 CurrentMidpoint { get; private set; }

        private void LateUpdate()
        {
            if (targets == null || targets.Length == 0) return;

            Vector3 midpoint = Vector3.zero;
            int count = 0;
            foreach (var t in targets)
            {
                if (t == null) continue;
                midpoint += t.position;
                count++;
            }
            if (count == 0) return;
            midpoint /= count;
            CurrentMidpoint = midpoint;

            float separation = 0f;
            foreach (var t in targets)
                if (t != null)
                    separation = Mathf.Max(separation, Vector3.Distance(t.position, midpoint) * 2f);

            Vector3 railPoint = midpoint;
            if (rail != null && rail.Spline != null && rail.Spline.Count > 1)
            {
                // Nearest point on the rail (world space).
                SplineUtility.GetNearestPoint(rail.Spline,
                    new Unity.Mathematics.float3(midpoint.x, midpoint.y, midpoint.z),
                    out Unity.Mathematics.float3 nearest, out float t);
                RailT = t;
                railPoint = rail.transform.TransformPoint(
                    new Vector3(nearest.x, nearest.y, nearest.z));
            }

            _pullbackCurrent = Mathf.SmoothDamp(_pullbackCurrent,
                Mathf.Max(0f, pullbackExtra), ref _pullbackVelocity,
                pullbackSmoothTime);
            // Zones re-assert every Update; consuming here makes overlaps
            // resolve to the largest active zone and exit cleanly.
            pullbackExtra = 0f;
            float distance = Mathf.Clamp(baseDistance + _pullbackCurrent
                + separation * separationZoom,
                minDistance, maxDistance + _pullbackCurrent);
            Vector3 camOffset = offsetDirection.normalized * distance;
            // Enclosed-room camera: clamp depth WITHOUT steepening the
            // angle — scale height with depth so framing stays a low
            // 3/4 diorama (LN grammar), never top-down.
            float maxDepth = interiorMaxAbsZ + Mathf.Abs(railPoint.z);
            if (Mathf.Abs(camOffset.z) > maxDepth && Mathf.Abs(camOffset.z) > 0.01f)
            {
                float k = maxDepth / Mathf.Abs(camOffset.z);
                camOffset.z *= k; camOffset.y *= k;
            }
            Vector3 desiredPos = railPoint + camOffset;
            desiredPos.y = Mathf.Clamp(desiredPos.y,
                interiorMinY, interiorMaxY);
            // Iter7 low-diorama pitch cap: camera never more than 1.45m
            // above the kids, whatever the rail height (spawn/mirror
            // frames read top-down when rail Y stacked with offset Y).
            desiredPos.y = Mathf.Min(desiredPos.y, midpoint.y + 1.45f);
            // Hard interior clamp: camera NEVER inside/behind the south
            // wall (iter6: 6.5 clamp put it in the wall, near-black frames).
            desiredPos.z = Mathf.Clamp(desiredPos.z,
                -interiorMaxAbsZ, interiorMaxAbsZ);
            // Pullback inside an enclosed room widens FOV instead of
            // exiting through the wall, so scale reveals still read.
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                if (_baseFov <= 0f) _baseFov = cam.fieldOfView;
                cam.fieldOfView = Mathf.Clamp(
                    _baseFov + _pullbackCurrent * 2.4f, _baseFov, 56f);
            }

            Vector3 midpointVel = _initialized && Time.deltaTime > 0f
                ? (midpoint - _lastMidpoint) / Time.deltaTime
                : Vector3.zero;
            _lastMidpoint = midpoint;
            Vector3 desiredLook = midpoint + Vector3.up * lookHeight
                + Vector3.ClampMagnitude(midpointVel, 2f) * lookAheadTime;

            if (!_initialized)
            {
                transform.position = desiredPos;
                _smoothedLook = desiredLook;
                _initialized = true;
            }
            else
            {
                var smoothed = Vector3.SmoothDamp(
                    transform.position, desiredPos, ref _posVelocity, positionSmoothTime);
                smoothed.z = Mathf.Clamp(smoothed.z,
                    -interiorMaxAbsZ, interiorMaxAbsZ);
                smoothed.y = Mathf.Clamp(smoothed.y,
                    interiorMinY, interiorMaxY);
                smoothed.y = Mathf.Min(smoothed.y, midpoint.y + 1.45f);
                transform.position = smoothed;
                _smoothedLook = Vector3.SmoothDamp(
                    _smoothedLook, desiredLook, ref _lookVelocity, lookSmoothTime);
            }
            transform.LookAt(_smoothedLook);
        }

        /// <summary>Snap to framing immediately (scene start / teleport).</summary>
        public void Snap()
        {
            _initialized = false;
            LateUpdate();
        }
    }
}
