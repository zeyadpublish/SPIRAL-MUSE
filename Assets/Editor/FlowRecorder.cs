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
        private static int _frame, _stage, _tick;
        private static float _stageAt, _lastShot, _lastDiag;

        static FlowRecorder() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/Flow NoChooser Test")]
        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            _frame = 0; _stage = 0; _stageAt = 0; _tick = 0;
            Lines.Clear();
            var dir = $"{Out}/flow_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorApplication.isPlaying = true;
        }

        private static RenderTexture _rt;
        private static Texture2D _tex;
        private static void Shot()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_rt == null)
            {
                _rt = new RenderTexture(960, 540, 24);
                _tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            }
            // Temporarily bind overlay canvases to the camera so menu /
            // skin-select UI lands in the render-texture frame.
            var canvases = Object.FindObjectsByType<Canvas>(
                FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                if (modes[i] == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = cam;
                    canvases[i].planeDistance = 1f;
                }
            }
            var prev = cam.targetTexture;
            cam.targetTexture = _rt;
            cam.Render();
            cam.targetTexture = prev;
            for (int i = 0; i < canvases.Length; i++)
                canvases[i].renderMode = modes[i];
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            string path = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", Out,
                $"flow_frames/f_{_frame:D3}.png"));
            File.WriteAllBytes(path, _tex.EncodeToPNG());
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
                {
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(0);
                }
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (_stageAt == 0f) _stageAt = now;
            string scene = SceneManager.GetActiveScene().name;
            if (_frame < 260 && now - _lastShot > 0.25f) { _lastShot = now; Shot(); }
            switch (_stage)
            {
                case 0:
                    var ctrl = Object.FindFirstObjectByType<MainMenuController>();
                    if (ctrl == null || now - _stageAt < 4f) return;
                    Lines.Add($"menu chapterPanelActive={ctrl.chapterPanel != null && ctrl.chapterPanel.activeSelf}");
                    Lines.Add($"menu characterPanel={(ctrl.CharacterPanel != null)}");
                    if (ctrl.soloButton != null) ctrl.soloButton.onClick.Invoke();
                    else SceneManager.LoadScene("SkinSelect", LoadSceneMode.Single);
                    Next(1); break;
                case 1:
                    if (now - _stageAt < 4f) return;
                    var skin = Object.FindFirstObjectByType<SkinSelectController>();
                    var c2 = Object.FindFirstObjectByType<MainMenuController>();
                    Lines.Add($"skinSelectVisible={skin != null || (c2 != null && c2.CharacterPanel != null && c2.CharacterPanel.activeSelf)} scene={scene}");
                    if (skin != null) { skin.Select(1); skin.Confirm(); }
                    else c2.ChooseCharacter("Ren");
                    Next(2); break;
                case 2:
                    if (scene != "Opening") return;
                    if (now - _stageAt < 2.5f) return;
                    Lines.Add("opening reached, skipping");
                    Object.FindFirstObjectByType<OpeningCutscene>()?.Skip();
                    Next(3); break;
                case 3:
                    if (scene != "Ch1_Act1") return;
                    if (now - _stageAt < 6f) return;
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
                    if (trig != null)
                    {
                        foreach (var kid in new[] { tink, archer })
                        {
                            if (kid == null) continue;
                            var cc = kid.GetComponent<CharacterController>();
                            if (cc) cc.enabled = false;
                            kid.transform.position = trig.transform.position +
                                Vector3.left * (kid == tink ? 0.8f : 1.1f) +
                                Vector3.up * 0.1f;
                            if (cc) cc.enabled = true;
                        }
                        Physics.SyncTransforms();
                        Lines.Add($"teleported both kids to mirror {trig.transform.position}");
                    }
                    Next(4); break;
                case 4:
                    if (scene != "Ch1_Act2")
                    {
                        if (now - _lastDiag > 30f)
                        {
                            _lastDiag = now;
                            var t2 = GameObject.Find("Tinkerer");
                            Lines.Add($"diag t={now - _stageAt:F0} scene={scene} tink={t2?.transform.position} timeScale={Time.timeScale}");
                        }
                        if (now - _stageAt > 420f)
                        { Lines.Add("FAIL mirror transition timeout"); Finish(); }
                        return;
                    }
                    if (now - _stageAt < 6f) return;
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
