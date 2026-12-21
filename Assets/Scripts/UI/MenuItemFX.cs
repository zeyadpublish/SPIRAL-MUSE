using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>Hover/selected animation for a menu item: slide, glow,
    /// scratch underline sweep, pulse while selected, sounds.</summary>
    public class MenuItemFX : MonoBehaviour, IPointerEnterHandler,
        IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Text label;
        public Image scratch;
        public Color idleColor = new Color(0.82f, 0.80f, 0.74f);
        public Color hoverColor = new Color(0.96f, 0.93f, 0.86f);
        public Color accent = new Color(0.65f, 0.12f, 0.14f);
        public float slide = 16f;

        private RectTransform _rt;
        private Vector2 _home;
        private bool _active;
        private Coroutine _anim;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _home = _rt.anchoredPosition;
            if (label != null) label.color = idleColor;
            if (scratch != null)
            {
                var c = scratch.color; c.a = 0f; scratch.color = c;
                scratch.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            }
            var btn = GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(() =>
            { if (UISoundBank.Instance != null) UISoundBank.Instance.Select(); });
        }

        public void OnPointerEnter(PointerEventData e) => SetActive(true);
        public void OnPointerExit(PointerEventData e) => SetActive(false);
        public void OnSelect(BaseEventData e) => SetActive(true);
        public void OnDeselect(BaseEventData e) => SetActive(false);

        private void SetActive(bool on)
        {
            if (_active == on) return;
            _active = on;
            if (on && UISoundBank.Instance != null) UISoundBank.Instance.Hover();
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(Animate(on));
        }

        private IEnumerator Animate(bool on)
        {
            Vector2 fromPos = _rt.anchoredPosition;
            Vector2 toPos = _home + (on ? new Vector2(slide, 0f) : Vector2.zero);
            Color fromCol = label != null ? label.color : idleColor;
            Color toCol = on ? hoverColor : idleColor;
            float fromS = scratch != null ? scratch.rectTransform.localScale.x : 0f;
            yield return UITween.Run(0.22f, e =>
            {
                _rt.anchoredPosition = Vector2.Lerp(fromPos, toPos, e);
                if (label != null) label.color = Color.Lerp(fromCol, toCol, e);
                if (scratch != null)
                {
                    scratch.rectTransform.localScale = new Vector3(
                        Mathf.Lerp(fromS, on ? 1f : 0f, e), 1f, 1f);
                    var c = accent; c.a = on ? 0.9f * e : 0.9f * (1f - e);
                    scratch.color = c;
                }
            });
            // gentle pulse while active
            while (_active && label != null)
            {
                float p = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
                label.color = hoverColor * p;
                yield return null;
            }
        }
    }
}
