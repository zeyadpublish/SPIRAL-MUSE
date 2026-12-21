using System.Collections;
using Spiral.Core;
using Spiral.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>
    /// Main menu + lobby shell (Phase 1e). Panels are wired by the
    /// editor builder; this controller owns navigation state:
    /// Main (Continue/New Game/Co-op/Solo/Settings/Quit),
    /// Chapter select (locked states from save), Co-op lobby
    /// (host/join direct-IP today, online code when Services linked),
    /// Settings (quality/volume stubs), Pause overlay in-game.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject mainPanel;
        public GameObject chapterPanel;
        public GameObject coopPanel;
        public GameObject settingsPanel;

        [Header("Main")]
        public Button continueButton;
        public Button newGameButton;
        public Button coopButton;
        public Button soloButton;
        public Button settingsButton;
        public Button quitButton;

        [Header("Chapters (index 0..5, locked beyond save progress)")]
        public Button[] chapterButtons;
        public Text[] chapterLabels;

        [Header("Co-op lobby")]
        public InputField addressField;
        public InputField lobbyCodeField;
        public Button hostButton;
        public Button joinButton;
        public Button hostOnlineButton;
        public Button joinOnlineButton;
        public Text coopStatusText;

        [Header("Settings")]
        public Slider volumeSlider;
        public Dropdown qualityDropdown; // legacy v2, unused in v3
        public Text qualityValueText;
        public Button qualityPrevButton;
        public Button qualityNextButton;
        public AccessibilitySettings accessibility;
        public Slider textSizeSlider;
        public Slider textColourSlider;
        public Slider bgOpacitySlider;
        public CanvasGroup fadeGroup;
        public GameObject titleGroup;
        public GameObject chapterBackdrop; // v6 spiral plain
        public GameObject mainBackdrop; // corridor, hidden on plain

        public string gameplayScene = "Testbed";
        public CoopNetworkManager coop;

        private GameObject _characterPanel;

        private void Start()
        {
            if(fadeGroup!=null)fadeGroup.alpha=0f; ShowImmediate(mainPanel); Debug.Log("[Menu] Start visible (no chapter chooser)");
            bool hasSave = SaveSystem.HasSave;
            if (continueButton != null) continueButton.interactable = hasSave;
            // Zeyad flow: chapters are NOT chooseable.
            if (chapterPanel != null) chapterPanel.SetActive(false);
            BuildCharacterPanel();
            Wire();
            if (coop != null)
                coop.OnStatusChanged += s =>
                { if (coopStatusText != null) coopStatusText.text = s; };
        }

        private void Wire()
        {
            continueButton?.onClick.AddListener(() => CampaignFlow.ContinueSaved());
            // REAL 3D skin select scene (Mira/Ren models, no boxes)
            newGameButton?.onClick.AddListener(() =>
                SceneManager.LoadScene("SkinSelect", LoadSceneMode.Single));
            soloButton?.onClick.AddListener(() =>
                SceneManager.LoadScene("SkinSelect", LoadSceneMode.Single));
            coopButton?.onClick.AddListener(() => Show(coopPanel));
            settingsButton?.onClick.AddListener(() => Show(settingsPanel));
            quitButton?.onClick.AddListener(() =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            if (chapterButtons != null)
                foreach (var b in chapterButtons)
                    if (b != null) { b.interactable = false; b.gameObject.SetActive(false); }
            hostButton?.onClick.AddListener(() =>
            { if (coop != null && coop.StartHostLocal()) LoadGameplay(); });
            joinButton?.onClick.AddListener(() =>
            {
                if (coop != null && coop.StartClientLocal(
                        addressField != null && addressField.text.Length > 0
                            ? addressField.text : "127.0.0.1"))
                    LoadGameplay();
            });
            hostOnlineButton?.onClick.AddListener(async () =>
            { if (coop != null && await coop.StartHostOnlineAsync()) LoadGameplay(); });
            joinOnlineButton?.onClick.AddListener(async () =>
            {
                if (coop != null && lobbyCodeField != null &&
                    await coop.StartClientOnlineAsync(lobbyCodeField.text))
                    LoadGameplay();
            });
            volumeSlider?.onValueChanged.AddListener(
                v => AudioListener.volume = v);
            qualityDropdown?.onValueChanged.AddListener(
                q => QualitySettings.SetQualityLevel(q, true));
            RefreshQuality();
            qualityPrevButton?.onClick.AddListener(() => StepQuality(-1));
            qualityNextButton?.onClick.AddListener(() => StepQuality(1));
            if (accessibility != null)
            {
                if (textSizeSlider != null)
                { textSizeSlider.value = accessibility.TextScale;
                  textSizeSlider.onValueChanged.AddListener(
                      v => accessibility.TextScale = v); }
                if (textColourSlider != null)
                { textColourSlider.value = accessibility.TextWarmth;
                  textColourSlider.onValueChanged.AddListener(
                      v => accessibility.TextWarmth = v); }
                if (bgOpacitySlider != null)
                { bgOpacitySlider.value = accessibility.BackgroundOpacity;
                  bgOpacitySlider.onValueChanged.AddListener(
                      v => accessibility.BackgroundOpacity = v); }
            }
        }

        private bool _switching;
        public void Show(GameObject panel)
        {
            // v3: fade through black, backdrop continuous
            if (!Application.isPlaying || fadeGroup == null || _switching)
            { ShowImmediate(panel); return; }
            StartCoroutine(FadeShow(panel));
        }
        private IEnumerator FadeShow(GameObject panel)
        {
            _switching = true;
            yield return UITween.FadeGroup(fadeGroup, fadeGroup.alpha, 1f, 0.28f);
            ShowImmediate(panel);
            yield return UITween.FadeGroup(fadeGroup, 1f, 0f, 0.42f);
            _switching = false;
        }
        public void ShowImmediate(GameObject panel)
        {
            if (panel == chapterPanel) panel = mainPanel; // chooser removed
            foreach (var p in new[] { mainPanel, chapterPanel, coopPanel, settingsPanel, _characterPanel })
                if (p != null) p.SetActive(p == panel);
            if (titleGroup != null) titleGroup.SetActive(panel == mainPanel);
            if (chapterBackdrop != null)
                chapterBackdrop.SetActive(panel == chapterPanel);
            if (mainBackdrop != null)
                mainBackdrop.SetActive(panel != chapterPanel);
            // v8 exact-ref overlays follow panel
            bool chap = false; // chapter chooser removed
            foreach (var n in new[] { "RefMarkerGlow",
                         "RefChapterSelector", "ChapterUI" })
            {
                var go = GameObject.Find(n);
                if (go != null) go.SetActive(chap);
                else
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var g in all)
                        if (g.name == n && g.scene.IsValid())
                            g.SetActive(chap);
                }
            }
            foreach (var n in new[] { "RefEyeL", "RefEyeR",
                         "RefHouseGlow" })
            {
                var go = GameObject.Find(n);
                if (go != null) go.SetActive(!chap);
            }
        }
        private void RefreshQuality()
        {
            if (qualityValueText != null)
                qualityValueText.text =
                    QualitySettings.names[QualitySettings.GetQualityLevel()];
        }
        private void StepQuality(int dir)
        {
            int n = QualitySettings.names.Length;
            int q = (QualitySettings.GetQualityLevel() + dir + n) % n;
            QualitySettings.SetQualityLevel(q, true);
            RefreshQuality();
        }

        public void BackToMain() => Show(mainPanel);

        private void RefreshChapters()
        {
            int unlocked = 1;
            var data = SaveSystem.Load();
            if (data != null) unlocked = Mathf.Clamp(data.chapter, 1, 6);
            if (chapterButtons == null) return;
            for (int i = 0; i < chapterButtons.Length; i++)
            {
                bool open = i + 1 <= unlocked;
                if (chapterButtons[i] != null)
                {
                    chapterButtons[i].interactable = open;
                    var mfx = chapterButtons[i]
                        .GetComponent<MirrorChapterFX>();
                    if (mfx != null)
                    {
                        mfx.unlocked = open;
                        if (mfx.drape != null) mfx.drape.SetActive(!open);
                    }
                    var dfx = chapterButtons[i]
                        .GetComponent<DoorwayChapterFX>();
                    if (dfx != null) { dfx.unlocked = open; dfx.Refresh(); }
                }
                if (chapterLabels != null && i < chapterLabels.Length &&
                    chapterLabels[i] != null)
                {
                    string[] names = {
                        "I.\nTHE SUNKEN\nNECROPOLIS",
                        "II.\nTHE CANDY\nFACTORY",
                        "III.\nTHE FLOATING\nCARNEVALE",
                        "IV.\nTHE ABANDONED\nINSTITUTE",
                        "V.\nTHE FOUNDRY\nOF HOLLOWS",
                        "VI.\nTHE MIRROR\nLIGHTHOUSE" };
                    chapterLabels[i].text = names[i];
                    chapterLabels[i].color = open
                        ? new Color(1f, 0.78f, 0.42f, 1f)   // gold
                        : new Color(0.78f, 0.74f, 0.66f, 0.5f); // bone dim
                }
            }
        }


        /// <summary>Singleplayer skin choice: Mira or Ren; the other
        /// becomes the AI companion. Then Opening -> Ch1 instantly.</summary>
        private void BuildCharacterPanel()
        {
            var canvas = GetComponentInParent<Canvas>() ??
                         FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            _characterPanel = new GameObject("CharacterPanel",
                typeof(RectTransform));
            _characterPanel.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)_characterPanel.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bg = _characterPanel.AddComponent<Image>();
            bg.color = new Color(0.01f, 0.05f, 0.06f, 0.88f);
            MakeLabel(_characterPanel.transform, "Choose your skin",
                new Vector2(0, 240), 44);
            MakeLabel(_characterPanel.transform,
                "The other child stays with you", new Vector2(0, 185), 22);
            MakeChoice(_characterPanel.transform, "MIRA\nthe Archer",
                new Vector2(-260, -20), () => CampaignFlow.StartNewGame("Mira"));
            MakeChoice(_characterPanel.transform, "REN\nthe Tinkerer",
                new Vector2(260, -20), () => CampaignFlow.StartNewGame("Ren"));
            MakeChoice(_characterPanel.transform, "Back",
                new Vector2(0, -300), () => Show(mainPanel), 200, 56, 24);
            _characterPanel.SetActive(false);
        }

        private static void MakeLabel(Transform parent, string text,
                                      Vector2 pos, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 70);
            var t = go.AddComponent<Text>();
            t.text = text; t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.color = new Color(0.92f, 0.88f, 0.78f, 1f);
        }

        private static void MakeChoice(Transform parent, string text,
            Vector2 pos, UnityEngine.Events.UnityAction onClick,
            float w = 380, float h = 300, int size = 40)
        {
            var go = new GameObject("Choice_" + text.Split('\n')[0],
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.10f, 0.11f, 0.92f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            MakeLabel(go.transform, text, Vector2.zero, size);
        }

        public void ChooseCharacter(string character) =>
            CampaignFlow.StartNewGame(character);
        public GameObject CharacterPanel => _characterPanel;

        private void LoadGameplay(int chapter = 1)
        {
            Debug.Log($"[Menu] Loading {gameplayScene} (chapter {chapter})");
            string target=chapter<=1?"Opening":gameplayScene; SceneManager.LoadScene(target, LoadSceneMode.Single);
        }
    }
}
