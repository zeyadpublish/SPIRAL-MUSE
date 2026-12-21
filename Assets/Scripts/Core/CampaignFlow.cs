using System.Collections;
using Spiral.AI;
using Spiral.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Core
{
    /// <summary>
    /// Zeyad flow (2026-12-21): NO chapter chooser. New/Singleplayer ->
    /// choose Mira or Ren (other = AI companion) -> Opening -> Ch1 Act1
    /// instantly. Every act/chapter end mirror takes both kids instantly
    /// to the next act/chapter (long chapters, each a different story
    /// continuing the canon). Every checkpoint autosaves scene+character;
    /// Continue/reconnect resumes the same checkpoint/progress.
    /// Runtime bootstrap: no scene rewiring needed in existing acts.
    /// </summary>
    public class CampaignFlow : MonoBehaviour
    {
        public static readonly string[] Sequence =
        {
            "Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4",
            "Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4",
            "Ch3_Act1","Ch3_Act2","Ch3_Act3","Ch3_Act4",
            "Ch4_Act1","Ch4_Act2","Ch4_Act3","Ch4_Act4",
            "Ch5_Act1","Ch5_Act2","Ch5_Act3","Ch5_Act4",
            "Ch6_Act1","Ch6_Act2","Ch6_Act3","Ch6_Act4",
        };

        private static CampaignFlow _instance;
        private bool _transitioning;
        private float _fade;
        private string _banner = "";
        private float _bannerUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("CampaignFlow");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CampaignFlow>();
            SceneManager.sceneLoaded += _instance.OnSceneLoaded;
        }

        public static int IndexOf(string scene) =>
            System.Array.IndexOf(Sequence, scene);
        public static bool IsGameplay(string scene) => IndexOf(scene) >= 0;
        public static string NextScene(string scene)
        {
            int i = IndexOf(scene);
            return i >= 0 && i + 1 < Sequence.Length ? Sequence[i + 1] : null;
        }
        public static void Parse(string scene, out int chapter, out int act)
        {
            chapter = 1; act = 1;
            int i = IndexOf(scene);
            if (i >= 0) { chapter = i / 4 + 1; act = i % 4 + 1; }
        }

        /// <summary>New game / singleplayer: save character, opening, Ch1.</summary>
        public static void StartNewGame(string character)
        {
            var d = new SaveData
            {
                chapter = 1, act = 1, checkpointId = "",
                sceneName = "Ch1_Act1",
                selectedCharacter = character == "Ren" ? "Ren" : "Mira",
                mode = "Singleplayer",
            };
            SaveSystem.Save(d);
            Debug.Log($"[Flow] New game as {d.selectedCharacter} -> Opening -> Ch1_Act1");
            SceneManager.LoadScene("Opening", LoadSceneMode.Single);
        }

        /// <summary>Continue / reconnect: same scene, checkpoint, character.</summary>
        public static void ContinueSaved()
        {
            var d = SaveSystem.Load();
            if (d == null || !IsGameplay(d.sceneName))
            {
                // Old saves without sceneName: derive from chapter/act.
                if (d != null)
                {
                    int i = Mathf.Clamp((d.chapter - 1) * 4 + (d.act - 1),
                                        0, Sequence.Length - 1);
                    d.sceneName = Sequence[i];
                    SaveSystem.Save(d);
                }
                else { StartNewGame("Mira"); return; }
            }
            if (!Application.CanStreamedLevelBeLoaded(d.sceneName))
            {
                Debug.LogWarning($"[Flow] Saved scene {d.sceneName} not in build yet");
                SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
                return;
            }
            Debug.Log($"[Flow] Continue {d.sceneName} cp={d.checkpointId} as {d.selectedCharacter}");
            SceneManager.LoadScene(d.sceneName, LoadSceneMode.Single);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _transitioning = false; _fade = 0f;
            if (!IsGameplay(scene.name)) return;
            StartCoroutine(SetupGameplay(scene.name));
        }

        private IEnumerator SetupGameplay(string sceneName)
        {
            yield return null; // let scene Awake/Start settle
            yield return null;
            var data = SaveSystem.Load() ?? SaveSystem.Current;
            string chosen = data != null && data.selectedCharacter == "Ren"
                ? "Ren" : "Mira";
            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");
            GameObject human = chosen == "Ren" ? tinkerer : archer;
            GameObject companion = chosen == "Ren" ? archer : tinkerer;
            if (human != null && companion != null)
            {
                human.GetComponent<WeightedChildController>()?.ClearTestInput();
                var ai = companion.GetComponent<CompanionAI>() ??
                         companion.AddComponent<CompanionAI>();
                ai.SetPlayer(human.transform);
                ai.ResumeFollow();
                Debug.Log($"[Flow] Human={human.name} ({chosen}) AI companion={companion.name}");
            }
            // Resume exact checkpoint when returning to the saved scene.
            var cps = FindFirstObjectByType<CheckpointSystem>();
            if (cps != null && data != null && data.sceneName == sceneName &&
                !string.IsNullOrEmpty(data.checkpointId))
            {
                if (cps.RestoreFromSave())
                    Debug.Log($"[Flow] Resumed checkpoint {data.checkpointId}");
            }
            // Exact-state resume: positions saved on every progress.
            if (data != null && data.sceneName == sceneName && data.hasPositions)
            {
                RestorePos(archer, data.archerPosition);
                RestorePos(tinkerer, data.tinkererPosition);
                Debug.Log("[Flow] Resumed exact kid positions");
            }
            if (cps != null && cps.checkpoints.Count > 0 &&
                (data == null || data.sceneName != sceneName ||
                 string.IsNullOrEmpty(data.checkpointId)))
            {
                // Fresh act entry: autosave act start so disconnect resumes here.
                Parse(sceneName, out int ch, out int act);
                SaveSystem.Current.chapter = ch;
                SaveSystem.Current.act = act;
                SaveSystem.Current.sceneName = sceneName;
                SaveSystem.Current.checkpointId = cps.checkpoints[0].id;
                SaveSystem.Save();
            }
            foreach (var tool in new[] { "Bow", "Wrench", "Flashlight", "Umbrella" })
                SaveSystem.RecordUnique(SaveSystem.Current.tools, tool);
            SaveSystem.RecordProgress("scene-enter:" + sceneName);
            InstallMirrorExits(sceneName, human);
            ShowBanner(ChapterTitle(sceneName));
        }

        public static string ChapterTitle(string scene)
        {
            Parse(scene, out int ch, out int act);
            string[] names = { "The Sunken Necropolis", "The Candy Factory",
                "The Floating Carnevale", "The Abandoned Institute",
                "The Foundry of Hollows", "The Mirror Lighthouse" };
            return $"Chapter {ch} — {names[Mathf.Clamp(ch - 1, 0, 5)]}  ·  Act {act}";
        }

        private void InstallMirrorExits(string sceneName, GameObject human)
        {
            string next = NextScene(sceneName);
            int installed = 0;
            foreach (var t in FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
            {
                string n = t.name;
                bool isMirror = n.StartsWith("MirrorExit") ||
                                n.StartsWith("MirrorThreshold") ||
                                n.StartsWith("MirrorEscape") ||
                                n == "MirrorPoint";
                if (!isMirror || t.GetComponent<MirrorExitTrigger>() != null)
                    continue;
                var trig = t.gameObject.AddComponent<MirrorExitTrigger>();
                trig.flow = this; trig.nextScene = next; trig.mirrorPoint = t;
                trig.fromScene = sceneName; trig.human = human;
                installed++;
            }
            Debug.Log($"[Flow] Mirror exits installed={installed} {sceneName}->{next ?? "(end)"}");
        }

        public void EnterMirror(string fromScene, string nextScene,
                                Transform mirrorPoint = null)
        {
            Debug.Log($"[Flow] EnterMirror called {fromScene}->{nextScene} transitioning={_transitioning}");
            if (_transitioning) return;
            _transitioning = true;
            StartCoroutine(MirrorTransition(fromScene, nextScene, mirrorPoint));
        }

        private IEnumerator MirrorTransition(string fromScene, string nextScene,
                                             Transform mirrorPoint = null)
        {
            // Zeyad: SHORT WALK THROUGH the mirror, not instant teleport.
            // Both kids walk into the mirror surface (~2.4s), silver
            // fade swallows them, then the next act/chapter loads.
            ShowBanner("Through the mirror…");
            var kids = new[] { GameObject.Find("Archer"),
                               GameObject.Find("Tinkerer") };
            Vector3 target = mirrorPoint != null ? mirrorPoint.position
                : (kids[0] != null ? kids[0].transform.position : Vector3.zero);
            float walk = 0f;
            while (walk < 2.4f)
            {
                walk += Time.deltaTime;
                for (int i = 0; i < kids.Length; i++)
                {
                    if (kids[i] == null) continue;
                    var ctrl = kids[i].GetComponent<WeightedChildController>();
                    Vector3 to = target + Vector3.right * (i == 0 ? -0.3f : 0.3f)
                                 - kids[i].transform.position;
                    to.y = 0f;
                    if (ctrl != null && to.magnitude > 0.12f)
                        ctrl.SetTestInput(new Vector2(to.x, to.z).normalized);
                    else if (ctrl != null)
                        ctrl.SetTestInput(Vector2.zero);
                }
                _fade = Mathf.Clamp01((walk - 1.5f) / 0.9f);
                yield return null;
            }
            foreach (var kid in kids)
                kid?.GetComponent<WeightedChildController>()
                    ?.SetTestInput(Vector2.zero);
            _fade = 1f;
            yield return new WaitForSeconds(0.35f);
            if (nextScene == null || !Application.CanStreamedLevelBeLoaded(nextScene))
            {
                // Next act not built yet: save progress at the mirror and
                // return to menu; Continue resumes when it ships.
                if (nextScene != null)
                {
                    Parse(nextScene, out int ch, out int act);
                    SaveSystem.Current.chapter = ch;
                    SaveSystem.Current.act = act;
                    SaveSystem.Current.sceneName = nextScene;
                    SaveSystem.Current.checkpointId = "";
                    SaveSystem.Save();
                }
                Debug.Log("[Flow] Mirror reached; next chapter continues soon");
                SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
                yield break;
            }
            Parse(nextScene, out int nch, out int nact);
            SaveSystem.Current.chapter = nch;
            SaveSystem.Current.act = nact;
            SaveSystem.Current.sceneName = nextScene;
            SaveSystem.Current.checkpointId = "";
            SaveSystem.RecordProgress($"chapter-transition:{fromScene}->{nextScene}");
            Debug.Log($"[Flow] Mirror {fromScene} -> {nextScene} (saved)");
            SceneManager.LoadScene(nextScene, LoadSceneMode.Single);
        }

        private static void RestorePos(GameObject kid, Vector3 pos)
        {
            if (kid == null || pos == Vector3.zero) return;
            var cc = kid.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            kid.transform.position = pos;
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private float _pollAt;
        private void Update()
        {
            // Autosave every progress: room entered + tool pickup.
            if (Time.time < _pollAt) return;
            _pollAt = Time.time + 0.5f;
            string scene = SceneManager.GetActiveScene().name;
            if (!IsGameplay(scene)) return;
            var human = GameObject.Find(
                SaveSystem.Current.selectedCharacter == "Ren"
                    ? "Tinkerer" : "Archer") ?? GameObject.Find("Archer");
            if (human == null) return;
            RoomZone best = null; float bestD = float.MaxValue;
            foreach (var room in FindObjectsByType<RoomZone>(
                         FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(human.transform.position,
                                           room.transform.position);
                if (d < bestD) { bestD = d; best = room; }
            }
            if (best != null && best.roomId != SaveSystem.Current.lastRoomId)
            {
                SaveSystem.Current.lastRoomId = best.roomId;
                SaveSystem.RecordUnique(SaveSystem.Current.visitedRooms,
                                        best.roomId);
                SaveSystem.RecordProgress("room-enter:" + best.roomId);
            }
            foreach (var t in FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
            {
                if (!t.name.Contains("Pickup") || !t.gameObject.activeSelf)
                    continue;
                Vector3 d = human.transform.position - t.position; d.y = 0f;
                if (d.magnitude < 1.0f)
                {
                    SaveSystem.RecordUnique(SaveSystem.Current.tools, t.name);
                    t.gameObject.SetActive(false);
                    SaveSystem.RecordProgress("tool-pickup:" + t.name);
                }
            }
        }

        private void ShowBanner(string text)
        {
            _banner = text; _bannerUntil = Time.time + 4f;
        }

        private void OnGUI()
        {
            if (_fade > 0.001f)
            {
                GUI.color = new Color(0.75f, 0.82f, 0.85f, _fade * 0.92f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height),
                                Texture2D.whiteTexture);
            }
            if (Time.time < _bannerUntil && _banner.Length > 0)
            {
                var s = new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontSize = 26 };
                s.normal.textColor = new Color(0.92f, 0.88f, 0.78f, 0.95f);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.10f, Screen.width, 44),
                          _banner, s);
            }
        }
    }

    /// <summary>Proximity mirror: human kid touching the act-end mirror
    /// travels instantly (with companion) to the next act/chapter.</summary>
    public class MirrorExitTrigger : MonoBehaviour
    {
        public CampaignFlow flow;
        public string fromScene, nextScene;
        public GameObject human;
        public Transform mirrorPoint;
        public float radius = 1.6f;
        private float _armedAt;

        private void Start() => _armedAt = Time.time + 2f; // spawn grace

        private void Update()
        {
            if (flow == null || Time.time < _armedAt) return;
            if (human == null) human = GameObject.Find("Archer");
            if (human == null) return;
            Vector3 d = human.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < radius)
                flow.EnterMirror(fromScene, nextScene, mirrorPoint);
        }
    }
}
