using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>SKIN_Select verification video: real 3D Mira/Ren idle
    /// in forest theme, selection Mira -> Ren -> Mira, glyph + rim
    /// light follow. Frames to _previews/skin_frames.</summary>
    [InitializeOnLoad]
    public static class SkinSelectRecorder
    {
        private const string Key = "Spiral.SkinTest";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _frame, _stage;
        private static float _stageAt, _startAt;

        static SkinSelectRecorder() =>
            EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Skin Select Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene(
                "Assets/Scenes/SkinSelect.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _stage = 0; _stageAt = 0; _startAt = 0;
            Lines.Clear();
            var dir = $"{Out}/skin_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorApplication.isPlaying = true;
        }

        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static void Shot(string name = null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_rt == null)
            {
                _rt = new RenderTexture(960, 540, 24);
                _tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                    { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
            }
            cam.targetTexture = _rt; cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); _tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", Out,
                name ?? $"skin_frames/f_{_frame:D3}.png")), _tex.EncodeToPNG());
            if (name == null) _frame++;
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
            if (SceneManager.GetActiveScene().name != "SkinSelect")
                return;
            float now = Time.realtimeSinceStartup;
            if (_startAt == 0) { _startAt = now; _stageAt = now; }
            if (_frame < 300) Shot();
            var ctrl = Object.FindFirstObjectByType<SkinSelectController>();
            switch (_stage)
            {
                case 0:
                    if (ctrl == null || now - _stageAt < 5f) return;
                    Lines.Add($"skin scene mira3d={GameObject.Find("Mira_Real3D") != null} ren3d={GameObject.Find("Ren_Real3D") != null} sel={ctrl.SelectedName}");
                    Shot("SKIN_Select_Mira.png");
                    ctrl.Select(1);
                    _stage = 1; _stageAt = now; break;
                case 1:
                    if (now - _stageAt < 5f) return;
                    Lines.Add($"after select sel={ctrl.SelectedName} glyphX={ctrl.glyph.anchoredPosition.x:F0}");
                    Shot("SKIN_Select_Ren.png");
                    ctrl.Select(0);
                    _stage = 2; _stageAt = now; break;
                case 2:
                    if (now - _stageAt < 4f) return;
                    Lines.Add($"back sel={ctrl.SelectedName} glyphX={ctrl.glyph.anchoredPosition.x:F0}");
                    Finish(); break;
            }
        }

        private static void Finish()
        {
            Lines.Add($"frames={_frame}");
            File.WriteAllText($"{Out}/skin_result.txt",
                string.Join("\n", Lines));
            Debug.Log("[Skin] Test done:\n" + string.Join("\n", Lines));
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
    }
}
