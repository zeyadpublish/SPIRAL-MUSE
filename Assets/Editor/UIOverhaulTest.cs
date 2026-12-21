using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI overhaul Play Mode verification + screenshots + frames.</summary>
    [InitializeOnLoad]
    public static class UIOverhaulTest
    {
        private const string Key = "Spiral.UITest";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _step;
        private static double _t0;
        private static bool _begun;
        private static int _frame;

        static UIOverhaulTest() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/UI Overhaul Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _step = 0; _begun = false; _frame = 0; Lines.Clear();
            EditorApplication.isPlaying = true;
        }

        private static void Shot(string name)
        {
            Directory.CreateDirectory(Out);
            string path = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out, name));
            var cam = Camera.main;
            var rt = new RenderTexture(1920, 1080, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Lines.Add($"shot {name} bytes={new FileInfo(path).Length}");
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (SessionState.GetBool(Key + ".done", false))
                    SessionState.SetBool(Key, false);
                return;
            }
            if (!_begun)
            {
                _begun = true; _t0 = EditorApplication.timeSinceStartup;
                Directory.CreateDirectory($"{Out}/menu_frames");
                return;
            }
            double t = EditorApplication.timeSinceStartup - _t0;
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            var fx = Object.FindFirstObjectByType<SpiralMenuFX>();

            switch (_step)
            {
                case 0 when t > 2.2: // intro done, menu settled
                    Lines.Add($"menu title alpha={fx?.titleText?.color.a:F2} " +
                              $"music={UISoundBank.Instance?.music?.isPlaying}");
                    Shot("Unity_Menu_V2.png");
                    // hover New Game
                    Lines.Add($"ctrl={(ctrl != null)} btn={(ctrl?.newGameButton != null)}");
                    var item = ctrl.newGameButton.GetComponent<MenuItemFX>();
                    Lines.Add($"itemFx={(item != null)}");
                    if (item != null) item.OnPointerEnter(null);
                    _step = 1; break;
                case 1 when t > 3.0:
                    float slide = ctrl.newGameButton.GetComponent<RectTransform>()
                        .anchoredPosition.x;
                    Lines.Add($"hover slide x={slide:F0} (home 330, expect ~346)");
                    Shot("Unity_Menu_V2_Hover.png");
                    ctrl.Show(ctrl.chapterPanel);
                    _step = 2; break;
                case 2 when t > 4.2:
                    Lines.Add($"chapter panel active={ctrl.chapterPanel.activeSelf} " +
                              $"cards={ctrl.chapterButtons.Length}");
                    Shot("Unity_ChapterSelect_V2.png");
                    ctrl.Show(ctrl.settingsPanel);
                    _step = 3; break;
                case 3 when t > 5.2:
                    Shot("Unity_Settings_V2.png");
                    ctrl.Show(ctrl.mainPanel);
                    _step = 4; break;
                case 4 when t > 5.6:
                    // capture 6s of menu animation at ~12fps
                    if (_frame < 72)
                    {
                        Shot($"menu_frames/f_{_frame:D3}.png");
                        _frame++;
                        _t0 = EditorApplication.timeSinceStartup - 5.6 - _frame / 12.0;
                    }
                    else
                    {
                        Lines.Add($"menu frames captured={_frame}");
                        SceneManager.LoadScene("Testbed");
                        _step = 5; _t0 = EditorApplication.timeSinceStartup;
                    }
                    break;
                case 5 when t > 2.0:
                    var ui = InGameUI.Instance;
                    Lines.Add($"ingame ui={(ui != null)}");
                    ui.ShowPrompt("[E]  take the lantern");
                    ui.CheckpointSaved();
                    ui.SecretFound("I of V");
                    _step = 6; break;
                case 6 when t > 3.2:
                    Shot("Unity_InGameUI.png");
                    InGameUI.Instance.HidePrompt();
                    InGameUI.Instance.StartCoroutine(
                        InGameUI.Instance.ChapterCard(1, "The Sunken Necropolis"));
                    _step = 7; break;
                case 7 when t > 5.4:
                    Shot("Unity_ChapterCard.png");
                    _step = 8; break;
                case 8 when t > 9.6:
                    InGameUI.Instance.StartCoroutine(
                        InGameUI.Instance.DeathScreen(3f));
                    _step = 9; break;
                case 9 when t > 12.0:
                    Shot("Unity_DeathScreen.png");
                    var report = PlaytimeAuditor.AuditLoadedScenes();
                    Lines.Add("auditor:\n" + report.ToTable());
                    File.WriteAllText($"{Out}/ui_overhaul_result.txt",
                        string.Join("\n", Lines));
                    Debug.Log("[UI] Test done:\n" + string.Join("\n", Lines));
                    SessionState.SetBool(Key + ".done", true);
                    EditorApplication.isPlaying = false;
                    _step = 99; break;
            }
        }
    }
}
