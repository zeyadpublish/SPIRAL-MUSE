using System.IO;
using Spiral.CameraRig;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Headless Play Mode smoke test: enter Play Mode on Testbed, drive
    /// Archer with programmatic test input, verify movement + animator
    /// Speed + camera follow, capture screenshot, write result file, exit.
    /// State survives domain reload via SessionState.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeSmokeTest
    {
        private const string Key = "Spiral.PlayModeSmoke";
        private static double _startTime;
        private static Vector3 _archerStart;
        private static Vector3 _camStart;
        private static float _maxAnimSpeed;
        private static bool _recorded;

        static PlayModeSmokeTest()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("SPIRAL/Play Mode Smoke Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Smoke] Entering Play Mode...");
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

            var archer = GameObject.Find("Archer");
            if (archer == null) { Finish("FAIL: Archer not found"); return; }
            var controller = archer.GetComponent<WeightedChildController>();
            var animator = archer.GetComponent<Animator>();
            var cam = Camera.main;
            var diorama = cam != null ? cam.GetComponent<SplineDioramaCamera>() : null;
            if (controller == null) { Finish("FAIL: no WeightedChildController"); return; }

            if (!_recorded)
            {
                _recorded = true;
                _startTime = EditorApplication.timeSinceStartup;
                _archerStart = archer.transform.position;
                _camStart = cam != null ? cam.transform.position : Vector3.zero;
                controller.SetTestInput(new Vector2(1f, 0f), sprint: true); // run east
                Debug.Log($"[Smoke] Start archer={_archerStart} cam={_camStart}");
                return;
            }

            if (animator != null)
                _maxAnimSpeed = Mathf.Max(_maxAnimSpeed, animator.GetFloat("Speed"));

            double elapsed = EditorApplication.timeSinceStartup - _startTime;
            if (elapsed < 3.0) return;

            controller.ClearTestInput();
            Vector3 archerEnd = archer.transform.position;
            Vector3 camEnd = cam != null ? cam.transform.position : Vector3.zero;
            float moved = Vector3.Distance(
                new Vector3(_archerStart.x, 0, _archerStart.z),
                new Vector3(archerEnd.x, 0, archerEnd.z));
            float camMoved = Vector3.Distance(_camStart, camEnd);

            string shot = CapturePlayMode(cam);
            string result =
                $"archerStart={_archerStart} archerEnd={archerEnd} moved={moved:F2}m " +
                $"maxAnimSpeed={_maxAnimSpeed:F2} camStart={_camStart} camEnd={camEnd} " +
                $"camMoved={camMoved:F2}m railT={(diorama != null ? diorama.RailT : -1f):F3} " +
                $"grounded={controller.IsGrounded} screenshot={shot} " +
                $"verdict={(moved > 1f && _maxAnimSpeed > 0.5f && camMoved > 0.3f ? "PASS" : "FAIL")}";
            Finish(result);
        }

        private static string CapturePlayMode(Camera cam)
        {
            if (cam == null) return "no-camera";
            const int w = 960, h = 540;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/Unity_PlayMode.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            return outPath;
        }

        private static void Finish(string result)
        {
            Debug.Log("[Smoke] " + result);
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/playmode_result.txt"));
            File.WriteAllText(outPath, result + "\n");
            SessionState.SetBool(Key + ".done", true);
            _recorded = false;
            _maxAnimSpeed = 0f;
            EditorApplication.isPlaying = false;
        }
    }
}
