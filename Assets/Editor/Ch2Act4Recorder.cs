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
    /// <summary>Ch2 Act3 Play Mode traversal test + 56 s video capture.
    /// Beats per room: flooded entry run, tomb corridor, glass gallery
    /// (quiet), boost ledge area, bow rope shot, doll stealth crouch,
    /// valve turn + gate, mirror exit. Logs PASS/FAIL evidence.</summary>
    [InitializeOnLoad]
    public static class Ch2Act4Recorder
    {
        private const string Key = "Spiral.Ch2Act4Recorder";
        private const int W = 768, H = 432, Fps = 12;
        private const float Duration = 86f;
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

        static Ch2Act4Recorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Ch2 Act3 Record+Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch2_Act4.unity", OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch2_act4_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Ch2Act4Rec] Play Mode, frames -> " + _dir);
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

        private static OverseerBoss Boss(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<OverseerBoss>() : null;
        }

        private static void Direct(float t)
        {
            // Room centers: 0,56,112,168,224,280,336,392
            if (t < 12f) // Hands Gallery boss phase 1 stealth crouch
            {
                Beat("r1", 0f);
                if (Once("boss1")) { var b = Boss("Overseer_Boss_Phase1"); if (b != null) { b.StartPhase(1); _log.Add("bossPhase1=" + b.Phase); } }
                _aCtrl.SetTestInput(Vector2.right * 0.7f, crouch: true);
                if (t > 10f && Once("gaze")) { var b = Boss("Overseer_Boss_Phase1"); _log.Add("gazeCaught=" + (b != null && b.GazeCaught)); }
            }
            else if (t < 24f) // Fuse Heart valve puzzle
            {
                if (Once("r2")) { Teleport(_archer, new Vector3(56f - 10f, 0.05f, 2.4f), 0f);
                    Teleport(_tinkerer, new Vector3(56f - 11f, 0.05f, 1.6f), 0f); if (_ai != null) _ai.enabled = false; }
                _aCtrl.SetTestInput(Vector2.zero);
                if (t > 16f && Once("valve")) { var v = Object.FindFirstObjectByType<ValveInteractable>();
                    if (v != null) _log.Add("valveTurn=" + v.Turn()); }
                if (t > 18f && Once("gatecheck")) { var v = Object.FindFirstObjectByType<ValveInteractable>(); _log.Add($"gateTravel={(v != null ? v.GateTravel : -1):F2} valveOpen={(v != null && v.IsOpen)}"); if (_ai != null) _ai.enabled = true; }
                if (t > 19f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else if (t < 36f) // Weevil Pantry Deep flashlight
            {
                Beat("r3", 112f);
                if (Once("flash")) { var f = _archer.GetComponent<FlashlightTool>();
                    if (f == null) f = Object.FindFirstObjectByType<FlashlightTool>();
                    if (f != null) { f.SetOn(true); _log.Add("flashlightOn=" + f.IsOn); } }
                _aCtrl.SetTestInput(Vector2.right * 0.7f, crouch: true);
                if (t > 34f && Once("weevilcheck")) { bool rep=false; float nd=99f; foreach(var w in Object.FindObjectsByType<WeevilSwarm>(FindObjectsSortMode.None)){ rep|=w.repelled; nd=Mathf.Min(nd,w.nearestDist); }
                    _log.Add($"weevilRepelled={rep} weevilDist={nd:F1}"); }
            }
            else if (t < 46f) { Beat("r4", 168f); _aCtrl.SetTestInput(Vector2.right, sprint: true); } // sorting line chase
            else if (t < 58f) // Bow Rope Final: rope cx-2=222 y3.1, archer cx-7=217
            {
                if (Once("r5")) { Teleport(_archer, new Vector3(224f - 7f, 0.05f, 0f), 90f);
                    Teleport(_tinkerer, new Vector3(224f - 9f, 0.05f, -0.8f), 90f); if (_ai != null) _ai.enabled = false; }
                _aCtrl.SetTestInput(Vector2.zero);
                var bow = _archer.GetComponent<BowTool>();
                if (bow != null && t > 48f && Once("bowaim")) bow.SetAim(true, new Vector3(0.80f, 0.55f, 0f).normalized);
                if (bow != null && t > 49.5f && Once("bowshoot")) _log.Add("bowShoot=" + bow.Shoot() + " arrows=" + bow.ArrowsShot);
                if (t > 53f && Once("ropecheck")) { var rope = Object.FindFirstObjectByType<RopeTarget>();
                    _log.Add("ropeCut=" + (rope != null && rope.IsCut) + " arrowHit=" + (bow != null ? bow.LastArrowHit : "?")); if (_ai != null) _ai.enabled = true; }
                if (t > 54f) _aCtrl.SetTestInput(Vector2.right, sprint: true);
            }
            else if (t < 66f) { Beat("r6", 280f); _aCtrl.SetTestInput(Vector2.right, crouch: true); } // hands inspection
            else if (t < 78f) // Boss Arena phase 2 chase
            {
                if (Once("r7")) { Teleport(_archer, new Vector3(336f - 6f, 0.05f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(336f - 7f, 0.05f, -0.6f), 90f); if (_ai != null) _ai.enabled = true; }
                if (Once("boss2")) { var b = Boss("Overseer_Boss"); if (b != null) { b.StartPhase(2); _log.Add("bossPhase2=" + b.Phase + " bossX=" + b.transform.position.x.ToString("F1")); } }
                _aCtrl.SetTestInput(Vector2.right, sprint: true);
                if (t > 76f && Once("chasecheck")) { var b = Boss("Overseer_Boss"); _log.Add($"chase bossX={(b != null ? b.transform.position.x : -1):F1} archerX={_archer.transform.position.x:F1}"); }
            }
            else // Mirror Escape phase 3
            {
                Beat("r8", 392f);
                if (Once("boss3")) { var b = Boss("Overseer_Mirror"); if (b != null) { b.StartPhase(3); _log.Add("bossPhase3=" + b.Phase); } }
                _aCtrl.SetTestInput(_archer.transform.position.x < 406f ? Vector2.right : Vector2.zero, sprint: true);
                if (t > 84f && Once("mirrorcheck")) { var b = Boss("Overseer_Mirror"); _log.Add($"mirror bossX={(b != null ? b.transform.position.x : -1):F1}"); }
            }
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
                "Assets_Raw/Core/_previews/ch2_act4_result.txt"));
            File.WriteAllLines(path, _log);
            Debug.Log("[Ch2Act4Rec] " + string.Join(" | ", _log));
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
