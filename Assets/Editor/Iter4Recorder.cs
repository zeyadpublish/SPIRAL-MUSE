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
    /// <summary>Iter4 Play Mode proof: hand-hold sync walk, follower crouch
    /// copy, weight plate solo-insufficient then both-kids full press.
    /// Captures frames + result txt, exits editor.</summary>
    [InitializeOnLoad]
    public static class Iter4Recorder
    {
        private const string Key = "Spiral.Iter4Test";
        private static readonly List<string> Lines = new();
        private static int _frame, _stage;
        private static float _stageAt, _lastShot;
        private static WeightedChildController _player, _companionCtrl;
        private static CompanionAI _ai;
        private static WeightPlate _plate;
        private static bool _sawHandHold, _sawCrouchCopy, _sawSolo, _sawBoth;
        private static RenderTexture _rt;
        private static Texture2D _tex;

        static Iter4Recorder() => EditorApplication.update += Tick;

        public static void Start()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity",
                OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            _frame = 0; _stage = 0; _lastShot = 0;
            Lines.Clear();
            string dir = "Assets_Raw/Core/_previews/iter4_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorApplication.isPlaying = true;
        }

        private static void Shot()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_rt == null)
            {
                _rt = new RenderTexture(960, 540, 24);
                _tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            }
            var prev = cam.targetTexture;
            cam.targetTexture = _rt; cam.Render(); cam.targetTexture = prev;
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); _tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/iter4_frames",
                $"f_{_frame:D3}.png")), _tex.EncodeToPNG());
            _frame++;
        }

        private static void Teleport(WeightedChildController c, Vector3 p)
        {
            var cc = c.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            c.transform.position = p;
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private static void Next(int s)
        {
            _stage = s; _stageAt = Time.realtimeSinceStartup;
            Lines.Add($"stage {s} at {_stageAt:F1}");
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying)
                return;
            float now = Time.realtimeSinceStartup;
            if (_stage == 0)
            {
                _ai = Object.FindFirstObjectByType<CompanionAI>();
                _plate = Object.FindFirstObjectByType<WeightPlate>();
                if (_ai == null || _plate == null) return;
                _companionCtrl = _ai.GetComponent<WeightedChildController>();
                foreach (var c in Object.FindObjectsByType<WeightedChildController>(
                             FindObjectsSortMode.None))
                    if (c != _companionCtrl) _player = c;
                if (_player == null) return;
                _ai.player = _player.transform;
                Teleport(_player, new Vector3(24f, 0.1f, 0f));
                Teleport(_companionCtrl, new Vector3(23.2f, 0.1f, 0.4f));
                Lines.Add($"player={_player.name} companion={_companionCtrl.name} plate={_plate.transform.position}");
                Next(1);
                return;
            }
            if (now - _lastShot > 0.12f) { _lastShot = now; Shot(); }
            float t = now - _stageAt;
            switch (_stage)
            {
                case 1: // hand-hold walk east toward plate
                    _player.SetTestInput(new Vector2(1f, 0f));
                    if (_ai.IsHandHolding) _sawHandHold = true;
                    if (t > 4f) Next(2);
                    break;
                case 2: // crouch copy
                    _player.SetTestInput(Vector2.zero, crouch: true);
                    if (_ai.CopiedCrouch) _sawCrouchCopy = true;
                    if (t > 2.5f) Next(3);
                    break;
                case 3: // solo on plate: insufficient
                    if (t < 0.1f) { Teleport(_player, new Vector3(27.6f, 0.6f, 0f));
                    Teleport(_companionCtrl, new Vector3(24f, 0.1f, 2.5f)); }
                    _player.SetTestInput(Vector2.zero);
                    if (_plate.KidsOnPlate == 1 && _plate.PressAmount > 0.1f &&
                        _plate.PressAmount < 0.6f) _sawSolo = true;
                    if (t > 3f) { Lines.Add($"solo kids={_plate.KidsOnPlate} press={_plate.PressAmount:F2}"); Next(4); }
                    break;
                case 4: // both on plate: full press, gate sinks
                    if (t < 0.1f) Teleport(_companionCtrl, new Vector3(28.5f, 0.6f, 0.4f));
                    _ai.enabled = false;
                    _companionCtrl.SetTestInput(Vector2.zero);
                    if (_plate.FullyPressed && _plate.PressAmount > 0.85f) _sawBoth = true;
                    if (t > 3.5f)
                    {
                        Lines.Add($"both kids={_plate.KidsOnPlate} press={_plate.PressAmount:F2} playerPos={_player.transform.position} compPos={_companionCtrl.transform.position}");
                        Lines.Add($"handHold={_sawHandHold} crouchCopy={_sawCrouchCopy} soloInsufficient={_sawSolo} bothFull={_sawBoth} frames={_frame}");
                        Lines.Add(_sawHandHold && _sawCrouchCopy && _sawSolo && _sawBoth
                            ? "ITER4 PASS" : "ITER4 PARTIAL");
                        File.WriteAllLines(Path.GetFullPath(Path.Combine(
                            Application.dataPath, "..",
                            "Assets_Raw/Core/_previews/iter4_result.txt")), Lines);
                        SessionState.SetBool(Key, false);
                        EditorApplication.isPlaying = false;
                        EditorApplication.Exit(0);
                    }
                    break;
            }
        }
    }
}
