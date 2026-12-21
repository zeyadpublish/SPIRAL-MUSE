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
    /// Realism Fix 2 proof, CLOSE camera so contact is visible:
    /// wall sprint/stop/slide, forward-only direction changes, bump
    /// non-pushable + ungrabbed crate (nothing moves), grab handle
    /// push/pull/release, two-handle heavy cart, bow, umbrella.
    /// </summary>
    [InitializeOnLoad]
    public static class RealismRecorder3
    {
        private const string Key = "Spiral.RealismRecorder3";
        private const int W = 960, H = 540, Fps = 12;
        private const float Duration = 56f;

        private static bool _started;
        private static float _t0;
        private static int _lastFrameCount = -1;
        private static int _nextIndex;
        private static string _dir;
        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static Camera _cam;
        private static GameObject _archer, _tinkerer, _crate, _cart, _debris;
        private static WeightedChildController _aCtrl, _tCtrl;
        private static CompanionAI _ai;
        private static readonly HashSet<string> _fired = new HashSet<string>();
        private static readonly List<string> _log = new List<string>();
        private static float _maxZ, _minFwdDot = 1f;
        private static Vector3 _markPos;
        private static float _glideStartT, _glideMinVy;

        static RealismRecorder3() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Record Realism Video v3")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/video_frames_v3"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _started = false; _archer = null;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[RealismRec3] Entering Play Mode");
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
            if (ctrl != null) { ctrl.SetHorizontalVelocity(Vector3.zero); ctrl.Launch(0f); }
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

        /// <summary>Close camera: offset from Mira, look at her chest.</summary>
        private static void CamAt(Vector3 offset)
        {
            Vector3 target = _archer.transform.position + Vector3.up * 0.45f;
            Vector3 pos = target + offset;
            pos.z = Mathf.Max(pos.z, -2.55f); // stay inside south wall
            pos.y = Mathf.Min(pos.y, 2.7f);
            _cam.transform.position = pos;
            _cam.transform.LookAt(target);
            _cam.fieldOfView = 40f;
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
                _started = true; _t0 = Time.time; _nextIndex = 0;
                _fired.Clear(); _log.Clear();
                _maxZ = -99f; _minFwdDot = 1f;
                Time.captureFramerate = Fps;
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                _archer = GameObject.Find("Archer");
                _tinkerer = GameObject.Find("Tinkerer");
                _crate = GameObject.Find("Crate_Body");
                _cart = GameObject.Find("Cart_Body");
                _debris = GameObject.Find("DebrisCrate_Body");
                _cam = Camera.main;
                if (_archer == null || _tinkerer == null || _cam == null ||
                    _crate == null || _cart == null)
                { Finish("FAIL missing objects"); return; }
                var rig = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                if (rig != null) rig.enabled = false; // close manual camera
                _aCtrl = _archer.GetComponent<WeightedChildController>();
                _tCtrl = _tinkerer.GetComponent<WeightedChildController>();
                _ai = _tinkerer.GetComponent<CompanionAI>();
                if (_ai != null) _ai.enabled = false;
                _rt = new RenderTexture(W, H, 24);
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                _log.Add("v3 close-camera proof start");
            }
            float t = Time.time - _t0;
            Direct(t);
            // forward-only metric: facing vs velocity while moving
            Vector3 v = _aCtrl.HorizontalVelocity; v.y = 0f;
            if (v.magnitude > 0.25f)
                _minFwdDot = Mathf.Min(_minFwdDot,
                    Vector3.Dot(_archer.transform.forward, v.normalized));
            Capture(t);
            if (t >= Duration) Finish(null);
        }

        private static void Direct(float t)
        {
            var bow = _archer.GetComponent<BowTool>();
            var glider = _archer.GetComponent<UmbrellaGlider>();

            if (t < 9f) // WALL: sprint north, stop, slide east along wall
            {
                if (Once("wallsetup"))
                {
                    Teleport(_archer, new Vector3(-4f, 0.02f, 0.6f), 0f);
                    Teleport(_tinkerer, new Vector3(-5.2f, 0.02f, -0.6f), 0f);
                    _tCtrl.SetTestInput(Vector2.zero);
                }
                _aCtrl.SetTestGrab(false);
                _aCtrl.SetTestInput(t < 4f ? Vector2.up :
                    t < 7f ? new Vector2(1f, 1f).normalized : Vector2.up,
                    sprint: true);
                _maxZ = Mathf.Max(_maxZ, _archer.transform.position.z);
                CamAt(new Vector3(1.6f, 1.15f, -3.4f));
                if (t > 8.6f && Once("wall"))
                    _log.Add($"wall sprint+slide maxZ={_maxZ:F2} " +
                             $"finalZ={_archer.transform.position.z:F2} " +
                             $"PASS={_maxZ < 3.6f && _maxZ > 2.2f}");
            }
            else if (t < 17f) // FORWARD-ONLY direction changes
            {
                if (Once("dirsetup"))
                    Teleport(_archer, new Vector3(-6f, 0.02f, 0f), 90f);
                Vector2 dir = t < 11f ? Vector2.right :
                    t < 13f ? Vector2.left :
                    t < 15f ? Vector2.up : Vector2.down;
                _aCtrl.SetTestInput(dir, sprint: true);
                CamAt(new Vector3(0.8f, 1.5f, -4.2f));
                if (t > 16.6f && Once("fwd"))
                    _log.Add($"forward-only minFacingVelocityDot={_minFwdDot:F2} " +
                             $"PASS={_minFwdDot > 0.55f}");
            }
            else if (t < 25f) // BUMP: non-pushable + ungrabbed crate move nothing
            {
                if (Once("bumpsetup"))
                {
                    ResetBody(_crate, new Vector3(-1.5f, 0.02f, -1.2f));
                    if (_debris != null)
                        ResetBody(_debris, new Vector3(-1.5f, 0.02f, 0.6f));
                    Teleport(_archer, new Vector3(-2.6f, 0.02f, 0.6f), 90f);
                    _markPos = _debris != null ? _debris.transform.position
                        : Vector3.zero;
                }
                _aCtrl.SetTestGrab(false); // NO grab: bump only
                if (t < 20f)
                    _aCtrl.SetTestInput(Vector2.right, sprint: true);
                else
                {
                    if (Once("bumpcrate"))
                    {
                        _log.Add($"bump non-pushable moved=" +
                            $"{(_debris != null ? Vector3.Distance(_markPos, _debris.transform.position) : -1f):F3}m");
                        ResetBody(_crate, new Vector3(-3f, 0.06f, 0.9f)); Teleport(_archer, new Vector3(-4.1f, 0.02f, 0.9f), 90f);
                        _markPos = _crate.transform.position;
                    }
                    _aCtrl.SetTestInput(Vector2.right, sprint: true);
                }
                CamAt(new Vector3(2.6f, 1.25f, -2.2f));
                if (t > 24.6f && Once("bump"))
                    _log.Add($"bump ungrabbed crate moved=" +
                        $"{Vector3.Distance(_markPos, _crate.transform.position):F3}m " +
                        $"PASS={Vector3.Distance(_markPos, _crate.transform.position) < 0.08f}");
            }
            else if (t < 37f) // GRAB handle: push east, pull west, release
            {
                if (Once("grabsetup"))
                {
                    ResetBody(_crate, new Vector3(-3f, 0.06f, 0.9f));
                    Teleport(_archer, new Vector3(-3.65f, 0.02f, 0.9f), 90f);
                    _markPos = _crate.transform.position;
                }
                _aCtrl.SetTestGrab(t < 35.5f);
                _aCtrl.SetTestInput(t < 31f ? Vector2.right :
                    t < 35f ? Vector2.left : Vector2.zero);
                CamAt(new Vector3(2.6f, 1.25f, -2.2f));
                if (t > 30.6f && Once("grabpush"))
                    _log.Add($"grab-push crate dx={_crate.transform.position.x - _markPos.x:F2}m " +
                             $"grabbing={_aCtrl.IsGrabbing} PASS={_crate.transform.position.x - _markPos.x > 0.7f}");
                if (t > 36.6f && Once("grabpull"))
                    _log.Add($"grab-pull+release crate x={_crate.transform.position.x:F2} " +
                             $"released={!_aCtrl.IsGrabbing}");
            }
            else if (t < 46f) // CART: lone handle strain, both handles move
            {
                if (Once("cartsetup"))
                {
                    ResetBody(_cart, new Vector3(2.5f, 0.02f, 0.9f));
                    Teleport(_archer, new Vector3(1.55f, 0.02f, 0.52f), 90f);
                    Teleport(_tinkerer, new Vector3(0.4f, 0.02f, 1.6f), 90f);
                    _markPos = _cart.transform.position;
                }
                if (t < 40.5f)
                {
                    _aCtrl.SetTestGrab(true);
                    _aCtrl.SetTestInput(Vector2.right);
                    _tCtrl.SetTestGrab(false);
                    _tCtrl.SetTestInput(Vector2.zero);
                }
                else
                {
                    if (Once("cartboth"))
                    {
                        _log.Add($"cart lone-handle dx={_cart.transform.position.x - _markPos.x:F2}m");
                        _markPos = _cart.transform.position;
                        Teleport(_tinkerer, new Vector3(
                            _cart.transform.position.x - 0.95f, 0.02f, 1.28f), 90f);
                    }
                    _aCtrl.SetTestGrab(true); _aCtrl.SetTestInput(Vector2.right);
                    _tCtrl.SetTestGrab(true); _tCtrl.SetTestInput(Vector2.right);
                }
                CamAt(new Vector3(1.4f, 1.3f, -4.0f));
                if (t > 45.6f && Once("cart"))
                    _log.Add($"cart two-handle dx={_cart.transform.position.x - _markPos.x:F2}m " +
                             $"PASS={_cart.transform.position.x - _markPos.x > 0.6f}");
            }
            else if (t < 51f) // BOW
            {
                if (Once("bowsetup"))
                {
                    _aCtrl.SetTestGrab(false); _tCtrl.SetTestGrab(false);
                    ResetBody(_crate, new Vector3(-1.5f, 0.06f, 0.9f));
                    Teleport(_archer, new Vector3(-3.4f, 0.02f, 0.9f), 90f);
                    Vector3 from = _archer.transform.position + Vector3.up * 0.55f;
                    Vector3 aim = (_crate.transform.position + Vector3.up * 0.10f - from).normalized;
                    bow.SetAim(true, aim);
                    _aCtrl.SetTestInput(Vector2.zero);
                }
                if (t >= 47.5f && Once("shoot")) bow.Shoot();
                if (t >= 50.4f && Once("arrow"))
                {
                    var arrow = bow.LastArrow;
                    _log.Add($"bow arrow hit={bow.LastArrowHit} stuck={(arrow != null && arrow.Stuck)}");
                    bow.SetAim(false, Vector3.right);
                }
                CamAt(new Vector3(2.4f, 1.15f, -2.0f));
            }
            else // UMBRELLA descent
            {
                if (Once("glidesetup"))
                {
                    Teleport(_archer, new Vector3(-6f, 2.75f, 0.3f), 90f);
                    glider.SetHold(true);
                    glider.SetSteer(Vector2.right * 0.5f);
                    _aCtrl.SetHorizontalVelocity(Vector3.right * 1.0f);
                    _aCtrl.SetTestInput(Vector2.zero);
                    _glideStartT = t; _glideMinVy = 0f;
                }
                if (!_aCtrl.IsGrounded)
                    _glideMinVy = Mathf.Min(_glideMinVy, _aCtrl.VerticalVelocity);
                if (_aCtrl.IsGrounded && t > 52f && Once("landed"))
                {
                    _log.Add($"umbrella descent {t - _glideStartT:F2}s minVy={_glideMinVy:F2} " +
                             $"PASS={_glideMinVy > -1.45f}");
                    glider.SetHold(false); glider.SetSteer(Vector2.zero);
                }
                CamAt(new Vector3(1.2f, 0.9f, -4.0f));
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
            byte[] jpg = _tex.EncodeToJPG(85);
            for (int i = _nextIndex; i <= index; i++)
                File.WriteAllBytes(Path.Combine(_dir, $"frame_{i:D4}.jpg"), jpg);
            _nextIndex = index + 1;
        }

        private static void Finish(string error)
        {
            if (error != null) _log.Add(error);
            _log.Add($"frames={_nextIndex} duration={Duration}s fps={Fps}");
            string logPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/realism2_result.txt"));
            File.WriteAllLines(logPath, _log);
            Debug.Log("[RealismRec3] DONE frames=" + _nextIndex);
            Time.captureFramerate = 0;
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
