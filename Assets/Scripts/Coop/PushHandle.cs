using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Visible grab handle on a designated pushable (LN grammar: only
    /// handled objects move, and only while grabbed). The handle mesh
    /// (Sketchfab lever/bar) is a child of the pushable body; this
    /// component marks the grab point + push axis for controllers.
    /// </summary>
    public class PushHandle : MonoBehaviour
    {
        [Tooltip("Pushable this handle belongs to (auto-found if empty).")]
        public PushableBody body;
        [Tooltip("Local axis the object is pushed/pulled along.")]
        public Vector3 localAxis = Vector3.right;
        [Tooltip("How close a child must be to grab (m).")]
        public float grabRadius = 0.62f;

        public Vector3 GrabPoint => transform.position;
        /// <summary>World push axis (away from grab side, horizontal).</summary>
        public Vector3 Axis
        {
            get
            {
                Vector3 a = transform.TransformDirection(localAxis);
                a.y = 0f;
                return a.sqrMagnitude > 0.001f ? a.normalized : Vector3.right;
            }
        }

        [Tooltip("Optional body transform to follow (handle not parented, avoids parent scale).")]
        public Transform follow;
        private Vector3 _followOffset;

        private void Awake()
        {
            if (body == null) body = GetComponentInParent<PushableBody>();
            if (follow != null) _followOffset = transform.position - follow.position;
        }

        private void LateUpdate()
        {
            if (follow != null) transform.position = follow.position + _followOffset;
        }
    }
}
