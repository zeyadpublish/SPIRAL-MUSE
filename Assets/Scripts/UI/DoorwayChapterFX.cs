using UnityEngine;
using UnityEngine.EventSystems;

namespace Spiral.UI
{
    /// <summary>Chapter doorways (UI v5, Zeyad: something for the
    /// choose section, not mirrors): unlocked doorway glows warm
    /// with a chalk handprint, locked stays sheet-draped and dark.
    /// Hover brightens the unlocked doorway.</summary>
    public class DoorwayChapterFX : MonoBehaviour, IPointerEnterHandler,
        IPointerExitHandler
    {
        public Light glow;
        public GameObject drape;
        public GameObject handprint;
        public bool unlocked;
        public float baseIntensity = 8f;
        private float _target;

        public void Refresh()
        {
            if (drape != null) drape.SetActive(!unlocked);
            if (handprint != null) handprint.SetActive(unlocked);
            _target = unlocked ? baseIntensity : 0f;
            if (glow != null) glow.intensity = _target;
        }

        private void Start() => Refresh();

        public void OnPointerEnter(PointerEventData e)
        { if (unlocked) _target = baseIntensity * 2.2f; }
        public void OnPointerExit(PointerEventData e)
        { _target = unlocked ? baseIntensity : 0f; }

        private void Update()
        {
            if (glow == null) return;
            glow.intensity = Mathf.Lerp(glow.intensity, _target,
                1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        }
    }
}
