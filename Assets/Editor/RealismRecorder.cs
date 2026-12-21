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
    /// <summary>
    /// Realism proof recording + measurements: wall collision, crate push
    /// physics, run facing, bow arrow stick, flashlight, umbrella drag
    /// descent, two-child heavy cart push. 60 s, 960x540, 24 fps frames.
    /// </summary>
    [InitializeOnLoad]
    public static class RealismRecorder
    {
        private const string Key = "Spiral.RealismRecorder";
        private const int W = 640, H = 360, Fps = 12;
        private const float Duration = 60f;

        private static bool _started;
        private static float _t0;
        private static int _lastFrameCount = -1;
        private static int _nextIndex;
        private static string _dir;
        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static Camera _cam;
        private static GameObject _archer, _tinkerer, _crate, _cart;
        private static WeightedChildController _aCtrl, _tCtrl;
        private static CompanionAI _ai;
        private static readonly HashSet<string> _fired = new HashSet<string>();
        private static readonly List<string> _log = new List<string>();
        private static float _maxZ, _crateX0, _cartX0, _cartX1;
        private static float _glideStartY, _glideStartT, _glideMinVy;
        private static Vector3 _crateRot0;

        static RealismRecorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Record Realism Video")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/video_frames_v2"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _started = false; _archer = null;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[RealismRec] Entering Play Mode");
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
            if (ctrl != null)
            {
                ctrl.SetHorizontalVelocity(Vector3.zero);
                ctrl.Launch(0f);
            }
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

            if (_started && _archer == null) _started = false;
            if (!_started)
            {
                _started = true;
                _t0 = Time.time;
                _nextIndex = 0;
                _fired.Clear(); _log.Clear();
                Time.captureFramerate = Fps;
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                _archer = GameObject.Find("Archer");
                _tinkerer = GameObject.Find("Tinkerer");
                _crate = GameObject.Find("Crate_Body");
                _cart = GameObject.Find("Cart_Body");
                _cam = Camera.main;
                if (_archer == null || _tinkerer == null || _cam == null ||
                    _crate == null || _cart == null)
                { Finish("FAIL missing objects"); return; }
                _aCtrl = _archer.GetComponent<WeightedChildController>();
                _tCtrl = _tinkerer.GetComponent<WeightedChildController>();
                _ai = _tinkerer.GetComponent<CompanionAI>();
                _rt = new RenderTexture(W, H, 24);
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                Teleport(_archer, new Vector3(-6f, 0.02f, 0.3f), 90f);
                Teleport(_tinkerer, new Vector3(-6.9f, 0.02f, -0.5f), 90f);
                if (_ai != null) _ai.enabled = true;
                _aCtrl.SetTestInput(Vector2.zero);
                SnapCam();
                _log.Add("start enclosed room, camera=" + _cam.transform.position);
            }

            float t = Time.time - _t0;
            Direct(t);
            Capture(t);
            if (t >= Duration) Finish(null);
        }

        private static void ResetBody(GameObject go, Vector3 pos)
        {
            var rb = go.GetComponent<Rigidbody>();
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.WakeUp();
            }
            Physics.SyncTransforms();
        }

        private static void SnapCam()
        {
            var d = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
            if (d != null) d.Snap();
        }

        private static void Direct(float t)
        {
            var bow = _archer.GetComponent<BowTool>();
            var flash = _archer.GetComponent<FlashlightTool>();
            var glider = _archer.GetComponent<UmbrellaGlider>();

            if (t < 5f) // idle in enclosed room
            {
                _aCtrl.SetTestInput(Vector2.zero);
            }
            else if (t < 11f) // run east, facing check
            {
                _aCtrl.SetTestInput(Vector2.right, sprint: true);
                if (t > 9f && Once("facingEast"))
                    _log.Add($"facing east dot={Vector3.Dot(_archer.transform.forward, Vector3.right):F2} " +
                             $"speed={_aCtrl.CurrentSpeed:F2} animSpeed={_archer.GetComponentInChildren<Animator>().speed:F2}");
            }
            else if (t < 13f) // reverse west, facing flips
            {
                _aCtrl.SetTestInput(Vector2.left, sprint: true);
                if (t > 12.4f && Once("facingWest"))
                    _log.Add($"facing west dot={Vector3.Dot(_archer.transform.forward, Vector3.left):F2}");
            }
            else if (t < 17f) // run north into the wall: must stop
            {
                if (Once("wallsetup"))
                {
                    Teleport(_archer, new Vector3(-4f, 0.02f, 0f), 0f);
                    Teleport(_tinkerer, new Vector3(-5f, 0.02f, -0.6f), 0f);
                    if (_ai != null) _ai.enabled = false;
                    SnapCam();
                }
                _aCtrl.SetTestInput(Vector2.up, sprint: true);
                _maxZ = Mathf.Max(_maxZ, _archer.transform.position.z);
                if (t > 16.5f && Once("wall"))
                    _log.Add($"wall collision maxZ={_maxZ:F2} (inner wall z=3.00) " +
                             $"PASS={_maxZ < 2.95f && _maxZ > 2.4f}");
            }
            else if (t < 25f) // push crate east with real physics
            {
                if (Once("pushsetup"))
                {
                    ResetBody(_crate, new Vector3(-1.5f, 0.02f, -1.2f));
                    Teleport(_archer, new Vector3(-2.15f, 0.02f, -1.2f), 90f);
                    Teleport(_tinkerer, new Vector3(-3.2f, 0.02f, -0.4f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    _crateX0 = _crate.transform.position.x;
                    _crateRot0 = _crate.transform.eulerAngles;
                    SnapCam();
                }
                _aCtrl.SetTestInput(t < 23.5f ? Vector2.right : Vector2.zero);
                if (t > 24.5f && Once("push"))
                {
                    float dx = _crate.transform.position.x - _crateX0;
                    _log.Add($"crate push dx={dx:F2}m rotDelta={Quaternion.Angle(Quaternion.Euler(_crateRot0), _crate.transform.rotation):F1}deg " +
                             $"crateVel={_crate.GetComponent<Rigidbody>().linearVelocity.magnitude:F2} PASS={dx > 0.5f}");
                }
            }
            else if (t < 31f) // bow shot: arrow sticks in crate wood
            {
                if (Once("bowsetup"))
                {
                    ResetBody(_crate, new Vector3(-1.5f, 0.02f, -1.2f));
                    Teleport(_archer, new Vector3(-3.4f, 0.02f, -1.2f), 90f);
                    Vector3 from = _archer.transform.position + Vector3.up * 0.55f;
                    Vector3 aim = (_crate.transform.position + Vector3.up * 0.10f - from).normalized;
                    bow.SetAim(true, aim);
                    _aCtrl.SetTestInput(Vector2.zero);
                    SnapCam();
                }
                if (t >= 27f && Once("shoot"))
                {
                    bool shot = bow.Shoot();
                    _log.Add($"bow shot={shot} facingDot={Vector3.Dot(_archer.transform.forward, bow.AimDirection):F2}");
                }
                if (t >= 30f && Once("arrow"))
                {
                    var arrow = bow.LastArrow;
                    _log.Add($"arrow hit={bow.LastArrowHit} stuck={(arrow != null && arrow.Stuck)} PASS={(arrow != null && arrow.Stuck)}");
                    bow.SetAim(false, Vector3.right);
                }
            }
            else if (t < 37f) // flashlight walk east
            {
                if (Once("flashsetup"))
                {
                    Teleport(_archer, new Vector3(3.6f, 0.02f, 0.2f), 90f);
                    Teleport(_tinkerer, new Vector3(2.8f, 0.02f, -0.6f), 90f);
                    if (_ai != null) _ai.enabled = true;
                    flash.SetOn(true);
                    SnapCam();
                }
                _aCtrl.SetTestInput(t < 36f ? Vector2.right * 0.7f : Vector2.zero);
            }
            else if (t < 46f) // umbrella drag descent from height
            {
                if (Once("glidesetup"))
                {
                    flash.SetOn(false);
                    Teleport(_archer, new Vector3(-6f, 2.75f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-6.8f, 0.02f, -0.5f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    glider.SetHold(true);
                    glider.SetSteer(Vector2.right * 0.6f);
                    _aCtrl.SetHorizontalVelocity(Vector3.right * 1.2f);
                    _aCtrl.SetTestInput(Vector2.zero);
                    _glideStartY = _archer.transform.position.y;
                    _glideStartT = t;
                    _glideMinVy = 0f;
                    SnapCam();
                }
                if (!_aCtrl.IsGrounded)
                    _glideMinVy = Mathf.Min(_glideMinVy, _aCtrl.VerticalVelocity);
                if (_aCtrl.IsGrounded && t > 38f && Once("landed"))
                {
                    float dt = t - _glideStartT;
                    _log.Add($"umbrella descent {dt:F2}s from {_glideStartY:F2}m " +
                             $"minVy={_glideMinVy:F2} (terminal -1.2) " +
                             $"PASS={dt > 1.6f && _glideMinVy > -1.45f}");
                    glider.SetHold(false);
                    glider.SetSteer(Vector2.zero);
                }
            }
            else if (t < 60f) // heavy cart: lone strain, then two-child push
            {
                if (Once("cartsetup"))
                {
                    ResetBody(_cart, new Vector3(2.5f, 0.02f, 0.9f));
                    Teleport(_archer, new Vector3(1.35f, 0.02f, 0.65f), 90f);
                    Teleport(_tinkerer, new Vector3(0.6f, 0.02f, 1.3f), 90f);
                    if (_ai != null) _ai.enabled = false;
                    _tCtrl.SetTestInput(Vector2.zero);
                    _cartX0 = _cart.transform.position.x;
                    SnapCam();
                }
                if (t < 51f)
                {
                    _aCtrl.SetTestInput(Vector2.right); // lone pusher strains
                }
                else
                {
                    if (Once("carttwo"))
                    {
                        _cartX1 = _cart.transform.position.x;
                        Teleport(_tinkerer, new Vector3(
                            _cart.transform.position.x - 1.05f, 0.02f, 1.05f), 90f);
                        _log.Add($"cart lone-pusher dx={_cartX1 - _cartX0:F2}m in 5s");
                    }
                    _aCtrl.SetTestInput(Vector2.right);
                    _tCtrl.SetTestInput(Vector2.right);
                }
                if (t > 59f && Once("cart"))
                {
                    float dx2 = _cart.transform.position.x - _cartX1;
                    _log.Add($"cart two-child dx={dx2:F2}m in 8s PASS={dx2 > 0.8f}");
                }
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
            for (int i = _nextIndex; i <= index; i++)
                File.WriteAllBytes(Path.Combine(_dir, $"frame_{i:D4}.jpg"), jpg);
            _nextIndex = index + 1;
        }

        private static void Finish(string error)
        {
            if (error != null) _log.Add(error);
            _log.Add($"frames={_nextIndex} duration={Duration}s fps={Fps}");
            string logPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/realism_result.txt"));
            File.WriteAllLines(logPath, _log);
            Debug.Log("[RealismRec] DONE frames=" + _nextIndex);
            Time.captureFramerate = 0;
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
