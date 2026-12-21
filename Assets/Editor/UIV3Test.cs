using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI v3 Play Mode verification + screenshots + menu frames.</summary>
    [InitializeOnLoad]
    public static class UIV3Test
    {
        private const string Key = "Spiral.UI3Test";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _step, _frame;
        private static double _t0;
        private static bool _begun;

        static UIV3Test() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/UI V3 Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _step = 0; _frame = 0; _begun = false; Lines.Clear();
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
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prev; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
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
                Directory.CreateDirectory($"{Out}/menu_frames_v3");
                return;
            }
            double t = EditorApplication.timeSinceStartup - _t0;
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();

            switch (_step)
            {
                case 0 when t > 2.4:
                    var fx = ctrl.newGameButton.GetComponent<MenuItemFX3>();
                    fx.Select();
                    Lines.Add($"music={UISoundBank.Instance?.music?.isPlaying} " +
                              $"backClipNull={UISoundBank.Instance?.back == null}");
                    _step = 1; break;
                case 1 when t > 3.4:
                    var sel = ctrl.newGameButton.GetComponent<MenuItemFX3>();
                    var dim = ctrl.soloButton.GetComponent<MenuItemFX3>();
                    Lines.Add($"selected alpha={sel.CurrentAlpha:F2} " +
                              $"scale={sel.transform.localScale.x:F2} " +
                              $"dim alpha={dim.CurrentAlpha:F2}");
                    Shot("Unity_Menu_V3.png");
                    ctrl.ShowImmediate(ctrl.chapterPanel); _step = 2; break;
                case 2 when t > 5.6:
                    int draped = 0, glowing = 0;
                    foreach (var b in ctrl.chapterButtons)
                    {
                        var m = b.GetComponent<MirrorChapterFX>();
                        if (m.drape != null && m.drape.activeSelf) draped++;
                        if (m.unlocked) glowing++;
                    }
                    Lines.Add($"mirrors={ctrl.chapterButtons.Length} " +
                              $"unlocked={glowing} draped={draped}");
                    Shot("Unity_ChapterSelect_V3.png");
                    ctrl.ShowImmediate(ctrl.settingsPanel); _step = 3; break;
                case 3 when t > 7.6:
                    var acc = ctrl.accessibility;
                    acc.TextScale = 1.25f; acc.BackgroundOpacity = 0.8f;
                    Lines.Add($"accessibility textScale={acc.TextScale} " +
                              $"bg={acc.BackgroundOpacity} " +
                              $"quality={ctrl.qualityValueText.text}");
                    Shot("Unity_Settings_V3.png");
                    acc.TextScale = 1f; acc.BackgroundOpacity = 0.55f;
                    ctrl.ShowImmediate(ctrl.mainPanel); _step = 4; break;
                case 4 when t > 9.2:
                    if (_frame < 72)
                    {
                        if (_frame == 18)
                            ctrl.coopButton.GetComponent<MenuItemFX3>().Select();
                        if (_frame == 42)
                            ctrl.settingsButton.GetComponent<MenuItemFX3>().Select();
                        Shot($"menu_frames_v3/f_{_frame:D3}.png");
                        _frame++;
                        _t0 = EditorApplication.timeSinceStartup - 9.2 - _frame / 12.0;
                    }
                    else
                    {
                        Lines.Add($"menu frames={_frame}");
                        SceneManager.LoadScene("Testbed");
                        _step = 5; _t0 = EditorApplication.timeSinceStartup;
                    }
                    break;
                case 5 when t > 2.2:
                    var pm = Object.FindFirstObjectByType<PauseMenu>();
                    Lines.Add($"pause={(pm != null)} ingameUI={(InGameUI.Instance != null)}");
                    pm.SetPaused(true);
                    _step = 6; break;
                case 6 when t > 3.4:
                    Shot("Unity_Pause_V3.png");
                    var pm2 = Object.FindFirstObjectByType<PauseMenu>();
                    pm2.SetPaused(false);
                    var report = PlaytimeAuditor.AuditLoadedScenes();
                    Lines.Add("auditor:\n" + report.ToTable());
                    File.WriteAllText($"{Out}/ui_v3_result.txt",
                        string.Join("\n", Lines));
                    Debug.Log("[UI3] Test done:\n" + string.Join("\n", Lines));
                    SessionState.SetBool(Key + ".done", true);
                    EditorApplication.isPlaying = false;
                    _step = 99; break;
            }
        }
    }
}
