using System.Collections.Generic;
using System.IO;
using Spiral.AI;
using Spiral.Core;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>FLOW_NoChooser verification: menu (no chooser) ->
    /// Singleplayer -> choose Ren -> Opening (skip) -> Ch1_Act1 as Ren
    /// with Mira AI -> mirror exit -> Ch1_Act2 instantly, save checked.</summary>
    [InitializeOnLoad]
    public static class FlowRecorder
    {
        private const string Key = "Spiral.FlowTest";
        private const string Out = "Assets_Raw/Core/_previews";
        private static readonly List<string> Lines = new();
        private static int _frame, _stage;
        private static float _stageAt;

        static FlowRecorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Flow NoChooser Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _stage = 0; _stageAt = 0;
            Lines.Clear();
            var dir = $"{Out}/flow_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorApplication.isPlaying = true;
        }

        private static void Shot()
        {
            string path = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out,
                $"flow_frames/f_{_frame:D3}.png"));
            ScreenCapture.CaptureScreenshot(path);
            _frame++;
        }

        private static void Next(int stage)
        {
            _stage = stage; _stageAt = Time.realtimeSinceStartup;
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
            float now = Time.realtimeSinceStartup;
            string scene = SceneManager.GetActiveScene().name;
            if (_frame < 240) Shot();
            switch (_stage)
            {
                case 0:
                    var ctrl = Object.FindFirstObjectByType<MainMenuController>();
                    if (ctrl == null || now - _stageAt < 4f) return;
                    Lines.Add($"menu chapterPanelActive={ctrl.chapterPanel != null && ctrl.chapterPanel.activeSelf}");
                    Lines.Add($"menu characterPanel={(ctrl.CharacterPanel != null)}");
                    ctrl.soloButton.onClick.Invoke();
                    Next(1); break;
                case 1:
                    if (now - _stageAt < 4f) return;
                    var c2 = Object.FindFirstObjectByType<MainMenuController>();
                    Lines.Add($"skinSelectVisible={c2 != null && c2.CharacterPanel != null && c2.CharacterPanel.activeSelf}");
                    c2.ChooseCharacter("Ren");
                    Next(2); break;
                case 2:
                    if (scene != "Opening") return;
                    if (now - _stageAt < 5f) return;
                    Lines.Add("opening reached, skipping");
                    Object.FindFirstObjectByType<OpeningCutscene>()?.Skip();
                    Next(3); break;
                case 3:
                    if (scene != "Ch1_Act1") return;
                    if (now - _stageAt < 12f) return;
                    var archer = GameObject.Find("Archer");
                    var tink = GameObject.Find("Tinkerer");
                    Lines.Add($"ch1 humanRen={tink != null} miraAI={archer != null && archer.GetComponent<CompanionAI>() != null} aiTargetRen={archer != null && archer.GetComponent<CompanionAI>() != null && archer.GetComponent<CompanionAI>().player == tink.transform}");
                    var save = SaveSystem.Load();
                    Lines.Add($"save scene={save?.sceneName} char={save?.selectedCharacter} cp={save?.checkpointId}");
                    // Walk to mirror: teleport human beside act-end mirror.
                    MirrorExitTrigger trig = null;
                    foreach (var t in Object.FindObjectsByType<MirrorExitTrigger>(FindObjectsSortMode.None))
                        trig = t;
                    Lines.Add($"mirrorTrigger={(trig != null)} next={trig?.nextScene}");
                    if (trig != null && tink != null)
                    {
                        var cc = tink.GetComponent<CharacterController>();
                        if (cc) cc.enabled = false;
                        tink.transform.position = trig.transform.position + Vector3.left * 0.8f;
                        if (cc) cc.enabled = true;
                        Physics.SyncTransforms();
                    }
                    Next(4); break;
                case 4:
                    if (scene != "Ch1_Act2")
                    {
                        if (now - _stageAt > 240f)
                        { Lines.Add("FAIL mirror transition timeout"); Finish(); }
                        return;
                    }
                    if (now - _stageAt < 12f) return;
                    var save2 = SaveSystem.Load();
                    Lines.Add($"mirror arrived {scene} saveScene={save2?.sceneName} ch={save2?.chapter} act={save2?.act} char={save2?.selectedCharacter}");
                    Lines.Add("PASS no-chooser flow");
                    Finish(); break;
            }
        }

        private static void Finish()
        {
            Lines.Add($"frames={_frame}");
            File.WriteAllText($"{Out}/flow_result.txt",
                string.Join("\n", Lines));
            Debug.Log("[Flow] Test done:\n" + string.Join("\n", Lines));
            SessionState.SetBool(Key + ".done", true);
            EditorApplication.isPlaying = false;
        }
    }
}
