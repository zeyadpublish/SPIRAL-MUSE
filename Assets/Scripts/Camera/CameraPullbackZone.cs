using UnityEngine;

namespace Spiral.CameraRig
{
    /// <summary>
    /// Scale-reveal volume (LN3 grammar, original application): while the
    /// players' midpoint is inside, the diorama camera eases back by
    /// <see cref="extraDistance"/> so the resident / room scale reads and
    /// the kids shrink in frame. Place over: chapter-entry wides, resident
    /// first-reveal, chase starts, mirror thresholds. Never use for normal
    /// puzzle framing — pullback is punctuation, not the default.
    /// Invisible trigger only; no visible geometry.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CameraPullbackZone : MonoBehaviour
    {
        [Tooltip("Extra camera distance (m) while inside. Slice guide: 2.5 entry wide, 4 resident reveal.")]
        public float extraDistance = 3f;

        private SplineDioramaCamera _cam;
        private BoxCollider _box;

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
            _cam = FindFirstObjectByType<SplineDioramaCamera>();
        }

        private void Update()
        {
            if (_cam == null)
            {
                _cam = FindFirstObjectByType<SplineDioramaCamera>();
                if (_cam == null) return;
            }
            // Camera consumes/resets pullbackExtra each LateUpdate, so
            // overlapping zones resolve to the largest active value.
            if (_box.bounds.Contains(_cam.CurrentMidpoint))
                _cam.pullbackExtra = Mathf.Max(_cam.pullbackExtra, extraDistance);
        }
    }
}
