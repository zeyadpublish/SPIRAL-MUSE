using System.Collections.Generic;
using System.IO;
using Spiral.Player;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>HERO_Characters verification: SkinSelect idle/select,
    /// then Ch1_Act1 gameplay walk/run with test input.</summary>
    [InitializeOnLoad]
    public static class HeroRecorder
    {
        private const string Key = "Spiral.HeroTest";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _frame, _stage;
        private static float _stageAt, _startAt, _finishAt; private static int _tick;

        static HeroRecorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/HERO Characters Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SkinSelect.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _stage = 0; _stageAt = 0; _startAt = 0;
            Lines.Clear();
            var dir = $"{Out}/hero_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorApplication.isPlaying = true;
        }

        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static void Shot()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_rt == null)
            {
                _rt = new RenderTexture(640, 360, 24);
                _tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
                // include overlay UI (glyph) in camera render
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
            _tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out, $"hero_frames/f_{_frame:D3}.png")),
                _tex.EncodeToPNG());
            _frame++;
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
            float now = Time.realtimeSinceStartup;
            if (_finishAt > 0)
            {
                if (now - _finishAt > 8f)
                {
                    EditorApplication.isPlaying = false;
                    EditorApplication.Exit(0);
                }
                return;
            }
            if (_startAt == 0) { _startAt = now; _stageAt = now; }
            if (_finishAt == 0 && (_tick++ % 2 == 0) && _frame < 600) Shot();
            string scene = SceneManager.GetActiveScene().name;
            switch (_stage)
            {
                case 0: // skin select idle, then select Ren
                    if (scene != "SkinSelect" || now - _stageAt < 6f) return;
                    var mira = GameObject.Find("Mira_Real3D");
                    var hr = mira ? mira.GetComponentInChildren<Renderer>() : null;
                    Lines.Add($"mira pos={(mira ? mira.transform.position.ToString() : "?")} active={(mira && mira.activeInHierarchy)} rend={(hr ? hr.enabled + " bounds=" + hr.bounds.center + hr.bounds.size : "?")}");
                    var ctrl = Object.FindFirstObjectByType<SkinSelectController>();
                    Lines.Add($"skin heroModels={Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length} sel={(ctrl ? ctrl.SelectedName : "?")}");
                    if (ctrl) ctrl.Select(1);
                    _stage = 1; _stageAt = now; break;
                case 1:
                    if (now - _stageAt < 6f) return;
                    SceneManager.LoadScene("Ch1_Act1");
                    _stage = 2; _stageAt = now; break;
                case 2: // gameplay walk/run
                    if (scene != "Ch1_Act1") return;
                    var kids = Object.FindObjectsByType<WeightedChildController>(FindObjectsSortMode.None);
                    foreach (var k in kids)
                        k.SetTestInput(new Vector2(-1f, 0f), sprint: now - _stageAt > 5f);
                    if (now - _stageAt < 10f) return;
                    foreach (var k in kids)
                    {
                        var a = k.GetComponentInChildren<Animator>();
                        Lines.Add($"kid {k.name} pos={k.transform.position} animHuman={(a && a.isHuman)} state={(a ? a.GetCurrentAnimatorStateInfo(0).shortNameHash : 0)}");
                    }
                    Finish(); break;
            }
        }

        private static void Finish()
        {
            Lines.Add($"frames={_frame}");
            File.WriteAllLines(Path.Combine(Application.dataPath, "..", Out, "hero_result.txt"), Lines);
            SessionState.SetBool(Key + ".done", true);
            Debug.Log("HERO_REC_DONE " + string.Join(" | ", Lines));
            _finishAt = Time.realtimeSinceStartup; // let screenshots flush
        }
    }
}
