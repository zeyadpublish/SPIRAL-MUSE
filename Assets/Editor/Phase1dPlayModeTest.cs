using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Core;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1d Play Mode tests: Mixamo retarget locomotion (both kids),
    /// bow action state, companion follow + callout return, checkpoint
    /// activation + death respawn + save/load roundtrip. Logs measured
    /// PASS/FAIL to phase1d_result.txt, captures run/bow screenshots.
    /// </summary>
    [InitializeOnLoad]
    public static class Phase1dPlayModeTest
    {
        private const string Key = "Spiral.Phase1dTest";
        private static readonly List<string> Lines = new List<string>();
        private static int _step;
        private static double _stepStart;
        private static bool _started, _shotRun, _shotBow;
        private static GameObject _archer, _tinkerer;
        private static Vector3 _tinkStart;
        private static float _maxFollowDist;

        static Phase1dPlayModeTest() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Phase1d Play Mode Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
            Debug.Log("[Phase1dTest] Entering Play Mode...");
        }

        private static double Now => Time.time; // game time (Mesa fps < realtime)
        private static double Elapsed => Now - _stepStart;

        private static void Log(string line)
        {
            Lines.Add(line);
            Debug.Log("[Phase1dTest] " + line);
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
            go.GetComponent<WeightedChildController>()?.Launch(0f);
        }

        private static Animator Anim(GameObject go) =>
            go.GetComponentInChildren<Animator>(true);

        private static string StateName(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null) return "none";
            var info = a.GetCurrentAnimatorStateInfo(0);
            foreach (var n in new[] { "Locomotion", "CrouchIdle", "CrouchMove",
                     "Jump", "Fall", "Climb", "Push", "Pull", "Carry",
                     "BowShoot", "Melee", "Throw", "Hit", "Die" })
                if (info.IsName(n)) return n;
            return "unknown";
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
                    Finish("FAIL: kids not found");
                    return;
                }
                var aa = Anim(_archer); var ta = Anim(_tinkerer);
                Log($"avatars: archer human={aa?.isHuman} valid={aa?.avatar?.isValid} " +
                    $"ctrl={aa?.runtimeAnimatorController?.name}; tinkerer " +
                    $"human={ta?.isHuman} valid={ta?.avatar?.isValid} " +
                    $"ctrl={ta?.runtimeAnimatorController?.name}");
                Next(0);
            }

            var aCtrl = _archer.GetComponent<WeightedChildController>();
            var ai = _tinkerer.GetComponent<CompanionAI>();

            switch (_step)
            {
                case 0: // settle, stage west, archer sprints east, AI follows
                {
                    if (Elapsed < 0.5) break;
                    Teleport(_archer, new Vector3(-9f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-10.2f, 0.02f, 0.3f), 90f);
                    _tinkStart = _tinkerer.transform.position;
                    _maxFollowDist = 0f;
                    aCtrl.SetTestInput(Vector2.right, sprint: true);
                    Next(1);
                    break;
                }
                case 1: // run 3s, screenshot mid-run
                {
                    _maxFollowDist = Mathf.Max(_maxFollowDist,
                        ai != null ? ai.DistanceToPlayer : 99f);
                    if (Elapsed > 1.6 && !_shotRun)
                    {
                        _shotRun = true;
                        if (Camera.main != null)
                            Phase1cBuilder.Capture(Camera.main,
                                "Unity_Retarget_Run.png");
                        Log($"mid-run: archerState={StateName(Anim(_archer))} " +
                            $"speedParam={Anim(_archer).GetFloat("Speed"):F2} " +
                            $"tinkererState={StateName(Anim(_tinkerer))} " +
                            $"tinkSpeedParam={Anim(_tinkerer).GetFloat("Speed"):F2}");
                    }
                    if (Elapsed < 3.0) break;
                    aCtrl.SetTestInput(Vector2.zero);
                    float tinkMoved = Vector3.Distance(_tinkStart,
                        _tinkerer.transform.position);
                    Log($"follow: archerX={_archer.transform.position.x:F2} " +
                        $"tinkererMoved={tinkMoved:F2}m maxDist={_maxFollowDist:F2}m " +
                        $"endDist={(ai != null ? ai.DistanceToPlayer : -1):F2}m " +
                        $"aiState={ai?.CurrentState} " +
                        $"PASS={tinkMoved > 3f && _maxFollowDist < 6f}");
                    Next(2);
                    break;
                }
                case 2: // settle, then bow action
                {
                    if (Elapsed < 1.2) break;
                    Teleport(_archer, new Vector3(-1f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-2.4f, 0.02f, 0.3f), 90f);
                    aCtrl.PlayAction("BowShoot");
                    Next(3);
                    break;
                }
                case 3:
                {
                    if (Elapsed > 0.55 && !_shotBow)
                    {
                        _shotBow = true;
                        if (Camera.main != null)
                            Phase1cBuilder.Capture(Camera.main,
                                "Unity_Retarget_Bow.png");
                        Log($"bow: archerState={StateName(Anim(_archer))} " +
                            $"PASS={StateName(Anim(_archer)) == "BowShoot"}");
                    }
                    if (Elapsed < 1.0) break;
                    Next(4);
                    break;
                }
                case 4: // callout: strand companion west, ping, it returns
                {
                    Teleport(_archer, new Vector3(2f, 0.02f, 0.3f), 90f);
                    Teleport(_tinkerer, new Vector3(-9f, 0.02f, 0.3f), 90f);
                    var callout = _archer.GetComponent<Callout>();
                    if (callout != null) callout.radius = 20f;
                    int heard = callout != null ? callout.Ping() : 0;
                    Log($"callout: heard={heard} startDist=" +
                        $"{(ai != null ? ai.DistanceToPlayer : -1):F2}m");
                    Next(5);
                    break;
                }
                case 5:
                {
                    float d = ai != null ? ai.DistanceToPlayer : 99f;
                    if (d < 1.8f || Elapsed > 9.0)
                    {
                        Log($"callout-return: endDist={d:F2}m time={Elapsed:F1}s " +
                            $"answered={ai?.CalloutsAnswered} PASS={d < 1.8f}");
                        Next(6);
                    }
                    break;
                }
                case 6: // checkpoint activation via trigger
                {
                    Teleport(_archer, new Vector3(6f, 0.02f, 0.3f), 90f);
                    Next(7);
                    break;
                }
                case 7:
                {
                    if (Elapsed < 0.6) break;
                    var sys = Object.FindFirstObjectByType<CheckpointSystem>();
                    Log($"checkpoint: active={sys?.Active?.id} " +
                        $"PASS={sys?.Active?.id == "testbed_mid"}");
                    // Death stub: drop archer below killY.
                    Teleport(_archer, new Vector3(6f, -8f, 0.3f), 90f);
                    Next(8);
                    break;
                }
                case 8:
                {
                    if (Elapsed < 0.8) break;
                    var sys = Object.FindFirstObjectByType<CheckpointSystem>();
                    float da = Vector3.Distance(_archer.transform.position,
                        new Vector3(6f, 0f, 0.3f));
                    float dt = Vector3.Distance(_tinkerer.transform.position,
                        new Vector3(6f, 0f, 0.3f));
                    Log($"respawn: archerDistToCp={da:F2}m tinkererDistToCp={dt:F2}m " +
                        $"respawns={sys?.Respawns} PASS={da < 1.2f && dt < 1.2f}");
                    // Save/load roundtrip.
                    SaveSystem.Current.secrets.Clear();
                    SaveSystem.RecordSecret("statue_testbed");
                    bool saved = SaveSystem.Save();
                    var loaded = SaveSystem.Load();
                    bool ok = saved && loaded != null &&
                              loaded.checkpointId == "testbed_mid" &&
                              loaded.secrets.Contains("statue_testbed") &&
                              loaded.chapter == 1;
                    Log($"save-load: saved={saved} checkpoint={loaded?.checkpointId} " +
                        $"secrets={string.Join(",", loaded?.secrets ?? new List<string>())} " +
                        $"path={SaveSystem.SavePath} PASS={ok}");
                    bool restored = sys != null && sys.RestoreFromSave();
                    Log($"restore-from-save: PASS={restored}");
                    Finish(null);
                    break;
                }
            }
        }

        private static void Finish(string fail)
        {
            if (fail != null) Log(fail);
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews", "phase1d_result.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllLines(outPath, Lines);
            Debug.Log("[Phase1dTest] DONE -> " + outPath);
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
        }
    }
}
