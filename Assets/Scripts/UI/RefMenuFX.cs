using UnityEngine;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>Exact-reference menu life (Zeyad: copy paste as the
    /// photo). Clean-plate ref backdrop with slow parallax sway,
    /// boss eye glow pulse, spiral house glow flicker, chapter
    /// marker gaze-light + spiral selector that follows selection.
    /// Human imperfections: uneven sway periods, grain overlay
    /// handled by scene fog/vignette layers.</summary>
    public class RefMenuFX : MonoBehaviour
    {
        public RectTransform plate;          // backdrop (oversized 1.04)
        public RawImage eyeGlowL, eyeGlowR;  // boss eyes
        public RawImage houseGlow;           // spiral house flicker
        public RectTransform chapterSelector; // spiral glyph
        public RawImage markerGlow;          // gaze light on marker
        public Vector2[] markerPos;          // chapter marker centers
        public Vector2[] selectorPos;        // glyph beside marker
        public Text[] chapterLabels;
        public int selected;
        public bool chapterMode;

        private float _t;
        private Vector2 _plateBase;
        private static readonly Color Gold =
            new Color(1f, 0.78f, 0.42f, 1f);
        private static readonly Color Bone =
            new Color(0.85f, 0.82f, 0.74f, 0.92f);

        private void OnEnable()
        {
            if (plate != null) _plateBase = plate.anchoredPosition;
            ApplySelection(true);
        }

        public void SetSelected(int i)
        {
            selected = Mathf.Clamp(i, 0, 5);
            ApplySelection(false);
        }

        private void ApplySelection(bool instant)
        {
            if (!chapterMode) return;
            if (chapterLabels != null)
                for (int i = 0; i < chapterLabels.Length; i++)
                    if (chapterLabels[i] != null)
                        chapterLabels[i].color =
                            i == selected ? Gold : Bone;
            if (instant)
            {
                if (chapterSelector != null && selectorPos != null &&
                    selected < selectorPos.Length)
                    chapterSelector.anchoredPosition =
                        selectorPos[selected];
                if (markerGlow != null && markerPos != null &&
                    selected < markerPos.Length)
                    markerGlow.rectTransform.anchoredPosition =
                        markerPos[selected];
            }
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            // slow uneven parallax sway (hand-held diorama feel)
            if (plate != null)
            {
                float x = Mathf.Sin(_t * 0.11f) * 7f +
                          Mathf.Sin(_t * 0.043f + 1.7f) * 5f;
                float y = Mathf.Cos(_t * 0.09f + 0.6f) * 4f;
                plate.anchoredPosition = _plateBase + new Vector2(x, y);
            }
            // boss eyes breathe / flicker unevenly
            float eye = 0.55f + 0.30f * Mathf.Sin(_t * 0.9f) +
                        0.15f * Mathf.Sin(_t * 2.7f + 1.3f);
            if (eyeGlowL != null)
                eyeGlowL.color = new Color(1f, 0.66f, 0.30f,
                    Mathf.Clamp01(eye) * 0.45f);
            if (eyeGlowR != null)
                eyeGlowR.color = new Color(1f, 0.66f, 0.30f,
                    Mathf.Clamp01(eye * 0.92f) * 0.45f);
            // house glow fire flicker
            if (houseGlow != null)
            {
                float f = 0.16f + 0.05f * Mathf.Sin(_t * 3.1f) +
                          0.04f * Mathf.Sin(_t * 7.3f + 2f);
                houseGlow.color = new Color(1f, 0.60f, 0.26f, f);
            }
            if (!chapterMode) return;
            if (chapterLabels != null)
                for (int i = 0; i < chapterLabels.Length; i++)
                    if (chapterLabels[i] != null)
                        chapterLabels[i].color =
                            i == selected ? Gold : Bone;
            // keyboard / gamepad chapter navigation
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.rightArrowKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame)
                    SetSelected(selected + 1);
                if (kb.leftArrowKey.wasPressedThisFrame ||
                    kb.aKey.wasPressedThisFrame)
                    SetSelected(selected - 1);
            }
            float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            if (chapterSelector != null && selectorPos != null &&
                selected < selectorPos.Length)
            {
                chapterSelector.anchoredPosition = Vector2.Lerp(
                    chapterSelector.anchoredPosition,
                    selectorPos[selected], k);
                chapterSelector.Rotate(0f, 0f,
                    -30f * Time.unscaledDeltaTime);
            }
            if (markerGlow != null && markerPos != null &&
                selected < markerPos.Length)
            {
                markerGlow.rectTransform.anchoredPosition =
                    Vector2.Lerp(
                        markerGlow.rectTransform.anchoredPosition,
                        markerPos[selected], k);
                float pulse = 0.42f + 0.10f * Mathf.Sin(_t * 2.2f);
                markerGlow.color =
                    new Color(1f, 0.62f, 0.28f, pulse);
            }
        }
    }

    /// <summary>Hover bridge: chapter button -> RefMenuFX.</summary>
    public class ChapterHover : MonoBehaviour,
        UnityEngine.EventSystems.IPointerEnterHandler,
        UnityEngine.EventSystems.ISelectHandler
    {
        public RefMenuFX fx;
        public int index;
        public void OnPointerEnter(
            UnityEngine.EventSystems.PointerEventData e)
        { if (fx != null) fx.SetSelected(index); }
        public void OnSelect(
            UnityEngine.EventSystems.BaseEventData e)
        { if (fx != null) fx.SetSelected(index); }
    }
}
