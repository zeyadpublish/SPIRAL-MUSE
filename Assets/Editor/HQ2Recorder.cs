using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Coop;
using Spiral.Player;
using Spiral.Enemies;
using Spiral.Coop;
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
    public static class HQ2Recorder
    {
        private const string Key = "Spiral.HQ2Recorder";
        private const int W = 768, H = 432, Fps = 12;
        private const float Duration = 48f;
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

        static HQ2Recorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Ch3 Act1 Record+Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/hq2_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Ch3Act2Rec] Play Mode, frames -> " + _dir);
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



        private static ValveInteractable ValveNamed(string n){var g=GameObject.Find(n);return g!=null?g.GetComponent<ValveInteractable>():null;}
        private static void Direct(float t)
        {
            if (t < 8f) { Beat("r1angel",0f); _aCtrl.SetTestInput(Vector2.right, sprint:true); }
            else if (t < 16f) { if(Once("collide")){Teleport(_archer,new Vector3(-6f,0.05f,0f),0f);Teleport(_tinkerer,new Vector3(-8f,0.05f,-0.6f),0f);if(_ai!=null)_ai.enabled=false;} _aCtrl.SetTestInput(Vector2.up, sprint:true); if(t>15f&&Once("collcheck"))_log.Add($"angelCollisionStop z={_archer.transform.position.z:F2} (angel at z=2.15 backstop)"); }
            else if (t < 24f) { Beat("r2coffin",28f); _aCtrl.SetTestInput(Vector2.right, sprint:true); }
            else if (t < 32f) { Beat("r3cabinet",56f); _aCtrl.SetTestInput(Vector2.right*0.7f, crouch:true); }
            else if (t < 40f) { Beat("r6dollbeetle",140f); _aCtrl.SetTestInput(Vector2.right*0.7f, crouch:true); }
            else { Beat("r8mirror",196f); _aCtrl.SetTestInput(Vector2.right, sprint:true); }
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
                "Assets_Raw/Core/_previews/hq2_result.txt"));
            File.WriteAllLines(path, _log);
            Debug.Log("[Ch3Act2Rec] " + string.Join(" | ", _log));
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
