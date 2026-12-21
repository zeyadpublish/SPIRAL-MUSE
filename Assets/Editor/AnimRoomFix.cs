using System.Collections.Generic;
using System.IO;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Zeyad fix 2026-12-21: walk loop snap (clips made in-place
    /// in Blender) + room dressing / kill flat green. Dresses Ch1 Act1
    /// rooms densely with owned Sketchfab/itch props, desaturated
    /// stone/bone/ash palette, warm practicals, cold fog only in air.
    /// Records close-up locomotion loop proof with measurements.</summary>
    [InitializeOnLoad]
    public static class AnimRoomFix
    {
        private const string ScenePath = "Assets/Scenes/Ch1_Act1.unity";
        private static Material _kk, _psx, _dark;

        static AnimRoomFix() => EditorApplication.update += Tick;

        [MenuItem("SPIRAL/AnimRoomFix Dress+Capture")]
        public static void Dress()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Recolor();
            var old = GameObject.Find("DressingFix");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("DressingFix").transform;
            _kk = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Ch1/KayKit_Teal.mat");
            _psx = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Ch1/PSX_Dungeon_Teal.mat");
            _dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Ch1/PSX_Dungeon_Dark.mat");
            for (int i = 0; i < 8; i++) DressRoom(root, i * 28f, i);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Capture();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/anim_room_fix_audit.txt")), report.ToTable());
            Debug.Log("[AnimRoomFix] DRESS DONE\n" + report.ToTable());
        }

        private static void Recolor()
        {
            void Tint(string name, Color c)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Ch1/{name}.mat");
                if (m != null) { m.SetColor("_BaseColor", c); if (!name.Contains("Glass") && !name.Contains("Water")) m.SetFloat("_Smoothness", 0.06f); EditorUtility.SetDirty(m); }
            }
            Tint("KayKit_Teal", new Color(0.80f, 0.78f, 0.74f));
            Tint("PSX_Dungeon_Teal", new Color(0.84f, 0.82f, 0.78f));
            Tint("PSX_Dungeon_Dark", new Color(0.42f, 0.41f, 0.40f));
            Tint("Necropolis_Stone", new Color(0.13f, 0.125f, 0.12f));
            Tint("Case_Glass", new Color(0.78f, 0.86f, 0.87f, 0.18f));
            Tint("Flood_Water", new Color(0.16f, 0.22f, 0.25f, 0.55f));
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                { l.color = new Color(0.78f, 0.80f, 0.84f); l.intensity = 0.55f; }
                else if (l.color.g > 0.9f && l.color.r < 0.7f && l.color.b < 0.4f)
                { l.color = new Color(1f, 0.62f, 0.32f); l.intensity = 22f; } // acid green -> warm amber
                else if (l.color.b > 0.9f && l.color.r < 0.75f)
                { l.color = new Color(0.78f, 0.84f, 0.92f); l.intensity = Mathf.Min(l.intensity, 8f); }
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.075f, 0.085f);
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.27f, 0.28f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.15f;
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = new Color(0.015f, 0.02f, 0.025f);
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static GameObject Place(Transform parent, string model, Vector3 pos,
            float rotY, float height, Material mat, bool collide = true)
        {
            string path = model.StartsWith("CORE_")
                ? "Assets/Models/Core/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[AnimRoomFix] missing " + path); return null; }
            var go = Object.Instantiate(prefab, parent);
            go.name = "Dress_" + model;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var b = BoundsOf(go);
            float s = height / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            if (collide)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh; mc.convex = false;
                }
            return go;
        }

        private static void DressRoom(Transform root, float cx, int idx)
        {
            var room = new GameObject($"DressRoom{idx + 1}").transform;
            room.SetParent(root);
            // Dense edge dressing: coffins, statues/shrines, candles, bones,
            // barrels, chests, debris, skull posts along both walls.
            (string, float)[] edge =
            {
                ("KK_coffin_decorated", 0.85f), ("KK_candle_triple", 0.55f),
                ("KK_gravestone", 1.25f), ("PSX_Barrel", 1.0f),
                ("KK_bone_B", 0.45f), ("KK_shrine_candles", 1.5f),
                ("PSX_Chest", 0.8f), ("KK_post_skull", 1.9f),
                ("PSX_Debris", 0.65f), ("KK_skull_candle", 0.7f),
                ("KK_coffin", 0.75f), ("PSX_Box", 0.8f),
                ("KK_plaque_candles", 1.1f), ("KK_ribcage", 1.4f),
            };
            int k = idx * 3;
            for (float x = -11f; x <= 11f; x += 2.2f, k++)
            {
                var (m1, h1) = edge[k % edge.Length];
                var (m2, h2) = edge[(k + 7) % edge.Length];
                float j = Mathf.Sin((cx + x) * 1.7f) * 0.25f;
                Place(room, m1, new Vector3(cx + x + j, 0f, 3.95f), 180f + j * 40f, h1, k % 3 == 0 ? _psx : _kk);
                Place(room, m2, new Vector3(cx + x - j, 0f, -3.95f), j * 40f, h2, k % 3 == 1 ? _psx : _kk);
            }
            // Mid-edge smaller clutter (keeps centre lane clear).
            (string, float)[] mid =
            {
                ("PSX_Candle_01", 0.4f), ("KK_bone_A", 0.4f),
                ("CORE_Prop_Bottle", 0.32f), ("KK_candle_triple", 0.5f),
                ("PSX_Debris", 0.5f), ("KK_skull_candle", 0.6f),
            };
            for (float x = -9f; x <= 9f; x += 3.6f, k++)
            {
                var (m, h) = mid[k % mid.Length];
                Place(room, m, new Vector3(cx + x, 0f, (k % 2 == 0) ? 2.45f : -2.45f),
                    k * 37f % 360f, h, m.StartsWith("CORE_") ? null : _kk, false);
            }
            // Hanging chains + lanterns, wall trim, floor dirt variation.
            for (float x = -10.5f; x <= 10.5f; x += 7f)
            {
                var ch = Place(room, "PSX_Chain", new Vector3(cx + x, 2.5f, 2.9f), 0f, 1.5f, _dark, false);
                if (ch != null) ch.transform.position += Vector3.up * 1.2f;
                var ln = Place(room, "KK_lantern_hanging", new Vector3(cx + x + 3.5f, 2.3f, -2.9f), 0f, 0.65f, _kk, false);
                if (ln != null) ln.transform.position += Vector3.up * 0.9f;
                Place(room, "KK_floor_dirt", new Vector3(cx + x + 1.5f, 0.015f, (x > 0 ? -1.9f : 1.9f)), x * 13f, 0.08f, _dark, false);
            }
            for (float x = -12f; x <= 12f; x += 4f)
            {
                var trim = Place(room, "PSX_Wall_Border_01", new Vector3(cx + x, 2.85f, 4.32f), 180f, 0.45f, _dark, false);
                if (trim != null) trim.transform.position = new Vector3(cx + x, 2.85f, 4.32f);
            }
            // Warm candle glow pools.
            foreach (float lx in new[] { -7f, 0f, 7f })
            {
                var go = new GameObject("CandleGlow");
                go.transform.SetParent(room);
                go.transform.position = new Vector3(cx + lx, 1.1f, (lx == 0f ? -3.4f : 3.4f));
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.58f, 0.28f);
                l.intensity = 7f; l.range = 6.5f; l.shadows = LightShadows.None;
            }
        }

        private static void Capture()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch1_act1"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var dio = camGo.GetComponent<CameraRig.SplineDioramaCamera>();
            if (dio != null) dio.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                camGo.transform.position = new Vector3(cx - 5.5f, 2.5f, -3.7f);
                camGo.transform.LookAt(new Vector3(cx + 3f, 0.9f, 1.6f));
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Ch1_Act1_Room{i + 1}.png"), tex.EncodeToPNG());
                if (i == 0 || i == 2 || i == 5)
                    File.WriteAllBytes(Path.Combine(dir, $"after_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[AnimRoomFix] captured after screenshots");
        }

        // ---- Close-up locomotion loop proof recording ----
        private const string Key = "Spiral.AnimRoomFixRec";
        private const int W = 960, H = 540, Fps = 12;
        private const float Duration = 28f;
        private static bool _started; private static float _t0;
        private static int _lastFrame = -1, _nextIndex;
        private static string _dir;
        private static RenderTexture _rt; private static Texture2D _tex;
        private static Camera _cam; private static GameObject _archer;
        private static WeightedChildController _ctrl; private static Animator _anim;
        private static readonly List<string> _log = new List<string>();
        private static Vector3 _prevHipsRel; private static float _maxSnap, _maxHipsRel;
        private static Vector3 _prevFootL, _prevFootR; private static float _footSlideSum; private static int _footSamples;

        [MenuItem("SPIRAL/AnimRoomFix Record Loop")]
        public static void Record()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/anim_loop_frames"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".done", false);
            EditorApplication.isPlaying = true;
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
                _started = true; _t0 = Time.time; _nextIndex = 0; _log.Clear();
                _maxSnap = 0f; _maxHipsRel = 0f; _footSlideSum = 0f; _footSamples = 0;
                Time.captureFramerate = Fps;
                _archer = GameObject.Find("Archer"); _cam = Camera.main;
                var tink = GameObject.Find("Tinkerer");
                if (tink != null) tink.SetActive(false);
                _ctrl = _archer.GetComponent<WeightedChildController>();
                _anim = _archer.GetComponentInChildren<Animator>();
                var dio = _cam.GetComponent<CameraRig.SplineDioramaCamera>();
                if (dio != null) dio.enabled = false;
                _rt = new RenderTexture(W, H, 24);
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                Teleport(new Vector3(56f - 8f, 0.05f, 0f), 90f);
                _prevHipsRel = HipsRel();
                _log.Add($"animator applyRootMotion={_anim.applyRootMotion} speedParam start");
            }
            float t = Time.time - _t0;
            // walk east, run east, turn+walk west, sneak west, walk east
            if (t < 6f) _ctrl.SetTestInput(Vector2.right);
            else if (t < 11f) _ctrl.SetTestInput(Vector2.right, sprint: true);
            else if (t < 17f) _ctrl.SetTestInput(Vector2.left);
            else if (t < 23f) _ctrl.SetTestInput(Vector2.left, crouch: true);
            else _ctrl.SetTestInput(Vector2.right);
            Measure();
            // close side tracking camera
            var p = _archer.transform.position;
            _cam.transform.position = new Vector3(p.x + 0.4f, 1.15f, p.z - 3.1f);
            _cam.transform.LookAt(new Vector3(p.x, 0.55f, p.z));
            CaptureFrame(t);
            if (t >= Duration) Finish();
        }

        private static void Teleport(Vector3 pos, float rotY)
        {
            var cc = _archer.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _archer.transform.position = pos;
            _archer.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private static Vector3 HipsRel()
        {
            var hips = _anim.GetBoneTransform(HumanBodyBones.Hips);
            return hips != null ? hips.position - _archer.transform.position : Vector3.zero;
        }

        private static void Measure()
        {
            var rel = HipsRel();
            float snap = (rel - _prevHipsRel).magnitude;
            if (Time.time - _t0 > 1f) _maxSnap = Mathf.Max(_maxSnap, snap);
            _maxHipsRel = Mathf.Max(_maxHipsRel, new Vector2(rel.x, rel.z).magnitude);
            _prevHipsRel = rel;
            var fl = _anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            var fr = _anim.GetBoneTransform(HumanBodyBones.RightFoot);
            if (fl != null && fr != null && _ctrl.CurrentSpeed > 0.3f)
            {
                foreach (var (foot, prev) in new[] { (fl, _prevFootL), (fr, _prevFootR) })
                {
                    if (foot.position.y < 0.16f && prev != Vector3.zero)
                    {
                        float v = (foot.position - prev).magnitude * Fps;
                        _footSlideSum += v; _footSamples++;
                    }
                }
                _prevFootL = fl.position; _prevFootR = fr.position;
            }
        }

        private static void CaptureFrame(float t)
        {
            int idx = Mathf.FloorToInt(t * Fps);
            if (idx < _nextIndex) return;
            _nextIndex = idx + 1;
            _cam.targetTexture = _rt; _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); _tex.Apply();
            File.WriteAllBytes(Path.Combine(_dir, $"frame_{idx:D4}.jpg"), _tex.EncodeToJPG(85));
            _cam.targetTexture = null; RenderTexture.active = null;
        }

        private static void Finish()
        {
            float footAvg = _footSamples > 0 ? _footSlideSum / _footSamples : -1f;
            _log.Add($"frames={_nextIndex} duration={Duration}s fps={Fps}");
            _log.Add($"maxHipsSnapPerFrame={_maxSnap:F4}m (loop snap; was ~1.85m walk cycle drift)");
            _log.Add($"maxHipsHorizontalOffsetFromRoot={_maxHipsRel:F3}m");
            _log.Add($"plantedFootAvgWorldSpeed={footAvg:F3}m/s samples={_footSamples} (near 0 = no slide)");
            _log.Add($"endX={_archer.transform.position.x:F1} grounded={_ctrl.IsGrounded}");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/anim_loop_result.txt"));
            File.WriteAllLines(path, _log);
            Debug.Log("[AnimRoomFixRec] " + string.Join(" | ", _log));
            SessionState.SetBool(Key + ".done", true);
            _started = false;
            EditorApplication.isPlaying = false;
        }
    }
}
