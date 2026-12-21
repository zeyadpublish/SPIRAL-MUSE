using System.Collections.Generic;
using System.IO;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Records Opening cutscene Play Mode at 960x540/15fps frames.</summary>
    [InitializeOnLoad]
    public static class OpeningRecorder
    {
        private const string Key = "Spiral.OpeningRecorder";
        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static Camera _cam;
        private static OpeningCutscene _dir;
        private static string _frames;
        private static int _idx;
        private static float _t;
        private static readonly List<string> _beats = new List<string>();
        private static string _lastBeat = "";

        static OpeningRecorder() => EditorApplication.update += Tick;

        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            _frames = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/opening_frames"));
            if (Directory.Exists(_frames)) Directory.Delete(_frames, true);
            Directory.CreateDirectory(_frames);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
            Debug.Log("[OpeningRec] play mode, frames -> " + _frames);
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (_cam == null)
            {
                _cam = Camera.main;
                _dir = Object.FindFirstObjectByType<OpeningCutscene>();
                if (_dir) _dir.autoLoadNext = false;
                Time.captureFramerate = 15;
                _rt = new RenderTexture(960, 540, 24);
                _tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                _idx = 0; _t = 0f; _beats.Clear(); _lastBeat = "";
                if (_frames == null) _frames = Path.GetFullPath(Path.Combine(
                    Application.dataPath, "..", "Assets_Raw/Core/_previews/opening_frames"));
                Directory.CreateDirectory(_frames);
            }
            if (_cam == null || _dir == null) return;
            _t += 1f / 15f;
            if (_dir.Beat != _lastBeat) { _lastBeat = _dir.Beat; _beats.Add($"{_t:F1}s {_lastBeat}"); }

            var prev = _cam.targetTexture;
            _cam.targetTexture = _rt;
            _cam.Render();
            _cam.targetTexture = prev;
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_frames, $"f_{_idx:D3}.png"), _tex.EncodeToPNG());
            _idx++;

            if (_dir.Beat == "gameplay_begins" || _t > 55f)
            {
                SessionState.SetBool(Key, false);
                Time.captureFramerate = 0;
                string result = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                    "Assets_Raw/Core/_previews/opening_result.txt"));
                File.WriteAllText(result,
                    $"frames={_idx} duration={_t:F1}s\n" + string.Join("\n", _beats) + "\n");
                Debug.Log("[OpeningRec] DONE frames=" + _idx);
                EditorApplication.isPlaying = false;
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
        }
    }
}
