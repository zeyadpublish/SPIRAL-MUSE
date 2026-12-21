using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>
    /// Minimal no-HUD in-game UI: contextual prompts, callout ping,
    /// checkpoint whisper, death screen, chapter title card, secret toast,
    /// loading screen. Everything fades; nothing persists on screen.
    /// </summary>
    public class InGameUI : MonoBehaviour
    {
        public static InGameUI Instance { get; private set; }

        [Header("Prompt")]
        public CanvasGroup promptGroup;
        public Text promptText;
        [Header("Callout ping")]
        public RectTransform pingRing;
        public CanvasGroup pingGroup;
        [Header("Checkpoint whisper")]
        public CanvasGroup whisperGroup;
        public Text whisperText;
        [Header("Death")]
        public CanvasGroup deathGroup;
        public Text deathText;
        [Header("Chapter card")]
        public CanvasGroup chapterGroup;
        public Text chapterKicker;
        public Text chapterTitle;
        [Header("Secret toast")]
        public CanvasGroup secretGroup;
        public Text secretText;
        [Header("Loading")]
        public CanvasGroup loadingGroup;
        public Image loadingSpiral;
        public Text loadingTip;

        private Coroutine _promptAnim;
        private static readonly string[] Tips =
        {
            "The Archer cuts what the Tinkerer cannot reach.",
            "Crouch. The dark is listening.",
            "A callout is a promise: I am here.",
            "Heavy things move faster with two small hands.",
            "When the lantern dies, stay close.",
            "The Spiral remembers every statue you freed.",
        };

        private void Awake()
        {
            Instance = this;
            foreach (var g in new[] { promptGroup, pingGroup, whisperGroup,
                     deathGroup, chapterGroup, secretGroup, loadingGroup })
                if (g != null) { g.alpha = 0f; g.blocksRaycasts = false; }
        }

        private void Update()
        {
            if (loadingGroup != null && loadingGroup.alpha > 0.01f &&
                loadingSpiral != null)
                loadingSpiral.transform.Rotate(0f, 0f,
                    -90f * Time.unscaledDeltaTime);
        }

        public void ShowPrompt(string text)
        {
            if (promptGroup == null) return;
            promptText.text = text;
            if (_promptAnim != null) StopCoroutine(_promptAnim);
            _promptAnim = StartCoroutine(UITween.SlideFade(
                promptGroup.GetComponent<RectTransform>(), promptGroup,
                new Vector2(0f, -14f), 0.35f));
        }

        public void HidePrompt()
        {
            if (promptGroup == null) return;
            if (_promptAnim != null) StopCoroutine(_promptAnim);
            _promptAnim = StartCoroutine(
                UITween.FadeGroup(promptGroup, promptGroup.alpha, 0f, 0.3f));
        }

        public void CalloutPing(Vector2 screenPos)
        {
            if (pingRing == null) return;
            pingRing.position = screenPos;
            StartCoroutine(PingAnim());
        }

        private IEnumerator PingAnim()
        {
            yield return UITween.Run(0.9f, e =>
            {
                pingRing.localScale = Vector3.one * Mathf.Lerp(0.3f, 2.4f, e);
                pingGroup.alpha = (1f - e) * 0.85f;
            }, t => t);
            pingGroup.alpha = 0f;
        }

        public void CheckpointSaved()
        {
            if (whisperGroup == null) return;
            whisperText.text = "t h e   s p i r a l   r e m e m b e r s";
            if (UISoundBank.Instance != null) UISoundBank.Instance.Checkpoint();
            StartCoroutine(WhisperAnim());
        }

        private IEnumerator WhisperAnim()
        {
            var rt = whisperGroup.GetComponent<RectTransform>();
            yield return UITween.SlideFade(rt, whisperGroup,
                new Vector2(0f, 10f), 0.8f);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return UITween.FadeGroup(whisperGroup, 1f, 0f, 1.1f);
        }

        public IEnumerator DeathScreen(float holdSeconds = 2.2f)
        {
            if (UISoundBank.Instance != null) UISoundBank.Instance.Death();
            deathText.text = "S P I R A L";
            yield return UITween.FadeGroup(deathGroup, 0f, 1f, 1.4f);
            yield return UITween.ScalePulse(deathText.transform, 0.96f, 1f, 1.6f);
            yield return new WaitForSecondsRealtime(holdSeconds);
            yield return UITween.FadeGroup(deathGroup, 1f, 0f, 0.9f);
        }

        public IEnumerator ChapterCard(int chapter, string title)
        {
            chapterKicker.text = $"C H A P T E R   {chapter}";
            chapterTitle.text = title;
            if (UISoundBank.Instance != null)
                UISoundBank.Instance.Play(UISoundBank.Instance.unlock, 0.6f, 0.8f);
            var rt = chapterGroup.GetComponent<RectTransform>();
            yield return UITween.SlideFade(rt, chapterGroup,
                new Vector2(0f, -20f), 1.3f);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return UITween.FadeGroup(chapterGroup, 1f, 0f, 1.2f);
        }

        public void SecretFound(string name)
        {
            if (secretGroup == null) return;
            secretText.text = $"Spiral Statue freed — {name}";
            if (UISoundBank.Instance != null) UISoundBank.Instance.Secret();
            StartCoroutine(SecretAnim());
        }

        private IEnumerator SecretAnim()
        {
            var rt = secretGroup.GetComponent<RectTransform>();
            yield return UITween.SlideFade(rt, secretGroup,
                new Vector2(60f, 0f), 0.55f);
            yield return new WaitForSecondsRealtime(2.6f);
            yield return UITween.FadeGroup(secretGroup, 1f, 0f, 0.8f);
        }

        public IEnumerator ShowLoading()
        {
            loadingTip.text = Tips[Random.Range(0, Tips.Length)];
            yield return UITween.FadeGroup(loadingGroup, 0f, 1f, 0.5f);
        }

        public IEnumerator HideLoading() =>
            UITween.FadeGroup(loadingGroup, loadingGroup.alpha, 0f, 0.6f);
    }
}
