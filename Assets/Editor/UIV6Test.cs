using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI v6 verification: no mirrors in backdrop, menu /
    /// chapter-select / settings screenshots + frames for video.</summary>
    [InitializeOnLoad]
    public static class UIV6Test
    {
        private const string Key = "Spiral.UI6Test";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _frame;
        private static double _t0;
        private static bool _begun, _chapters, _settings, _backMain;

        static UIV6Test() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/UI V6 Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _begun = false;
            _chapters = _settings = _backMain = false;
            Lines.Clear();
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
                Directory.CreateDirectory($"{Out}/menu_frames_v6");
                int mirrors = 0;
                foreach (var go in Object.FindObjectsByType<GameObject>(
                             FindObjectsSortMode.None))
                    if (go.name.StartsWith("ChapterMirror") ||
                        go.name.StartsWith("MirrorDrape") ||
                        go.name.StartsWith("MirrorGlow")) mirrors++;
                int doorways = 0, angels = 0;
                foreach (var go in Object.FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                {
                    if (go.name.StartsWith("ShrineMarker")) doorways++;
                    if (go.name == "ReflectionBoss" ||
                        go.name == "SpiralTower") angels++;
                }
                foreach (var go in Object.FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                {
                    if (go.name.StartsWith("ChapterDoorway")) doorways++;
                    if (go.name.StartsWith("MenuAngel") &&
                        !go.name.EndsWith("Glow")) angels++;
                }
                Lines.Add($"backdropMirrors={mirrors} " +
                          $"mirrorFX={Object.FindObjectsByType<MirrorChapterFX>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} " +
                          $"doorways={doorways} angels={angels} " +
                          $"doorwayFX={Object.FindObjectsByType<DoorwayChapterFX>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
                return;
            }
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            if (ctrl == null) return;
            // frame-driven capture: one frame per tick, 132 @12fps = 11s
            if (_frame == 14)
            {
                ctrl.soloButton.GetComponent<MenuItemFX3>().Select();
                var items = new System.Collections.Generic.List<string>();
                foreach (var b in new[] { ctrl.continueButton,
                             ctrl.newGameButton, ctrl.soloButton,
                             ctrl.coopButton, ctrl.settingsButton,
                             ctrl.quitButton })
                    items.Add(b.name + "@" +
                        b.GetComponent<RectTransform>()
                         .anchoredPosition.y.ToString("F0"));
                Lines.Add("mainOrder=" + string.Join(",", items));
            }
            if (_frame == 30)
                ctrl.coopButton.GetComponent<MenuItemFX3>().Select();
            if (!_chapters && _frame == 44)
            {
                Shot("Unity_Menu_V6.png");
                ctrl.ShowImmediate(ctrl.chapterPanel);
                ctrl.chapterButtons[0].GetComponent<MenuItemFX3>().Select();
                _chapters = true;
            }
            if (_chapters && !_settings && _frame >= 50 &&
                (_frame - 50) % 6 == 0)
            {
                int idx = Mathf.Min(5, (_frame - 50) / 6);
                var fx = Object.FindFirstObjectByType<ChapterSelectFX>(
                    FindObjectsInactive.Include);
                if (fx != null)
                {
                    fx.Select(idx);
                    Lines.Add($"select={idx} headYaw=" +
                        fx.bossHead.rotation.eulerAngles.y.ToString("F1"));
                }
                ctrl.chapterButtons[idx]
                    .GetComponent<MenuItemFX3>().Select();
            }
            if (!_settings && _frame == 92)
            {
                Shot("Unity_ChapterSelect_V6.png");
                ctrl.ShowImmediate(ctrl.settingsPanel);
                _settings = true;
            }
            if (!_backMain && _frame == 122)
            {
                Shot("Unity_Settings_V6.png");
                ctrl.ShowImmediate(ctrl.mainPanel);
                ctrl.soloButton.GetComponent<MenuItemFX3>().Select();
                _backMain = true;
            }
            if (_frame < 146)
            {
                Shot($"menu_frames_v6/f_{_frame:D3}.png");
                _frame++;
                return;
            }
            Lines.Add($"menu frames={_frame} " +
                      $"chapterButtons={ctrl.chapterButtons.Length}");
            File.WriteAllText($"{Out}/ui_v6_result.txt",
                string.Join("\n", Lines));
            Debug.Log("[UI6] Test done:\n" + string.Join("\n", Lines));
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
        }
    }
}
