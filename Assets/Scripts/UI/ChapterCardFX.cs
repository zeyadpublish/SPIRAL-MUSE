using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>Chapter card hover: tilt + glow + lift; locked = dim + shake on click.</summary>
    public class ChapterCardFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image glow;
        public bool locked;
        private RectTransform _rt;
        private Coroutine _anim;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            var btn = GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(() =>
            {
                if (locked) StartCoroutine(Shake());
                else if (UISoundBank.Instance != null) UISoundBank.Instance.Unlock();
            });
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (UISoundBank.Instance != null) UISoundBank.Instance.Hover();
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(Tilt(true));
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(Tilt(false));
        }

        private IEnumerator Tilt(bool on)
        {
            float fromR = _rt.localEulerAngles.z;
            if (fromR > 180f) fromR -= 360f;
            float fromS = _rt.localScale.x;
            yield return UITween.Run(0.25f, e =>
            {
                _rt.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Lerp(fromR, on && !locked ? -1.2f : 0f, e));
                _rt.localScale = Vector3.one *
                    Mathf.Lerp(fromS, on && !locked ? 1.045f : 1f, e);
                if (glow != null)
                {
                    var c = glow.color;
                    c.a = Mathf.Lerp(c.a, on && !locked ? 0.35f : 0f, e);
                    glow.color = c;
                }
            });
        }

        private IEnumerator Shake()
        {
            if (UISoundBank.Instance != null)
                UISoundBank.Instance.Play(UISoundBank.Instance.back, 0.7f, 0.7f);
            var home = _rt.anchoredPosition;
            yield return UITween.Run(0.35f, e =>
            {
                float damp = 1f - e;
                _rt.anchoredPosition = home + new Vector2(
                    Mathf.Sin(e * 40f) * 6f * damp, 0f);
            }, t => t);
            _rt.anchoredPosition = home;
        }
    }

}
