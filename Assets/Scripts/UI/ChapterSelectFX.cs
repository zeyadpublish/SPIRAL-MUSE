using UnityEngine;
using UnityEngine.EventSystems;

namespace Spiral.UI
{
    /// <summary>Spiral Plain chapter select (Zeyad ref): the
    /// Reflection boss's mirror head + glowing eyes track the
    /// selected shrine marker; gaze spotlight lights it, amber
    /// spiral glyph floats beside it.</summary>
    public class ChapterSelectFX : MonoBehaviour
    {
        public Transform[] markers;
        public Light[] markerLights;
        public Transform bossHead;
        public Transform glyph;
        public Light gazeSpot;
        public int selected;
        private Vector3 _headBase;
        private Quaternion _headRot;

        private void OnEnable()
        {
            if (bossHead != null)
            { _headBase = bossHead.position; _headRot = bossHead.rotation; }
            Apply(1f);
        }

        public void Select(int i)
        {
            selected = Mathf.Clamp(i, 0, markers.Length - 1);
        }

        private void Update() => Apply(
            1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));

        private void Apply(float k)
        {
            if (markers == null || markers.Length == 0) return;
            var m = markers[selected];
            if (m == null) return;
            if (glyph != null)
            {
                var gp = m.position + new Vector3(0.55f, 0.55f, -0.2f);
                glyph.position = Vector3.Lerp(glyph.position, gp, k);
                glyph.Rotate(0f, 40f * Time.unscaledDeltaTime, 0f,
                    Space.World);
            }
            for (int i = 0; i < markerLights.Length; i++)
                if (markerLights[i] != null)
                    markerLights[i].intensity = Mathf.Lerp(
                        markerLights[i].intensity,
                        i == selected ? 9f : (i == 0 ? 2.5f : 0f), k);
            if (bossHead != null)
            {
                // head turns toward selected marker, eyes follow
                float yaw = Mathf.Clamp((m.position.x -
                    _headBase.x) * 7f, -26f, 26f);
                var target = _headRot * Quaternion.Euler(6f, yaw, 0f);
                bossHead.rotation = Quaternion.Slerp(
                    bossHead.rotation, target, k);
            }
            if (gazeSpot != null)
            {
                var dir = (m.position + Vector3.up * 0.5f) -
                          gazeSpot.transform.position;
                var target = Quaternion.LookRotation(dir);
                gazeSpot.transform.rotation = Quaternion.Slerp(
                    gazeSpot.transform.rotation, target, k);
            }
        }
    }

    public class MarkerSelectFX : MonoBehaviour, IPointerEnterHandler
    {
        public int index;
        public void OnPointerEnter(PointerEventData e)
        {
            var fx = FindFirstObjectByType<ChapterSelectFX>(
                FindObjectsInactive.Include);
            if (fx != null) fx.Select(index);
        }
    }
}
