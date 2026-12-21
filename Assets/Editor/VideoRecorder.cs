using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Records a ~56 s scripted Play Mode "try" sequence of the Testbed
    /// at 960x540 / 24 fps as JPG frames (encoded to MP4 externally).
    /// Beats: lantern idle, run east w/ AI companion, crouch-sneak,
    /// bow/rope crate drop, flashlight sweep, umbrella glide, run to
    /// statue + mirror portal finale. Uses existing test hooks only.
    /// </summary>
    [InitializeOnLoad]
    public static class VideoRecorder
    {
        private const string Key = "Spiral.VideoRecorder";
        private const int W = 960, H = 540, Fps = 24;
        private const float Duration = 56f;

        private static bool _started;
        private static float _t0;
        private static float _timeOffset;
        private static int _lastFrameCount = -1;
        private static int _nextIndex;
        private static string _dir;
        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static Camera _cam;
        private static GameObject _archer, _tinkerer;
        private static WeightedChildController _aCtrl;
        private static CompanionAI _ai;
        private static readonly HashSet<string> _fired = new HashSet<string>();
        private static readonly List<string> _log = new List<string>();

        static VideoRecorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Record Try Video")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/video_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _timeOffset = 0f;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Video] Entering Play Mode, frames -> " + _dir);
        }

        public static void StartFinale()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/video_frames_finale"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _timeOffset = 42f;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Video] Finale segment, frames -> " + _dir);
        }

        private static bool Once(string id) => _fired.Add(id);

        private static void Teleport(GameObject go, Vector3 pos, float rotY)
        {
            var cc = go.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
            var ctrl = go.GetComponent<WeightedChildController>();
            if (ctrl != null) ctrl.Launch(0f);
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
            if (Time.frameCount == _lastFrameCount) return;
            _lastFrameCount = Time.frameCount;

            if (!_started)
            {
                _started = true;
                _t0 = Time.time;
                _nextIndex = Mathf.RoundToInt(_timeOffset * Fps);
                _fired.Clear(); _log.Clear();
                Time.captureFramerate = Fps;
                _archer = GameObject.Find("Archer");
                _tinkerer = GameObject.Find("Tinkerer");
                _cam = Camera.main;
                if (_archer == null || _tinkerer == null || _cam == null)
                { Finish("FAIL missing Archer/Tinkerer/Camera"); return; }
                _aCtrl = _archer.GetComponent<WeightedChildController>();
                _ai = _tinkerer.GetComponent<CompanionAI>();
                _rt = new RenderTexture(W, H, 24);
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                Teleport(_archer, new Vector3(-3.6f, 0.02f, 0.3f), 90f);
                Teleport(_tinkerer, new Vector3(-2.7f, 0.02f, -0.4f), 90f);
                if (_ai != null) _ai.enabled = false;
                _aCtrl.SetTestInput(Vector2.zero);
                var diorama = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                if (diorama != null) diorama.Snap();
                _log.Add("start archer=" + _archer.transform.position);
            }

            float t = _timeOffset + (Time.time - _t0);
            Direct(t);
            Capture(t);
            if (t >= Duration) Finish(null);
        }

        private static void Direct(float t)
        {
            var bow = _archer.GetComponent<BowTool>();
            var flash = _archer.GetComponent<FlashlightTool>();
            var glider = _archer.GetComponent<UmbrellaGlider>();

            if (t < 6f) // 1 lantern idle
            {
                _aCtrl.SetTestInput(Vector2.zero);
            }
            else if (t < 14f) // 2 run east, AI follows
            {
                if (Once("run")) { if (_ai != null) _ai.enabled = true; }
                _aCtrl.SetTestInput(
                    _archer.transform.position.x < 0.2f ? Vector2.right : Vector2.zero,
                    sprint: true);
            }
            else if (t < 20f) // 3 crouch-sneak east
            {
                _aCtrl.SetTestInput(
                    _archer.transform.position.x < 3.4f ? Vector2.right : Vector2.zero,
                    crouch: true);
            }
            else if (t < 27f) // 4 bow aim + shoot rope
            {
                if (Once("bowsetup"))
                {
                    Teleport(_archer, new Vector3(-0.6f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-1.5f, 0.02f, -0.5f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    var rope = GameObject.Find("RopeTarget_HangingCrate");
                    Vector3 from = _archer.transform.position + Vector3.up * 0.55f;
                    Vector3 aim = (rope.transform.position + Vector3.up * 0.75f - from).normalized;
                    bow.SetAim(true, aim);
                    _aCtrl.SetTestInput(Vector2.zero);
                    var d = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                    if (d != null) d.Snap();
                }
                if (t >= 22.5f && Once("shoot"))
                {
                    bool shot = bow.Shoot();
                    _log.Add($"bow shot={shot} t={t:F1}");
                }
                if (t >= 24.5f && Once("bowdown")) bow.SetAim(false, Vector3.right);
            }
            else if (t < 34f) // 5 flashlight sweep, walk east
            {
                if (Once("flashsetup"))
                {
                    Teleport(_archer, new Vector3(4.6f, 0.02f, 0.2f), 90f);
                    Teleport(_tinkerer, new Vector3(3.9f, 0.02f, -0.6f), 90f);
                    if (_ai != null) _ai.enabled = true;
                    flash.SetOn(true);
                    var d = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                    if (d != null) d.Snap();
                }
                float yaw = 90f + Mathf.Sin((t - 27f) * 0.9f) * 55f;
                _archer.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                _aCtrl.SetTestInput(t < 32.5f ? Vector2.right * 0.6f : Vector2.zero);
            }
            else if (t < 42f) // 6 umbrella glide off height
            {
                if (Once("glidesetup"))
                {
                    flash.SetOn(false);
                    Teleport(_archer, new Vector3(-6.2f, 2.6f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-6.8f, 0.02f, -0.5f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    glider.SetHold(true);
                    var d = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                    if (d != null) d.Snap();
                }
                _aCtrl.SetTestInput(Vector2.right);
                if (_aCtrl.IsGrounded && t > 36f && Once("landed"))
                {
                    glider.SetHold(false);
                    _log.Add($"glide landed t={t:F1} x={_archer.transform.position.x:F2}");
                }
            }
            else if (t < 50f) // 7 run east past statue
            {
                if (Once("finalrun"))
                {
                    glider.SetHold(false);
                    Teleport(_archer, new Vector3(9.7f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(9.0f, 0.02f, -0.6f), 90f);
                    if (_ai != null) _ai.enabled = true;
                    var d = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                    if (d != null) d.Snap();
                }
                bool sneak = _archer.transform.position.x > 9.3f;
                _aCtrl.SetTestInput(
                    _archer.transform.position.x < 11.6f ? Vector2.right : Vector2.zero,
                    crouch: sneak, sprint: !sneak);
            }
            else // 8 mirror finale
            {
                if (Once("mirror"))
                {
                    flash.SetOn(true);
                    _log.Add($"mirror archer={_archer.transform.position}");
                }
                _aCtrl.SetTestInput(
                    _archer.transform.position.x < 12.2f ? Vector2.right * 0.7f : Vector2.zero);
            }
        }

        private static void Capture(float t)
        {
            int index = Mathf.RoundToInt(t * Fps);
            if (index < _nextIndex) return;
            _cam.targetTexture = _rt;
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            _tex.Apply();
            _cam.targetTexture = null;
            RenderTexture.active = null;
            byte[] jpg = _tex.EncodeToJPG(82);
            // Fill any skipped indices with this frame to keep CFR.
            for (int i = _nextIndex; i <= index; i++)
                File.WriteAllBytes(Path.Combine(_dir, $"frame_{i:D4}.jpg"), jpg);
            _nextIndex = index + 1;
        }

        private static void Finish(string error)
        {
            if (error != null) _log.Add(error);
            _log.Add($"frames={_nextIndex} duration={Duration}s fps={Fps}");
            string logPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/video_result.txt"));
            File.WriteAllLines(logPath, _log);
            Debug.Log("[Video] DONE frames=" + _nextIndex);
            Time.captureFramerate = 0;
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
