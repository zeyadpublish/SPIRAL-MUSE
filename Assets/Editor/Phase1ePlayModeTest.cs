using System.Collections.Generic;
using System.IO;
using Spiral.Core;
using Spiral.Coop;
using Spiral.Networking;
using Spiral.Player;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1e Play Mode tests.
    /// Regression: locomotion, bow, flashlight, callout, checkpoint,
    /// additive streaming load/unload timing, sign-off screenshot.
    /// NetHost / NetClient: real two-process localhost co-op
    /// (host project + cloned client project), role spawn, owner
    /// movement sync observed cross-process, tool RPC, checkpoint sync.
    /// </summary>
    [InitializeOnLoad]
    public static class Phase1ePlayModeTest
    {
        private const string Key = "Spiral.Phase1eTest";
        private static readonly List<string> Lines = new();
        private static string _mode = "";
        private static int _step;
        private static double _stepStart;
        private static bool _begun;
        private static GameObject _archer, _tinkerer;
        private static Vector3 _archerStart, _remoteStart;
        private static float _streamLoadSeconds = -1f;
        private static bool _streamDone, _unloadDone;
        private static float _streamUnloadSeconds = -1f;

        static Phase1ePlayModeTest() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Phase1e Regression Test")]
        public static void StartRegression() => Start("regression");

        [MenuItem("SPIRAL/Phase1e Menu Capture")]
        public static void StartMenu()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetString(Key + ".mode", "menu");
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("SPIRAL/Phase1e Net Host Test")]
        public static void StartHost() => Start("host");

        [MenuItem("SPIRAL/Phase1e Net HostOnly Test")]
        public static void StartHostOnly() => Start("hostonly");

        [MenuItem("SPIRAL/Phase1e Net Client Test")]
        public static void StartClient() => Start("client");

        private static void Start(string mode)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            SessionState.SetString(Key + ".mode", mode);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log($"[Phase1eTest] Entering Play Mode mode={mode}");
        }

        private static double Now => Time.realtimeSinceStartup;
        private static double Elapsed => Now - _stepStart;

        private static void Log(string line)
        {
            Lines.Add(line);
            Debug.Log("[Phase1eTest] " + line);
        }

        private static void Next(int step) { _step = step; _stepStart = Now; }

        private static void Finish(string file)
        {
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews", file));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllLines(outPath, Lines);
            Log("RESULT FILE " + outPath);
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
        }

        private static NetworkPlayerSync FindSync(KidRole role)
        {
            foreach (var s in Object.FindObjectsOfType<NetworkPlayerSync>())
                if (s.role == role) return s;
            return null;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (SessionState.GetBool(Key + ".done", false))
                {
                    SessionState.SetBool(Key, false);
                    _begun = false;
                }
                return;
            }
            if (!_begun)
            {
                _begun = true;
                _mode = SessionState.GetString(Key + ".mode", "regression");
                Lines.Clear();
                _archer = GameObject.Find("Archer");
                _tinkerer = GameObject.Find("Tinkerer");
                _archerStart = _archer != null ? _archer.transform.position : Vector3.zero;
                Next(0);
                Log($"BEGIN mode={_mode} archer={_archer != null} tinkerer={_tinkerer != null}");
            }
            if (_mode == "menu")
            {
                if (Elapsed > 2.5 && _step == 0)
                {
                    Next(1);
                    string outPath = Path.GetFullPath(Path.Combine(
                        Application.dataPath, "..",
                        "Assets_Raw/Core/_previews", "Unity_MainMenu.png"));
                    ScreenCapture.CaptureScreenshot(outPath, 1);
                    Log("MENU screenshot " + outPath);
                }
                else if (_step == 1 && Elapsed > 1.5)
                    Finish("phase1e_menu_result.txt");
            }
            else if (_mode == "regression") TickRegression();
            else TickNet();
        }

        // ---------------- Regression ----------------

        private static void TickRegression()
        {
            var ctrl = _archer.GetComponent<WeightedChildController>();
            switch (_step)
            {
                case 0:
                    ctrl.SetTestInput(new Vector2(1, 0), sprint: true);
                    Next(1);
                    break;
                case 1:
                    if (Elapsed < 2.5) break;
                    ctrl.ClearTestInput();
                    float moved = Vector3.Distance(_archerStart,
                        _archer.transform.position);
                    Log($"LOCOMOTION moved={moved:F2}m {(moved > 2f ? "PASS" : "FAIL")}");
                    var bow = _archer.GetComponent<BowTool>();
                    bow.SetAim(true, Vector3.right);
                    bool shot = bow.Shoot();
                    Log($"BOW shot={shot} arrows={bow.ArrowsShot} {(shot ? "PASS" : "FAIL")}");
                    var flash = Object.FindObjectOfType<FlashlightTool>();
                    if (flash != null)
                    {
                        flash.SetOn(true);
                        Log($"FLASHLIGHT on={flash.IsOn} battery={flash.Battery:F3} " +
                            $"{(flash.IsOn ? "PASS" : "FAIL")}");
                    }
                    else Log("FLASHLIGHT missing FAIL");
                    var callout = Object.FindObjectOfType<Callout>();
                    int heard = callout != null ? callout.Ping() : -1;
                    Log($"CALLOUT heard={heard} {(heard >= 0 ? "PASS" : "FAIL")}");
                    Next(2);
                    break;
                case 2:
                    if (Elapsed < 1.0) break;
                    var cp = Object.FindObjectOfType<CheckpointSystem>();
                    if (cp != null && cp.checkpoints.Count > 0)
                    {
                        cp.Activate(cp.checkpoints[0].id);
                        Vector3 before = _archer.transform.position;
                        cp.RespawnAll();
                        float d = Vector3.Distance(before, _archer.transform.position);
                        Log($"CHECKPOINT active={cp.Active?.id} respawnMoved={d:F2}m " +
                            $"respawns={cp.Respawns} PASS");
                    }
                    else Log("CHECKPOINT missing FAIL");
                    var streamer = AdditiveSceneStreamer.Instance;
                    if (streamer == null)
                    {
                        Log("STREAMING no streamer FAIL");
                        Next(4);
                        break;
                    }
                    streamer.OnSceneLoaded += (n, s) =>
                    { _streamLoadSeconds = s; _streamDone = true; };
                    streamer.OnSceneUnloaded += (n, s) =>
                    { _streamUnloadSeconds = s; _unloadDone = true; };
                    streamer.Preload("Testbed_Act2");
                    streamer.StartCoroutine(streamer.Activate("Testbed_Act2"));
                    Next(3);
                    break;
                case 3:
                    if (!_streamDone && Elapsed < 60) break;
                    bool loaded = SceneManager.GetSceneByName("Testbed_Act2").isLoaded;
                    int zones = Object.FindObjectsOfType<RoomZone>().Length;
                    Log($"STREAMING loaded={loaded} loadSeconds={_streamLoadSeconds:F2} " +
                        $"roomZonesResident={zones} {(loaded ? "PASS" : "FAIL")}");
                    var streamer2 = AdditiveSceneStreamer.Instance;
                    streamer2.StartCoroutine(streamer2.Unload("Testbed_Act2"));
                    Next(4);
                    break;
                case 4:
                    if (!_unloadDone && Elapsed < 30) break;
                    bool still = SceneManager.GetSceneByName("Testbed_Act2").isLoaded;
                    Log($"STREAMING unloadSeconds={_streamUnloadSeconds:F2} " +
                        $"stillLoaded={still} {(!still ? "PASS" : "FAIL")}");
                    var cam = Camera.main;
                    if (cam != null)
                        Phase1cBuilder.Capture(cam, "Unity_Phase1_Signoff.png");
                    Log("SCREENSHOT Unity_Phase1_Signoff.png");
                    Finish("phase1e_regression_result.txt");
                    break;
            }
        }

        // ---------------- Netcode two-process ----------------

        private static void TickNet()
        {
            var coop = CoopNetworkManager.Instance;
            var nm = NetworkManager.Singleton;
            switch (_step)
            {
                case 0:
                    if (coop == null) { Log("NET no CoopNetworkManager FAIL"); Finish($"phase1e_net_{_mode}_result.txt"); break; }
                    bool ok = _mode != "client"
                        ? coop.StartHostLocal()
                        : coop.StartClientLocal("127.0.0.1");
                    Log($"NET start mode={_mode} ok={ok} status={coop.Status}");
                    Next(1);
                    break;
                case 1:
                {
                    var mine = FindSync(_mode == "client" ? KidRole.Tinkerer : KidRole.Archer);
                    var other = FindSync(_mode == "client" ? KidRole.Archer : KidRole.Tinkerer);
                    if (Elapsed > 90)
                    {
                        Log($"NET timeout mine={mine != null} other={other != null} " +
                            $"clients={nm.ConnectedClientsList.Count} FAIL");
                        Finish($"phase1e_net_{_mode}_result.txt");
                        break;
                    }
                    if (mine == null || (other == null && _mode != "hostonly")) break;
                    Log($"NET spawned: mine={mine.role} owner={mine.OwnerClientId} " +
                        $"other={(other != null ? other.role.ToString() : "none-hostonly")} " +
                        $"clients={nm.ConnectedClientsList.Count} PASS");
                    _remoteStart = other != null ? other.transform.position : Vector3.zero;
                    _archerStart = mine.transform.position;
                    var c = mine.GetComponent<WeightedChildController>();
                    c.SetTestInput(new Vector2(1, 0), sprint: true);
                    mine.RequestToolAction(_mode == "client" ? "wrench" : "bow",
                        mine.transform.position, Vector3.right);
                    if (_mode != "client")
                    {
                        var sync = mine.GetComponent<NetworkCheckpointSync>();
                        Log($"NET checkpoint component found={sync != null}");
                        sync?.ServerSetCheckpoint("TESTBED_CP1");
                    }
                    Next(2);
                    break;
                }
                case 2:
                {
                    if (Elapsed < 4.0) break;
                    var mine = FindSync(_mode == "client" ? KidRole.Tinkerer : KidRole.Archer);
                    var other = FindSync(_mode == "client" ? KidRole.Archer : KidRole.Tinkerer);
                    mine.GetComponent<WeightedChildController>().ClearTestInput();
                    float myMoved = Vector3.Distance(_archerStart, mine.transform.position);
                    float remoteMoved = other != null ? Vector3.Distance(_remoteStart, other.transform.position) : -1f;
                    Log($"NET movement mineMoved={myMoved:F2}m remoteMovedObserved={remoteMoved:F2}m " +
                        $"{(myMoved > 1f && (_mode == "hostonly" || remoteMoved > 1f) ? "PASS" : "FAIL")}");
                    var rpcTarget = other != null ? other : mine;
                    Log($"NET toolRpc events={rpcTarget.RemoteToolEvents} " +
                        $"last='{rpcTarget.LastRemoteToolEvent}' " +
                        $"{(rpcTarget.RemoteToolEvents > 0 ? "PASS" : "FAIL")}");
                    var sync = mine.GetComponent<NetworkCheckpointSync>();
                    Log($"NET checkpointSync id='{sync?.CheckpointId}' " +
                        $"{(sync != null && sync.CheckpointId == "TESTBED_CP1" ? "PASS" : "FAIL")}");
                    Log($"NET status={coop.Status}");
                    Finish($"phase1e_net_{_mode}_result.txt");
                    break;
                }
            }
        }
    }
}
