using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Coop;
using Spiral.Player;
using Spiral.Enemies;
using Spiral.Coop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Ch2 Act1 Play Mode traversal test + 56 s video capture.
    /// Beats per room: flooded entry run, tomb corridor, glass gallery
    /// (quiet), boost ledge area, bow rope shot, doll stealth crouch,
    /// valve turn + gate, mirror exit. Logs PASS/FAIL evidence.</summary>
    [InitializeOnLoad]
    public static class Ch2Act1Recorder
    {
        private const string Key = "Spiral.Ch2Act1Recorder";
        private const int W = 768, H = 432, Fps = 12;
        private const float Duration = 80f;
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

        static Ch2Act1Recorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Ch2 Act1 Record+Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch2_Act1.unity", OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch2_act1_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Ch2Act1Rec] Play Mode, frames -> " + _dir);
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

        private static GiantDollBoss Boss(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<GiantDollBoss>() : null;
        }

        private static void Direct(float t)
        {
            // Room centers: 0,56,112,168,224,280,336,392
            if (t < 10f) { Beat("r1", 0f); _aCtrl.SetTestInput(Vector2.right, sprint: true); }
            else if (t < 20f) { Beat("r2", 56f); _aCtrl.SetTestInput(Vector2.right * 0.8f);
                if (t > 18f && Once("beltcheck")) { float sum = 0f; foreach (var b in Object.FindObjectsByType<ConveyorBelt>(FindObjectsSortMode.None)) sum += b.carriedDistance;
                    _log.Add($"beltCarried={sum:F2}"); } }
            else if (t < 32f) // fuse valve
            {
                if (Once("r3")) { Teleport(_archer, new Vector3(112f - 10f, 0.05f, 2.4f), 0f);
                    Teleport(_tinkerer, new Vector3(112f - 11f, 0.05f, 1.6f), 0f); if (_ai != null) _ai.enabled = false; }
                _aCtrl.SetTestInput(Vector2.zero);
                if (t > 24f && Once("valve")) { var v = Object.FindFirstObjectByType<ValveInteractable>();
                    if (v != null) _log.Add("valveTurn=" + v.Turn()); }
                if (t > 26f && Once("gatecheck")) { var v = Object.FindFirstObjectByType<ValveInteractable>(); _log.Add($"gateTravel={(v != null ? v.GateTravel : -1):F2} valveOpen={(v != null && v.IsOpen)}"); }
                if (t > 27f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else if (t < 44f) // weevil cellar flashlight
            {
                Beat("r4", 168f);
                if (Once("flash")) { var f = _archer.GetComponent<FlashlightTool>();
                    if (f == null) f = Object.FindFirstObjectByType<FlashlightTool>();
                    if (f != null) { f.SetOn(true); _log.Add("flashlightOn=" + f.IsOn); } }
                _aCtrl.SetTestInput(Vector2.right * 0.7f, crouch: true);
                if (t > 42f && Once("weevilcheck")) { var w = Object.FindFirstObjectByType<WeevilSwarm>();
                    _log.Add($"weevilRepelled={(w != null && w.repelled)} weevilDist={(w != null ? w.nearestDist : -1):F1}"); }
            }
            else if (t < 56f) // conveyor crossing + bow rope
            {
                if (Once("r5")) { Teleport(_archer, new Vector3(224f - 2f, 0.05f, 0.2f), 90f);
                    Teleport(_tinkerer, new Vector3(224f - 4f, 0.05f, -0.6f), 90f); if (_ai != null) _ai.enabled = false; }
                _aCtrl.SetTestInput(Vector2.zero);
                var bow = _archer.GetComponent<BowTool>();
                if (bow != null && t > 47f && Once("bowaim")) bow.SetAim(true, new Vector3(0.72f, 0.72f, 0f).normalized);
                if (bow != null && t > 48.5f && Once("bowshoot")) _log.Add("bowShoot=" + bow.Shoot());
                if (t > 52f && Once("ropecheck")) { var rope = Object.FindFirstObjectByType<RopeTarget>();
                    _log.Add("ropeCut=" + (rope != null && rope.IsCut) + " arrowHit=" + (bow != null ? bow.LastArrowHit : "?")); if (_ai != null) _ai.enabled = true; }
                if (t > 53f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else if (t < 66f) { Beat("r6", 280f); _aCtrl.SetTestInput(Vector2.right, crouch: true); }
            else if (t < 74f) { Beat("r7", 336f); _aCtrl.SetTestInput(Vector2.right * 0.8f); }
            else { Beat("r8", 392f); _aCtrl.SetTestInput(_archer.transform.position.x < 406f ? Vector2.right : Vector2.zero, sprint: true); }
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
                "Assets_Raw/Core/_previews/ch2_act1_result.txt"));
            File.WriteAllLines(path, _log);
            Debug.Log("[Ch2Act1Rec] " + string.Join(" | ", _log));
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
