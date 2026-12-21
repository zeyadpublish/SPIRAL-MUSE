using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
/// <summary>Chapter mirrors: unlocked mirror glows faintly and
    /// brightens on hover; locked mirror stays sheet-draped and dim.
    /// Staging is original: a row of tall mirrors in a dark room.</summary>
    public class MirrorChapterFX : MonoBehaviour, IPointerEnterHandler,
        IPointerExitHandler
    {
        public Light glow;
        public GameObject drape;
        public bool unlocked;
        public float baseIntensity = 7f;
        private float _target;

        private void Start()
        {
            if (drape != null) drape.SetActive(!unlocked);
            _target = unlocked ? baseIntensity : 0f;
            if (glow != null) glow.intensity = _target;
        }

        public void OnPointerEnter(PointerEventData e)
        { if (unlocked) _target = baseIntensity * 2.4f; }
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
