using System.Collections.Generic;
using UnityEngine;

namespace Spiral.CameraRig
{
    /// <summary>
    /// Foreground occlusion fade (iter8): large foreground geometry
    /// (south wall slabs, arches) between the diorama camera and the
    /// kids fades to near-invisible instead of covering the frame
    /// (mirror-approach frames f_017/f_020 were half wall slab).
    /// Renderers that can occlude get transparent-clone materials in
    /// the editor pass; this component only drives alpha via
    /// MaterialPropertyBlock, so shared materials stay untouched.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraOcclusionFade : MonoBehaviour
    {
        [Tooltip("Alpha while occluding the kids.")]
        public float fadedAlpha = 0.10f;
        [Tooltip("Seconds to fade in/out.")]
        public float fadeSeconds = 0.35f;

        private SplineDioramaCamera _rig;
        private readonly Dictionary<Renderer, float> _alpha = new();
        private readonly Dictionary<Renderer, Color> _baseColor = new();
        private readonly HashSet<Renderer> _occluding = new();
        private readonly HashSet<Renderer> _hidden = new();
        private readonly RaycastHit[] _hits = new RaycastHit[24];
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _rig = GetComponent<SplineDioramaCamera>();
            _mpb = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_rig == null || _rig.targets == null) return;
            _occluding.Clear();
            Vector3 camPos = transform.position;
            foreach (var t in _rig.targets)
            {
                if (t == null) continue;
                Vector3 kid = t.position + Vector3.up * 0.45f;
                Vector3 dir = kid - camPos;
                float dist = dir.magnitude;
                if (dist < 0.2f) continue;
                int n = Physics.SphereCastNonAlloc(camPos, 0.28f,
                    dir / dist, _hits, dist - 0.35f, ~0,
                    QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var r = _hits[i].collider
                        .GetComponentInParent<Renderer>();
                    if (r == null || (!r.enabled && !_hidden.Contains(r)))
                        continue;
                    // Never fade the kids themselves or the floor.
                    string root = r.transform.root.name;
                    if (root == "Archer" || root == "Tinkerer") continue;
                    string nm = r.gameObject.name.ToLowerInvariant();
                    if (nm.Contains("floor") || nm.Contains("ground"))
                        continue;
                    var b = r.bounds;
                    // Only large foreground pieces: wall slabs/arches.
                    if (b.size.magnitude < 1.6f) continue;
                    if (b.center.z > kid.z - 0.25f) continue;
                    _occluding.Add(r);
                }
            }

            // Non-fadeable materials (non-URP-Lit clones render magenta):
            // hide the occluder outright while it blocks, restore after.
            foreach (var r in _hidden)
                if (!_occluding.Contains(r) && r != null) r.enabled = true;
            _hidden.RemoveWhere(r => r == null || !_occluding.Contains(r));
            foreach (var r in _occluding)
            {
                var m0 = r.sharedMaterial;
                if (m0 == null || !m0.name.StartsWith("Iter8_Fade_"))
                {
                    r.enabled = false;
                    _hidden.Add(r);
                }
            }
            _occluding.RemoveWhere(r => _hidden.Contains(r));

            // Register newly occluding renderers.
            foreach (var r in _occluding)
            {
                if (_alpha.ContainsKey(r)) continue;
                var m = r.sharedMaterial;
                _baseColor[r] = (m != null && m.HasProperty("_BaseColor"))
                    ? m.GetColor("_BaseColor") : Color.white;
                _alpha[r] = 1f;
            }
            // Ease every tracked renderer toward its target alpha.
            var done = new List<Renderer>();
            foreach (var r in new List<Renderer>(_alpha.Keys))
            {
                if (r == null) { done.Add(r); continue; }
                float target = _occluding.Contains(r) ? fadedAlpha : 1f;
                float a = Mathf.MoveTowards(_alpha[r], target,
                    Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
                _alpha[r] = a;
                var col = _baseColor[r];
                col.a = a;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", col);
                r.SetPropertyBlock(_mpb);
                if (a >= 0.999f && target >= 1f) done.Add(r);
            }
            foreach (var r in done)
            {
                if (r != null) r.SetPropertyBlock(null);
                _alpha.Remove(r);
                _baseColor.Remove(r);
            }
        }
    }
}
