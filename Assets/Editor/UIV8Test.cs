using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>UI v8 exact-ref verification: main menu hover
    /// sequence + chapter selection gaze sequence, screenshots
    /// for side-by-side vs refs, frames for MENU_Exact.mp4.</summary>
    [InitializeOnLoad]
    public static class UIV8Test
    {
        private const string Key = "Spiral.UI8Test";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _frame;
        private static bool _begun, _chapters;

        static UIV8Test() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/UI V8 Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _begun = false; _chapters = false;
            Lines.Clear();
            EditorApplication.isPlaying = true;
        }

        private static void Shot(string name, int w = 1920, int h = 1080)
        {
            Directory.CreateDirectory(Out);
            string path = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out, name));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prev; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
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
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            if (ctrl == null) return;
            if (!_begun)
            {
                _begun = true;
                Directory.CreateDirectory($"{Out}/menu_frames_v8");
                Lines.Add("plates=" +
                    (GameObject.Find("RefMainPlate") != null) + "," +
                    (Resources.FindObjectsOfTypeAll<RefMenuFX>().Length));
                ctrl.continueButton.GetComponent<MenuItemFX3>()?.Select();
                return;
            }
            // main: hover down the list (frames 0-59)
            var items = new[] { ctrl.continueButton, ctrl.newGameButton,
                ctrl.soloButton, ctrl.coopButton, ctrl.settingsButton,
                ctrl.quitButton };
            if (_frame < 60 && _frame % 12 == 0)
            {
                int i = Mathf.Min(5, _frame / 12);
                items[i].GetComponent<MenuItemFX3>()?.Select();
                Lines.Add($"hover={i} {items[i].name}");
            }
            if (!_chapters && _frame == 60)
            {
                Shot("Unity_Menu_V8.png");
                ctrl.ShowImmediate(ctrl.chapterPanel);
                _chapters = true;
            }
            // chapters: gaze I -> VI (frames 66-131)
            if (_chapters && _frame >= 66 && (_frame - 66) % 13 == 0)
            {
                int idx = Mathf.Min(5, (_frame - 66) / 13);
                foreach (var fx in Resources
                             .FindObjectsOfTypeAll<RefMenuFX>())
                    if (fx.chapterMode) fx.SetSelected(idx);
                Lines.Add($"chapterSelect={idx}");
            }
            if (_frame == 140)
            {
                Shot("Unity_ChapterSelect_V8.png");
                ctrl.ShowImmediate(ctrl.mainPanel);
                ctrl.continueButton.GetComponent<MenuItemFX3>()?.Select();
            }
            if (_frame < 156)
            {
                Shot($"menu_frames_v8/f_{_frame:D3}.png", 960, 540);
                _frame++;
                return;
            }
            Lines.Add($"frames={_frame}");
            File.WriteAllText($"{Out}/ui_v8_result.txt",
                string.Join("\n", Lines));
            Debug.Log("[UI8] Test done:\n" + string.Join("\n", Lines));
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
        }
    }
}
