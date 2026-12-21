using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>Verify SkinSelect Mira/Ren do not sink: sample root Y
    /// at 0/3/10s of play, screenshot at 10s, write result, exit.</summary>
    [InitializeOnLoad]
    public static class SkinSinkVerify
    {
        private const string Key = "Spiral.SkinSink";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static float _startAt;
        private static int _stage;
        private static RenderTexture _rt;
        private static Texture2D _tex;

        static SkinSinkVerify() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Skin Sink Verify")]
        public static void Start()
        {
            EditorSceneManager.OpenScene(
                "Assets/Scenes/SkinSelect.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _startAt = 0; _stage = 0;
            Lines.Clear();
            EditorApplication.isPlaying = true;
        }

        private static string Sample(string label)
        {
            var m = GameObject.Find("Mira_Real3D");
            var r = GameObject.Find("Ren_Real3D");
            string s = $"{label} miraY={(m ? m.transform.position.y : float.NaN):F4} renY={(r ? r.transform.position.y : float.NaN):F4}";
            Lines.Add(s);
            Debug.Log("[SkinSink] " + s);
            return s;
        }

        private static void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_rt == null)
            {
                _rt = new RenderTexture(1280, 720, 24);
                _tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        c.planeDistance = 1f;
                    }
            }
            cam.targetTexture = _rt;
            cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out, name)), _tex.EncodeToPNG());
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
            if (SceneManager.GetActiveScene().name != "SkinSelect") return;
            float now = Time.realtimeSinceStartup;
            if (_startAt == 0) { _startAt = now; Sample("t0"); }
            float t = now - _startAt;
            if (_stage == 0 && t >= 3f) { Sample("t3"); _stage = 1; }
            if (_stage == 1 && t >= 10f)
            {
                Sample("t10");
                Shot("SKIN_Standing10s.png");
                File.WriteAllText($"{Out}/skin_sink_result.txt",
                    string.Join("\n", Lines));
                Debug.Log("[SkinSink] done\n" + string.Join("\n", Lines));
                SessionState.SetBool(Key + ".done", true);
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
    }
}
