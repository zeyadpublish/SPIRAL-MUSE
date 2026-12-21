using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Ch1 Act3 Play Mode traversal test + 56 s video capture.
    /// Beats per room: flooded entry run, tomb corridor, glass gallery
    /// (quiet), boost ledge area, bow rope shot, doll stealth crouch,
    /// valve turn + gate, mirror exit. Logs PASS/FAIL evidence.</summary>
    [InitializeOnLoad]
    public static class Ch1Act3Recorder
    {
        private const string Key = "Spiral.Ch1Act3Recorder";
        private const int W = 768, H = 432, Fps = 12;
        private const float Duration = 70f;
        private static bool _started; private static float _t0;
        private static int _lastFrame = -1, _nextIndex;
        private static string _dir;
        private static RenderTexture _rt; private static Texture2D _tex;
        private static Camera _cam; private static GameObject _archer, _tinkerer;
        private static WeightedChildController _aCtrl, _tCtrl; private static CompanionAI _ai;
        private static float _cartStartX; private static Transform _cart;
        private static readonly HashSet<string> _fired = new HashSet<string>();
        private static readonly List<string> _log = new List<string>();
        private static float _startX, _maxX;

        static Ch1Act3Recorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Ch1 Act3 Record+Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act3.unity", OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch1_act3_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Ch1Act3Rec] Play Mode, frames -> " + _dir);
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
            var dio = _cam != null ? _cam.GetComponent<CameraRig.SplineDioramaCamera>() : null;
            if (dio != null) dio.Snap();
        }

        private static void Beat(string id, float roomCx)
        {
            if (!Once(id)) return;
            Teleport(_archer, new Vector3(roomCx - 9f, 0.05f, 0.3f), 90f);
            Teleport(_tinkerer, new Vector3(roomCx - 10f, 0.05f, -0.6f), 90f);
            if (_ai != null) _ai.enabled = true;
            _log.Add($"{id} archerX={_archer.transform.position.x:F1}");
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (SessionState.GetBool(Key + ".done", false)) SessionState.SetBool(Key, false);
                return;
            }
            if (Time.frameCount == _lastFrame) return;
            _lastFrame = Time.frameCount;
            if (!_started)
            {
                _started = true; _t0 = Time.time; _nextIndex = 0;
                _fired.Clear(); _log.Clear();
                Time.captureFramerate = Fps;
                _archer = GameObject.Find("Archer"); _tinkerer = GameObject.Find("Tinkerer");
                _cam = Camera.main;
                if (_archer == null || _tinkerer == null || _cam == null)
                { Finish("FAIL missing Archer/Tinkerer/Camera"); return; }
                _aCtrl = _archer.GetComponent<WeightedChildController>();
                _tCtrl = _tinkerer.GetComponent<WeightedChildController>();
                _ai = _tinkerer.GetComponent<CompanionAI>();
                _rt = new RenderTexture(W, H, 24);
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                Teleport(_archer, new Vector3(-10f, 0.05f, 0.3f), 90f);
                Teleport(_tinkerer, new Vector3(-11f, 0.05f, -0.6f), 90f);
                _startX = _archer.transform.position.x; _maxX = _startX;
                _log.Add("start x=" + _startX);
            }
            float t = Time.time - _t0;
            Direct(t); Capture(t);
            _maxX = Mathf.Max(_maxX, _archer.transform.position.x);
            if (t >= Duration) Finish(null);
        }

        private static void Direct(float t)
        {
            if (t < 9f) // R1 zipline ride actually ridden
            {
                if (Once("zip"))
                {
                    Teleport(_archer, new Vector3(-6f, 3.6f, -1.5f), 90f);
                    Teleport(_tinkerer, new Vector3(-9f, 0.05f, 0.6f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    var zip = Object.FindFirstObjectByType<ZiplineRide>();
                    bool started = zip != null && zip.StartRide(_archer);
                    _log.Add("ziplineStarted=" + started);
                }
                _aCtrl.SetTestInput(Vector2.zero);
                if (t > 7.5f && Once("zipcheck"))
                {
                    var zip = Object.FindFirstObjectByType<ZiplineRide>();
                    _log.Add($"ziplineCompleted={zip != null && zip.Completed} progress={(zip != null ? zip.Progress : -1):F2} archerX={_archer.transform.position.x:F1}");
                    if (_ai != null) _ai.enabled = true;
                }
                if (t > 8f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else if (t < 21f) // R2 cart two-handle grab push actually pushed
            {
                if (Once("cart"))
                {
                    Teleport(_archer, new Vector3(52f - 7.6f, 0.05f, -0.55f), 90f);
                    Teleport(_tinkerer, new Vector3(52f - 7.6f, 0.05f, 0.55f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    var body = Object.FindFirstObjectByType<PushableBody>();
                    _cart = body != null ? body.transform : null;
                    _cartStartX = _cart != null ? _cart.position.x : 0f;
                    _log.Add("handles=" + string.Join(",", System.Array.ConvertAll(Object.FindObjectsByType<PushHandle>(FindObjectsSortMode.None), h => h.GrabPoint.ToString("F1"))));
                }
                if (t > 9.6f && Once("grab")) { _aCtrl.SetTestGrab(true); _tCtrl.SetTestGrab(true); }
                _aCtrl.SetTestInput(t > 10.2f ? Vector2.right : Vector2.zero);
                _tCtrl.SetTestInput(t > 10.2f ? Vector2.right : Vector2.zero);
                if (t > 20f && Once("cartcheck"))
                {
                    var pb = Object.FindFirstObjectByType<PushableBody>();
                    _log.Add($"cartDx={(_cart != null ? _cart.position.x - _cartStartX : 0f):F2} grabbingA={_aCtrl.IsGrabbing} grabbingT={_tCtrl.IsGrabbing} pushers={(pb != null ? pb.ActivePushers : -1)} axisA={(_aCtrl.GrabbedHandle != null ? _aCtrl.GrabbedHandle.Axis.ToString("F2") : "null")} cartVel={(pb != null && pb.Body != null ? pb.Body.linearVelocity.ToString("F2") : "?")} cartPos={(_cart != null ? _cart.position.ToString("F2") : "?")}");
                    _aCtrl.SetTestGrab(false); _tCtrl.SetTestGrab(false);
                    if (_ai != null) _ai.enabled = true;
                }
            }
            else if (t < 29f) { Beat("r3", 104f); _aCtrl.SetTestInput(Vector2.right, crouch: true); }
            else if (t < 37f) { Beat("r4", 156f); _aCtrl.SetTestInput(Vector2.right, crouch: true); }
            else if (t < 43f) { Beat("r5", 208f); _aCtrl.SetTestInput(Vector2.right * 0.7f); }
            else if (t < 51f) { Beat("r6", 260f); _aCtrl.SetTestInput(Vector2.right, sprint: true); } // chase
            else if (t < 61f) // R7 bow rope cut actually cut
            {
                if (Once("r7"))
                {
                    Teleport(_archer, new Vector3(312f - 7f, 0.05f, 0f), 90f);
                    Teleport(_tinkerer, new Vector3(312f - 9f, 0.05f, -0.8f), 90f);
                    if (_ai != null) _ai.enabled = false;
                }
                _aCtrl.SetTestInput(Vector2.zero);
                var bow = _archer.GetComponent<BowTool>();
                if (bow != null && t > 53f && Once("bowaim"))
                    bow.SetAim(true, new Vector3(0.80f, 0.55f, 0f).normalized);
                if (bow != null && t > 54.5f && Once("bowshoot"))
                {
                    bool shot = bow.Shoot();
                    _log.Add("bowShoot=" + shot + " arrows=" + bow.ArrowsShot + " aim=" + bow.AimDirection.ToString("F2") + " muzzle=" + (bow.muzzle != null ? bow.muzzle.position.ToString("F2") : "null"));
                }
                if (t > 55.2f && Once("arrowpos"))
                {
                    var b3 = _archer.GetComponent<BowTool>();
                    if (b3 != null && b3.LastArrow != null)
                        _log.Add($"arrowPos={b3.LastArrow.transform.position.ToString("F2")} arrowVel={b3.LastArrow.Velocity.ToString("F2")}");
                }
                if (t > 58.5f && Once("ropecheck"))
                {
                    var rope = Object.FindFirstObjectByType<RopeTarget>();
                    var bow2 = _archer.GetComponent<BowTool>(); _log.Add("ropeCut=" + (rope != null && rope.IsCut) + " arrowHit=" + (bow2 != null ? bow2.LastArrowHit : "?"));
                    if (_ai != null) _ai.enabled = true;
                }
                if (t > 59.5f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else { Beat("r8", 364f); _aCtrl.SetTestInput(_archer.transform.position.x < 372f ? Vector2.right : Vector2.zero, sprint: true); }
        }

        private static void Capture(float t)
        {
            int idx = Mathf.FloorToInt(t * Fps);
            if (idx < _nextIndex) return;
            _nextIndex = idx + 1;
            _cam.targetTexture = _rt; _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); _tex.Apply();
            File.WriteAllBytes(Path.Combine(_dir, $"frame_{idx:D4}.jpg"), _tex.EncodeToJPG(82));
            _cam.targetTexture = null; RenderTexture.active = null;
        }

        private static void Finish(string error)
        {
            _log.Add($"frames={_nextIndex} duration={Duration}s fps={Fps}");
            _log.Add($"traversal startX={_startX:F1} maxX={_maxX:F1} endX={_archer.transform.position.x:F1} " +
                     $"grounded={_aCtrl.IsGrounded} speed={_aCtrl.CurrentSpeed:F2}");
            _log.Add(error ?? "DONE");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch1_act3_result.txt"));
            File.WriteAllLines(path, _log);
            Debug.Log("[Ch1Act3Rec] " + string.Join(" | ", _log));
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
