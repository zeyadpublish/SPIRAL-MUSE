using UnityEngine;

namespace Spiral.CameraRig
{
    /// <summary>
    /// Enclosed-room camera aid: the south wall is a real, closed wall
    /// with a MeshCollider. Only when the camera is forced outside/behind
    /// it (or the view ray to a target is blocked by it) does its material
    /// dither-fade so the children stay visible. Inside the room it is
    /// fully opaque.
    /// </summary>
    public class WallOcclusionFader : MonoBehaviour
    {
        public Renderer[] wallRenderers;
        public Transform[] targets;
        [Range(0.05f, 1f)] public float fadedAlpha = 0.16f;
        public float fadeSpeed = 6f;

        private Material[] _mats;
        private float _alpha = 1f;
        private Camera _cam;

        private void Awake()
        {
            _cam = Camera.main;
            if (wallRenderers == null) return;
            _mats = new Material[wallRenderers.Length];
            for (int i = 0; i < wallRenderers.Length; i++)
            {
                // Instance so only the south wall fades, not every wall
                // sharing the material.
                _mats[i] = new Material(wallRenderers[i].sharedMaterial);
                _mats[i].SetFloat("_Surface", 1f); // transparent
                _mats[i].SetOverrideTag("RenderType", "Transparent");
                _mats[i].SetInt("_SrcBlend",
                    (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mats[i].SetInt("_DstBlend",
                    (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mats[i].SetInt("_ZWrite", 0);
                _mats[i].renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.Transparent;
                wallRenderers[i].sharedMaterial = _mats[i];
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _mats == null) return;
            bool blocked = false;
            if (targets != null)
            {
                foreach (var t in targets)
                {
                    if (t == null) continue;
                    Vector3 from = _cam.transform.position;
                    Vector3 to = t.position + Vector3.up * 0.4f;
                    if (Physics.Linecast(from, to, out RaycastHit hit,
                            ~0, QueryTriggerInteraction.Ignore))
                    {
                        foreach (var r in wallRenderers)
                            if (hit.collider.gameObject == r.gameObject)
                                blocked = true;
                    }
                }
            }
            float goal = blocked ? fadedAlpha : 1f;
            _alpha = Mathf.MoveTowards(_alpha, goal, fadeSpeed * Time.deltaTime);
            foreach (var m in _mats)
            {
                if (m == null) continue;
                var c = m.HasProperty("_BaseColor")
                    ? m.GetColor("_BaseColor") : Color.white;
                c.a = _alpha;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                m.color = c;
            }
        }
    }
}
