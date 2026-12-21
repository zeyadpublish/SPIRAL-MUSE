using System.Collections.Generic;
using System.IO;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1c Play Mode tool tests: scripted sequence exercising bow/
    /// rope, wrench breakable, valve+gate, flashlight, umbrella glide
    /// (timed vs free fall), co-op boost, callout. Logs PASS/FAIL with
    /// measured values to tools_result.txt, captures Unity_Tools.png
    /// (flashlight beam + bow aim), exits Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class ToolsPlayModeTest
    {
        private const string Key = "Spiral.ToolsTest";
        private static readonly List<string> Lines = new List<string>();
        private static int _step;
        private static double _stepStart;
        private static bool _started;

        private static GameObject _archer, _tinkerer;
        private static float _crateStartY, _batteryStart;
        private static double _fallStart, _freeFallTime, _glideFallTime;
        private static bool _shotTaken;
        private static int _lastDbg = -1;

        static ToolsPlayModeTest() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Tools Play Mode Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[ToolsTest] Entering Play Mode...");
        }

        private static double Now => EditorApplication.timeSinceStartup;
        private static double Elapsed => Now - _stepStart;

        private static void Log(string line)
        {
            Lines.Add(line);
            Debug.Log("[ToolsTest] " + line);
        }

        private static void Next(int step)
        {
            _step = step;
            _stepStart = Now;
        }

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

            if (!_started)
            {
                _started = true;
                Lines.Clear();
                _archer = GameObject.Find("Archer");
                _tinkerer = GameObject.Find("Tinkerer");
                if (_archer == null || _tinkerer == null)
                {
                    Finish("FAIL: Archer/Tinkerer not found");
                    return;
                }
                Next(0);
            }

            switch (_step)
            {
                case 0: // settle, then bow shot at rope
                {
                    if (Elapsed < 0.5) break;
                    var hanging = GameObject.Find("HangingCrate");
                    _crateStartY = hanging.transform.position.y;
                    Teleport(_archer, new Vector3(-0.6f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-1.4f, 0.02f, -0.5f), 90f);
                    var bow = _archer.GetComponent<BowTool>();
                    var rope = GameObject.Find("RopeTarget_HangingCrate");
                    Vector3 from = _archer.transform.position + Vector3.up * 0.55f;
                    Vector3 aim = (rope.transform.position + Vector3.up * 0.75f - from).normalized;
                    bow.SetAim(true, aim);
                    Next(1);
                    break;
                }
                case 1: // loose arrow
                {
                    if (Elapsed < 0.3) break;
                    var bow = _archer.GetComponent<BowTool>();
                    bool shot = bow.Shoot();
                    Log($"bow: shot={shot} aiming={bow.IsAiming} " +
                        $"speedMult={_archer.GetComponent<WeightedChildController>().speedMultiplier:F2}");
                    Next(2);
                    break;
                }
                case 2: // crate should drop
                {
                    var hanging = GameObject.Find("HangingCrate");
                    var rope = GameObject.Find("RopeTarget_HangingCrate")
                        .GetComponent<RopeTarget>();
                    float drop = _crateStartY - hanging.transform.position.y;
                    if ((rope.IsCut && drop > 0.8f) || Elapsed > 4)
                    {
                        var lastArrow = _archer.GetComponent<BowTool>().LastArrow;
                        Log($"bow/rope: cut={rope.IsCut} crateDrop={drop:F2}m " +
                            $"arrowHit={_archer.GetComponent<BowTool>().LastArrowHit} " +
                            $"arrowPos={(lastArrow != null ? lastArrow.transform.position.ToString() : "-")} " +
                            $"verdict={(rope.IsCut && drop > 0.8f ? "PASS" : "FAIL")}");
                        _archer.GetComponent<BowTool>().SetAim(false, Vector3.right);
                        Next(3);
                    }
                    break;
                }
                case 3: // wrench breakable
                {
                    if (Elapsed < 0.3) break;
                    Teleport(_tinkerer, new Vector3(3.7f, 0.02f, -0.9f), 90f);
                    var wrench = _tinkerer.GetComponent<WrenchTool>();
                    bool hit = wrench.Swing();
                    var breakable = Object.FindFirstObjectByType<BreakableProp>(
                        FindObjectsInactive.Include);
                    Log($"wrench/breakable: hit={hit} broken={breakable.IsBroken} " +
                        $"target={wrench.LastHitName} " +
                        $"verdict={(hit && breakable.IsBroken ? "PASS" : "FAIL")}");
                    Next(4);
                    break;
                }
                case 4: // valve turn
                {
                    if (Elapsed < 0.8) break; // wrench cooldown
                    var valveGo = GameObject.Find("Valve");
                    Vector3 vp = valveGo.transform.position;
                    Teleport(_tinkerer, new Vector3(vp.x - 0.7f, 0.02f, vp.z - 0.4f), 90f);
                    var wrench = _tinkerer.GetComponent<WrenchTool>();
                    bool hit = wrench.Swing();
                    Log($"wrench/valve: hit={hit} target={wrench.LastHitName}");
                    Next(5);
                    break;
                }
                case 5: // gate opens
                {
                    var valve = GameObject.Find("Valve").GetComponent<ValveInteractable>();
                    if (valve.IsOpen || Elapsed > 5)
                    {
                        Log($"valve/gate: open={valve.IsOpen} " +
                            $"turned={valve.TurnedDegrees:F0}deg gateTravel={valve.GateTravel:F2}m " +
                            $"verdict={(valve.IsOpen && valve.GateTravel > 1f ? "PASS" : "FAIL")}");
                        Next(6);
                    }
                    break;
                }
                case 6: // flashlight + bow aim screenshot moment
                {
                    Teleport(_archer, new Vector3(5.6f, 0.02f, 0.2f), 90f);
                    Teleport(_tinkerer, new Vector3(5.0f, 0.02f, -0.6f), 90f);
                    var flash = _archer.GetComponent<FlashlightTool>();
                    flash.SetOn(true);
                    _batteryStart = flash.Battery;
                    _archer.GetComponent<BowTool>()
                        .SetAim(true, new Vector3(1f, 0.12f, 0f).normalized);
                    Next(7);
                    break;
                }
                case 7:
                {
                    if (Elapsed < 1.2) break;
                    var flash = _archer.GetComponent<FlashlightTool>();
                    if (!_shotTaken)
                    {
                        _shotTaken = true;
                        var cam = Camera.main;
                        var diorama = cam.GetComponent<CameraRig.SplineDioramaCamera>();
                        if (diorama != null) diorama.Snap();
                        Phase1cBuilder.Capture(cam, "Unity_Tools.png");
                    }
                    float drained = _batteryStart - flash.Battery;
                    Log($"flashlight: on={flash.IsOn} beamEnabled={flash.beam.enabled} " +
                        $"batteryDrained={drained:F4} " +
                        $"verdict={(flash.IsOn && flash.beam.enabled && drained > 0f ? "PASS" : "FAIL")}");
                    _archer.GetComponent<BowTool>().SetAim(false, Vector3.right);
                    Next(8);
                    break;
                }
                case 8: // umbrella: free fall baseline from 3 m
                {
                    Teleport(_archer, new Vector3(0f, 2.2f, 0.3f), 90f);
                    _fallStart = Now;
                    Next(9);
                    break;
                }
                case 9:
                {
                    var ctrl = _archer.GetComponent<WeightedChildController>();
                    if ((ctrl.IsGrounded && Elapsed > 0.2) || Elapsed > 4)
                    {
                        _freeFallTime = Now - _fallStart;
                        Log($"umbrella/freefall: time={_freeFallTime:F2}s y={_archer.transform.position.y:F2}");
                        Next(10);
                    }
                    break;
                }
                case 10: // glide fall from 3 m
                {
                    if (Elapsed < 0.3) break;
                    Teleport(_archer, new Vector3(-1.5f, 2.2f, 0.3f), 90f);
                    _archer.GetComponent<UmbrellaGlider>().SetHold(true);
                    _fallStart = Now;
                    Next(11);
                    break;
                }
                case 11:
                {
                    var ctrl = _archer.GetComponent<WeightedChildController>();
                    var glider = _archer.GetComponent<UmbrellaGlider>();
                    if ((ctrl.IsGrounded && Elapsed > 0.5) || Elapsed > 16)
                    {
                        _glideFallTime = Now - _fallStart;
                        Log($"umbrella/glide: time={_glideFallTime:F2}s " +
                            $"freefall={_freeFallTime:F2}s driftedX={_archer.transform.position.x + 1.5f:F2}m " +
                            $"verdict={(_glideFallTime > _freeFallTime * 1.8 ? "PASS" : "FAIL")}");
                        glider.SetHold(false);
                        Next(12);
                    }
                    break;
                }
                case 12: // co-op boost onto crate-stack ledge
                {
                    if (Elapsed < 0.3) break;
                    Teleport(_tinkerer, new Vector3(-5.6f, 0.02f, 1.3f), -90f);
                    Teleport(_archer, new Vector3(-5.45f, 0.02f, 1.3f), -90f);
                    var boost = _tinkerer.GetComponent<CoopBoost>();
                    bool started = boost.TryBoost();
                    Log($"boost: started={started}");
                    Next(13);
                    break;
                }
                case 13:
                {
                    var boost = _tinkerer.GetComponent<CoopBoost>();
                    var ledge = GameObject.Find("LedgeTarget");
                    float dy = Mathf.Abs(_archer.transform.position.y - ledge.transform.position.y);
                    if ((!boost.IsBoosting && Elapsed > 0.5) || Elapsed > 5)
                    {
                        Log($"boost/ledge: archerY={_archer.transform.position.y:F2} " +
                            $"ledgeY={ledge.transform.position.y:F2} dy={dy:F2} " +
                            $"verdict={(dy < 0.2f ? "PASS" : "FAIL")}");
                        Next(14);
                    }
                    break;
                }
                case 14: // callout ping, Tinkerer listens
                {
                    if (Elapsed < 0.3) break;
                    Teleport(_tinkerer, new Vector3(-4.5f, 0.02f, 0.8f), 90f);
                    var callout = _archer.GetComponent<Callout>();
                    int heard = callout.Ping();
                    var listener = _tinkerer.GetComponent<CalloutListener>();
                    Log($"callout: heard={heard} listenerCount={listener.HeardCount} " +
                        $"pulseIntensity={callout.pulseLight.intensity:F1} " +
                        $"verdict={(heard >= 1 && listener.HeardCount >= 1 ? "PASS" : "FAIL")}");
                    Next(15);
                    break;
                }
                case 15:
                {
                    if (Elapsed < 0.5) break;
                    Finish(null);
                    break;
                }
            }
        }

        private static void Finish(string error)
        {
            if (error != null) Log(error);
            int pass = Lines.FindAll(l => l.Contains("verdict=PASS")).Count;
            int fail = Lines.FindAll(l => l.Contains("verdict=FAIL")).Count;
            string summary = $"TOOLS TEST: {pass} PASS, {fail} FAIL";
            Lines.Add(summary);
            Debug.Log("[ToolsTest] " + summary);
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/tools_result.txt"));
            File.WriteAllLines(outPath, Lines);
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            _step = 0;
            _shotTaken = false;
            EditorApplication.isPlaying = false;
        }
    }
}
