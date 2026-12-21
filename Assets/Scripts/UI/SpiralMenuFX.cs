using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>
    /// Premium horror menu presentation: breathing/flickering title,
    /// scrolling fog + dust, parallax backdrop drift, hover-animated items.
    /// </summary>
    public class SpiralMenuFX : MonoBehaviour
    {
        [Header("Title")]
        public Text titleText;
        public Text subtitleText;
        public Image spiralGlyph;
        [Header("Atmosphere")]
        public RawImage fogA, fogB;
        public RectTransform backdrop;
        public ParticleSystem dust;
        [Header("Transition")]
        public CanvasGroup fadeGroup;
        public Image irisImage;
        public bool quietMode; // v3: no glitch, no iris, slower breathe

        private float _nextGlitch = float.MaxValue;
        private bool _glitching;
        private Vector2 _backdropHome;

        private void Start()
        {
            if (backdrop != null) _backdropHome = backdrop.anchoredPosition;
            _nextGlitch = quietMode ? float.MaxValue : Time.unscaledTime + Random.Range(9f, 14f);
            if (UISoundBank.Instance != null) UISoundBank.Instance.StartMenuMusic();
            StartCoroutine(IntroSequence());
        }

        private IEnumerator IntroSequence()
        {
            // fade in from black, title letters settle, subtitle whispers in
            if (fadeGroup != null)
            {
                fadeGroup.alpha = 1f;
                StartCoroutine(UITween.FadeGroup(fadeGroup, 1f, 0f, 1.6f));
            }
            if (titleText != null)
            {
                var g = titleText.GetComponent<CanvasGroup>();
                if (g == null) g = titleText.gameObject.AddComponent<CanvasGroup>();
                yield return UITween.SlideFade(titleText.rectTransform, g,
                    new Vector2(0f, -26f), 1.4f);
            }
            if (subtitleText != null)
            {
                var g = subtitleText.GetComponent<CanvasGroup>();
                if (g == null) g = subtitleText.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                yield return new WaitForSecondsRealtime(0.35f);
                yield return UITween.FadeGroup(g, 0f, 0.85f, 1.2f);
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            // title breathe: slow scale + alpha swell
            if (titleText != null)
            {
                float s = 1f + (quietMode ? 0.005f : 0.012f) * Mathf.Sin(t * 0.55f);
                titleText.transform.localScale = Vector3.one * s;
                if (!_glitching)
                    titleText.color = new Color(0.90f, 0.87f, 0.80f,
                        0.94f + 0.06f * Mathf.Sin(t * 0.8f + 1f));
            }
            if (spiralGlyph != null)
                spiralGlyph.transform.Rotate(0f, 0f, -6f * Time.unscaledDeltaTime);
            // fog scroll, two layers opposite drift
            ScrollFog(fogA, new Vector2(0.008f, 0.0015f));
            ScrollFog(fogB, new Vector2(-0.005f, 0.0025f));
            // backdrop parallax drift + mouse lean
            if (backdrop != null)
            {
                Vector2 drift = new Vector2(Mathf.Sin(t * 0.07f) * 14f,
                                            Mathf.Cos(t * 0.05f) * 8f);
                Vector2 mp = UnityEngine.InputSystem.Mouse.current != null
                    ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : new Vector2(Screen.width / 2f, Screen.height / 2f);
                Vector2 mouse = new Vector2(
                    (mp.x / Mathf.Max(1, Screen.width) - 0.5f) * -18f,
                    (mp.y / Mathf.Max(1, Screen.height) - 0.5f) * -10f);
                backdrop.anchoredPosition = Vector2.Lerp(
                    backdrop.anchoredPosition, _backdropHome + drift + mouse,
                    Time.unscaledDeltaTime * 1.5f);
            }
            // occasional glitch sting
            if (t > _nextGlitch)
            {
                _nextGlitch = t + Random.Range(6f, 13f);
                StartCoroutine(Glitch());
            }
        }

        private void ScrollFog(RawImage fog, Vector2 speed)
        {
            if (fog == null) return;
            var r = fog.uvRect;
            r.x += speed.x * Time.unscaledDeltaTime;
            r.y += speed.y * Time.unscaledDeltaTime;
            fog.uvRect = r;
        }

        private IEnumerator Glitch()
        {
            if (titleText == null || _glitching) yield break;
            _glitching = true;
            var home = titleText.rectTransform.anchoredPosition;
            var baseColor = new Color(0.90f,0.87f,0.80f,1f);
            if (UISoundBank.Instance != null && Random.value < 0.5f)
                UISoundBank.Instance.Play(UISoundBank.Instance.sting, 0.18f, 1.7f);
            for (int i = 0; i < 5; i++)
            {
                titleText.rectTransform.anchoredPosition = home +
                    new Vector2(Random.Range(-7f, 7f), Random.Range(-2f, 2f));
                titleText.color = new Color(0.65f, 0.12f, 0.14f, 1f);
                yield return new WaitForSecondsRealtime(0.035f);
                titleText.rectTransform.anchoredPosition = home;
                titleText.color = baseColor;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            titleText.rectTransform.anchoredPosition = home;
            titleText.color = baseColor;
            _glitching = false;
        }

        /// <summary>Fade to black with spiral iris closing, then callback.</summary>
        public IEnumerator TransitionOut(System.Action onDone)
        {
            if (UISoundBank.Instance != null) UISoundBank.Instance.StopMenuMusic(1f);
            if (irisImage != null && !quietMode)
            {
                irisImage.gameObject.SetActive(true);
                var rt = irisImage.rectTransform;
                yield return UITween.Run(1.1f, e =>
                {
                    float s = Mathf.Lerp(3.2f, 0.15f, e);
                    rt.localScale = Vector3.one * s;
                    rt.Rotate(0f, 0f, -140f * Time.unscaledDeltaTime);
                    var c = irisImage.color; c.a = e; irisImage.color = c;
                }, UITween.EaseInOut);
            }
            if (fadeGroup != null)
                yield return UITween.FadeGroup(fadeGroup, fadeGroup.alpha, 1f, 0.45f);
            onDone?.Invoke();
        }
    }
}
