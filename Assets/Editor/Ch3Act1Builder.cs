using System.Collections.Generic;
using System.IO;
using Spiral.CameraRig;
using Spiral.Core;
using Spiral.Coop;
using Spiral.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

namespace Spiral.Editor
{
    /// <summary>Chapter 3 Act 1 — Floating Carnevale: Arrival (8 rooms).
    /// Ringmaster + dummy, audience children who cannot leave seats.
    /// itch LowPolyCarnival (reodesuxz, free commercial) + Mixamo
    /// Whiteclown + Sketchfab core. Crowd stealth, spotlight, winch,
    /// mirror-shard floor intros. 2 puzzles, 1 stealth, 1 secret.</summary>
    public static class Ch3Act1Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch3_Act1.unity";
        private static Material _kk, _psx, _psxDark, _stone, _glass, _dark, _chalk, _spiral, _water;
        private static PhysicsMaterial _physStone, _physWood;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch3 Act1 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch3_Act1_Carnevale").transform;
            string[] names = { "Carnevale Gate", "Audience Rows", "Spotlight Stage",
                "Winch Trap", "Mirror-Shard Floor", "Carousel Crowd",
                "Hanging Dummy Rope", "Mirror Maze Exit" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch3_act1_r{i + 1}"; zone.displayName = names[i];
                zone.chapter = 3; zone.act = 1;
                Shell(room.transform, cx, i);
                switch (i)
                {
                    case 0: Room1(room.transform, cx); break;
                    case 1: Room2(room.transform, cx); break;
                    case 2: Room3(room.transform, cx); break;
                    case 3: Room4(room.transform, cx); break;
                    case 4: Room5(room.transform, cx); break;
                    case 5: Room6(room.transform, cx); break;
                    case 6: Room7(room.transform, cx); break;
                    case 7: Room8(room.transform, cx); break;
                }
                PracticalLight(room.transform, new Vector3(cx - 6f, 2.8f, 2.8f), new Color(1f, 0.62f, 0.38f), 24f);
                PracticalLight(room.transform, new Vector3(cx + 7f, 2.4f, -2.6f), new Color(0.75f, 0.55f, 0.9f), 14f);
            }
            RailAndCamera(); Checkpoints(); Mood(); PlacePlayers(); AddToBuildSettings();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch3_act1_audit.txt")), report.ToTable());
            Debug.Log("[Ch3Act1] BUILD DONE\n" + report.ToTable());
        }

        private static void StripEnvironment()
        {
            string[] keep = { "Archer", "Tinkerer", "Main Camera", "MoodVolume",
                "CheckpointSystem", "Directional", "ArrowTemplate", "Global Volume", "Volume" };
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
            {
                bool k = false;
                foreach (var n in keep) if (go.name.StartsWith(n)) k = true;
                if (!k) Object.DestroyImmediate(go);
            }
            // Clear old checkpoints list (rebuilt below).
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys != null) sys.checkpoints.Clear();
        }

        private static Material Mat(string name, string tex, Color tint, bool transparent = false)
        {
            Directory.CreateDirectory("Assets/Materials/Ch3");
            string path = $"Assets/Materials/Ch3/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (tex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
                m.SetTexture("_BaseMap", t);
            }
            else m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", transparent ? 0.85f : 0.22f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.renderQueue = 3000;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void MakeMaterials()
        {
            _kk = Mat("Car_Wood", "Assets/Textures/Ch2/Wall.png", new Color(0.55f, 0.44f, 0.34f));
            _psx = Mat("Car_Canvas", null, new Color(0.42f, 0.34f, 0.30f));
            _psxDark = Mat("Car_DarkWood", "Assets/Textures/Ch2/Concrete.png", new Color(0.36f, 0.30f, 0.26f));
            _stone = Mat("Car_Night", null, new Color(0.10f, 0.10f, 0.14f));
            _glass = Mat("Shard_Glass", null, new Color(0.65f, 0.85f, 0.90f, 0.35f), true);
            _dark = Mat("Silhouette", null, new Color(0.05f, 0.05f, 0.07f));
            _chalk = Mat("Chalk_Handprint", "Assets/Textures/Ch1/chalk_handprint.png", new Color(1.6f, 1.6f, 1.45f, 0.98f), true);
            _spiral = Mat("Chalk_Spiral", "Assets/Textures/Ch1/chalk_spiral.png", new Color(1f, 1f, 1f, 0.18f), true);
            _water = Mat("Flood_Water", "Assets/Textures/Ch1/TEX_Water_01.png", new Color(0.3f, 0.5f, 0.55f, 0.5f), true);
            _physStone = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/PhysicsMaterials/Stone.physicMaterial");
            _physWood = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/PhysicsMaterials/Wood.physicMaterial");
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Place itch/core model normalized to target height, grounded.</summary>
        private static GameObject Place(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, Material mat = null, bool collide = true)
        {
            string path = model.StartsWith("CORE_") || model.StartsWith("MIXAMO_")
                ? (model.StartsWith("CORE_") ? "Assets/Models/Core/" : "Assets/Models/Mixamo/") + model + ".fbx"
                : model.StartsWith("CAR_") ? "Assets/Models/Itch/Ch3/" + model + ".fbx"
                : model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch3Act1] missing " + path); return null; }
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one;
            var b = BoundsOf(go);
            float s = height / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (mat != null) r.sharedMaterial = mat;
                else if (model.StartsWith("CAR_")) r.sharedMaterials = Muted(r.sharedMaterials);
            }
            if (collide)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh; mc.convex = false;
                    if (_physStone != null) mc.sharedMaterial = _physStone;
                }
            return go;
        }

        private static readonly Dictionary<string, Material> _muted = new Dictionary<string, Material>();
        private static Material[] Muted(Material[] src)
        {
            var outM = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i] == null) { outM[i] = null; continue; }
                string key = src[i].name;
                if (!_muted.TryGetValue(key, out var m))
                {
                    Directory.CreateDirectory("Assets/Materials/Ch3");
                    string path = $"Assets/Materials/Ch3/Muted_{key}.mat";
                    m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null)
                    {
                        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Muted_" + key };
                        AssetDatabase.CreateAsset(m, path);
                    }
                    Color c = src[i].HasProperty("_BaseColor") ? src[i].GetColor("_BaseColor") : Color.white;
                    float g = c.r * 0.35f + c.g * 0.45f + c.b * 0.2f;
                    Color muted = Color.Lerp(c, new Color(g, g, g), 0.55f) * 0.62f;
                    muted.a = c.a;
                    m.SetColor("_BaseColor", muted);
                    m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.18f);
                    EditorUtility.SetDirty(m);
                    _muted[key] = m;
                }
                outM[i] = m;
            }
            return outM;
        }

        private static void Handprint(Transform parent, Vector3 pos, float rotY, bool wall = false)
        {
            var go = Place(parent, "KK_plaque_candles", "ChalkHandprint", pos, rotY, 1.35f, _chalk, false);
            if (go == null) return;
            if (!wall) go.transform.rotation = Quaternion.Euler(90f, rotY, 0f);
            go.transform.position = pos + Vector3.up * (wall ? 0f : 0.03f);
        }

        private static void PracticalLight(Transform parent, Vector3 pos, Color color, float intensity)
        {
            var go = new GameObject("PracticalLight");
            go.transform.SetParent(parent); go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = 11f;
            l.shadows = LightShadows.None;
        }

        private static void Shell(Transform room, float cx, int idx)
        {
            for (int x = -30; x <= 30; x += 3)
            {
                Place(room, "IND_Palet_single", "Floor", new Vector3(cx + x, -0.58f, 0f), 0f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorN", new Vector3(cx + x, -0.58f, 3.4f), 90f, 0.62f, _psxDark);
                Place(room, "IND_Palet_single", "FloorS", new Vector3(cx + x, -0.58f, -3.4f), 270f, 0.62f, _psxDark);
                Place(room, "IND_Palet_single", "FloorM1", new Vector3(cx + x, -0.58f, 1.7f), 45f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorM2", new Vector3(cx + x, -0.58f, -1.7f), 135f, 0.62f, _kk);
            }
            // Floating carnevale: tent canvas walls N/S, fences, string lights.
            for (int x = -27; x <= 27; x += 6)
            {
                Place(room, "CAR_big_top_tent", "NorthTent", new Vector3(cx + x, 0f, 8.8f), (idx * 40 + x) % 360, 7.5f, null);
                Place(room, "CAR_big_top_tent", "SouthTent", new Vector3(cx + x + 3, 0f, -10.8f), (idx * 70 + x) % 360, 7.5f, null);
                Place(room, "CAR_iron_fence", "FenceN", new Vector3(cx + x, 0f, 4.6f), 90f, 1.5f, null);
                Place(room, "CAR_iron_fence", "FenceS", new Vector3(cx + x, 0f, -4.6f), 90f, 1.5f, null);
            }
            Place(room, "CAR_carnival_sign_arch", "EntryArch", new Vector3(cx - 29f, 0f, 0f), 90f, 4.6f, null);
            Place(room, "CAR_carnival_sign_arch", "ExitArch", new Vector3(cx + 29f, 0f, 0f), 90f, 4.6f, null);
            for (int x = -24; x <= 24; x += 8)
            {
                Place(room, "CAR_string_lights_pole", "StringLightsN", new Vector3(cx + x, 0f, 3.9f), 90f, 3.4f, null, false);
                Place(room, "CAR_string_lights_pole", "StringLightsS", new Vector3(cx + x + 4, 0f, -3.9f), 90f, 3.4f, null, false);
                Place(room, "CAR_skull_pumpkin_lantern", "SkullLantern", new Vector3(cx + x + 2, 0f, -3.5f), x, 0.55f, null);
            }
            Handprint(room, new Vector3(cx - 9f, 0f, 0.8f), 90f);
            Handprint(room, new Vector3(cx + 2f, 0f, -0.6f), 90f);
            Dress(room, cx, idx);
        }

        private static void Dress(Transform room, float cx, int idx)
        {
            string[] props = { "CAR_popcorn_cart", "CAR_ring_toss_stall", "CAR_duck_shooting_gallery", "CAR_clown_juggling_pins", "CAR_balloon_bunch", "CAR_trash_bin_and_bench", "CAR_cotton_candy_stand", "CAR_bumper_car", "CAR_circus_cannon", "CAR_strength_tester" };
            var rng = new System.Random(3100 + idx * 41);
            for (int x = -26; x <= 26; x += 5)
            {
                if (x >= -4 && x <= 8) continue;
                Place(room, props[rng.Next(props.Length)], "DressN",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, 3.55f), 180f + rng.Next(40) - 20, 1.4f + (float)rng.NextDouble() * 1.2f, null);
                if (x >= -11 && x <= 8) continue;
                Place(room, props[rng.Next(props.Length)], "DressS",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, -3.9f), rng.Next(40) - 20, 1.4f + (float)rng.NextDouble() * 1.2f, null);
            }
        }

        private static void GlassCase(Transform room, Vector3 pos, float rotY)
        {
            var g = new GameObject("GlassCase"); g.transform.SetParent(room); g.transform.position = pos;
            Place(g.transform, "PSX_Door_Frame_01", "CaseBack", pos + new Vector3(0, 0, 0.35f), rotY, 2.1f, _kk);
            var child = Place(g.transform, "CORE_Char_PlushAlt", "CasedChild", pos + new Vector3(0, 0.25f, -0.08f), rotY + 180f, 0.72f, _dark, false);
            if (child != null) { var a = child.GetComponentInChildren<Animator>(); if (a != null) a.enabled = false; }
            Place(g.transform, "PSX_Door_Frame_01", "CaseGlass", pos + new Vector3(0, 0.05f, -0.34f), rotY, 2.0f, _glass, false);
            Place(g.transform, "KK_pillar", "CasePillarL", pos + new Vector3(-0.55f, 0, -0.3f), 0f, 2.1f, _kk);
            Place(g.transform, "KK_pillar", "CasePillarR", pos + new Vector3(0.55f, 0, -0.3f), 0f, 2.1f, _kk);
        }

        private static void Puzzle(Transform r, string id, int steps, float mins)
        {
            var go = new GameObject("Puzzle_" + id); go.transform.SetParent(r);
            var pc = go.AddComponent<CoopPuzzleController>();
            pc.puzzleId = id; pc.steps = steps; pc.estimatedMinutes = mins;
        }

        private static void Secret(Transform r, Vector3 pos, string id)
        {
            var statue = Place(r, "CORE_Collectible_SpiralStatue", "SpiralStatue_" + id, pos + Vector3.up * 0.55f, 40f, 0.55f, null, false);
            Place(r, "PSX_Block", "SecretPlinth", pos, 0f, 0.55f, _psxDark);
            if (statue != null)
            {
                var sec = statue.AddComponent<SecretCollectible>();
                sec.secretId = id;
                var trig = statue.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.9f;
            }
        }


        private static GameObject Ringmaster(Transform r, Vector3 pos, string name, bool patrol)
        {
            var o = Place(r, "MIXAMO_Whiteclown_N_Hallin", name, pos, 180f, 3.1f, _psx, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
                if (patrol)
                {
                    var p = o.AddComponent<DollPatrol>();
                    p.pointA = pos + new Vector3(-13f, 0, 0); p.pointB = pos + new Vector3(13f, 0, 0);
                    p.speed = 0.45f; p.pauseSeconds = 2.8f;
                }
            }
            return o;
        }

        private static void AudienceRow(Transform r, float cx, float z, int count, float spacing)
        {
            for (int i = 0; i < count; i++)
            {
                float x = cx - (count - 1) * spacing / 2f + i * spacing;
                Place(r, "CAR_trash_bin_and_bench", "AudienceBench", new Vector3(x, 0, z), 0f, 0.85f, null);
                var child = Place(r, "CORE_Char_PlushAlt", "SeatedChild", new Vector3(x, 0.55f, z - 0.12f), 180f, 0.75f, _dark, false);
                if (child != null) { var a = child.GetComponentInChildren<Animator>(); if (a != null) a.enabled = false; }
            }
        }

        private static void Room1(Transform r, float cx) // gate arrival, ringmaster+dummy tableau
        {
            Place(r, "CAR_ticket_booth", "TicketBooth", new Vector3(cx - 13f, 0, 3.4f), 180f, 2.9f, null);
            Place(r, "CAR_ferris_wheel", "FerrisWheel", new Vector3(cx + 18f, 0, 9.5f), 0f, 11f, null, false);
            Place(r, "CAR_evil_clown_statue", "Dummy", new Vector3(cx + 10f, 0.9f, 3.2f), 180f, 2.4f, null);
            Place(r, "IND_Palet_stack", "DummyStage", new Vector3(cx + 10f, 0, 3.2f), 0f, 0.9f, _kk);
            Ringmaster(r, new Vector3(cx + 14f, 0.9f, 3.2f), "Ringmaster", false);
            Place(r, "IND_Palet_stack", "RingmasterStage", new Vector3(cx + 14f, 0, 3.2f), 0f, 0.9f, _kk);
            AudienceRow(r, cx + 2f, -3.1f, 5, 2.6f);
            Place(r, "CORE_Prop_Lantern", "GateLantern", new Vector3(cx - 5f, 0, -2.7f), 0f, 0.5f, null);
            PracticalLight(r, new Vector3(cx + 12f, 4.2f, 3.2f), new Color(1f, 0.75f, 0.45f), 20f);
        }

        private static void Room2(Transform r, float cx) // crowd stealth intro
        {
            AudienceRow(r, cx, 2.9f, 7, 3.4f);
            AudienceRow(r, cx, -3.1f, 7, 3.4f);
            AudienceRow(r, cx, 1.55f, 5, 4.2f);
            Ringmaster(r, new Vector3(cx, 0, 3.6f), "Ringmaster_Patrol", true);
            Place(r, "CAR_evil_clown_statue", "DummyWatcher", new Vector3(cx - 18f, 0, -3.4f), 20f, 2.3f, null);
            Place(r, "CAR_evil_clown_statue", "DummyWatcher2", new Vector3(cx + 18f, 0, 3.4f), 200f, 2.3f, null);
            var arena = new GameObject("Stealth_AudienceRows"); arena.transform.SetParent(r);
            var sa = arena.AddComponent<StealthArenaZone>();
            sa.arenaId = "ch3_audience_rows"; sa.estimatedMinutes = 4f;
        }

        private static void Room3(Transform r, float cx) // spotlight stage intro
        {
            Place(r, "CAR_carousel", "StageCarousel", new Vector3(cx + 16f, 0, 5.2f), 0f, 5.2f, null, false);
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "CAR_popcorn_cart", "SpotCover", new Vector3(cx + x, 0, 2.2f), 180f, 2.0f, null);
                Place(r, "CAR_ring_toss_stall", "SpotCoverS", new Vector3(cx + x + 4, 0, -2.6f), 0f, 2.0f, null);
            }
            var sweepGo = new GameObject("SpotlightSweep"); sweepGo.transform.SetParent(r);
            sweepGo.transform.position = new Vector3(cx, 0f, 0f);
            var beamGo = new GameObject("SpotBeam"); beamGo.transform.SetParent(r);
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot; beam.color = new Color(1f, 0.88f, 0.65f);
            beam.intensity = 90f; beam.range = 16f; beam.spotAngle = 34f; beam.shadows = LightShadows.None;
            var sweep = sweepGo.AddComponent<SpotlightSweep>();
            sweep.beam = beam; sweep.sweepWidth = 30f; sweep.speed = 0.32f; sweep.beamRadius = 2.4f;
            Ringmaster(r, new Vector3(cx - 20f, 0.9f, 3.4f), "Ringmaster_Stage", false);
            Place(r, "IND_Palet_stack", "StageBox", new Vector3(cx - 20f, 0, 3.4f), 0f, 0.9f, _kk);
        }

        private static void Room4(Transform r, float cx) // winch trap puzzle 1
        {
            var winch = Place(r, "CORE_Prop_Valve", "WinchWheel", new Vector3(cx - 10f, 0.4f, 3.6f), 180f, 1.1f, null);
            var gate = Place(r, "CAR_iron_fence", "WinchGate", new Vector3(cx + 12f, 0, 0f), 90f, 2.6f, null);
            if (gate != null) gate.transform.localScale = new Vector3(gate.transform.localScale.x * 3.2f, gate.transform.localScale.y, gate.transform.localScale.z);
            if (winch != null && gate != null)
            {
                var v = winch.AddComponent<ValveInteractable>();
                v.wheel = winch.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.6f); v.turnDegrees = 720f;
            }
            Place(r, "PSX_Chain", "WinchChain", new Vector3(cx + 12f, 3.0f, 0f), 0f, 1.6f, _psxDark, false);
            Place(r, "CAR_strength_tester", "StrengthTester", new Vector3(cx - 16f, 0, -3.4f), 0f, 3.4f, null);
            Place(r, "CAR_circus_cannon", "Cannon", new Vector3(cx + 2f, 0, -3.5f), 90f, 1.5f, null);
            AudienceRow(r, cx - 2f, 3.2f, 4, 3.0f);
            Puzzle(r, "ch3_winch_trap", 3, 3f);
        }

        private static void Room5(Transform r, float cx) // mirror-shard floor intro
        {
            for (int x = -20; x <= 20; x += 4)
            {
                var shard = Place(r, "CAR_mirror_maze_front", "MirrorShard", new Vector3(cx + x, -2.55f, (x % 8 == 0) ? 1.1f : -1.1f), x * 7, 3.0f, _glass, false);
                if (shard != null) shard.transform.rotation = Quaternion.Euler(88f, x * 7, 0f);
                Place(r, "CAR_evil_clown_statue", "ShardDummy", new Vector3(cx + x + 2, 0, 3.5f), 180f, 2.2f, null);
            }
            var zone = new GameObject("ShardFloorZone"); zone.transform.SetParent(r);
            zone.transform.position = new Vector3(cx, 1f, 0f);
            var col = zone.AddComponent<BoxCollider>(); col.isTrigger = true;
            col.size = new Vector3(44f, 2.4f, 5.5f);
            zone.AddComponent<ShardFloor>();
            Place(r, "CAR_mirror_maze_front", "MirrorWallN", new Vector3(cx, 0, 4.4f), 180f, 3.6f, null);
            Place(r, "CAR_mirror_maze_front", "MirrorWallS", new Vector3(cx, 0, -4.4f), 0f, 3.6f, null);
        }

        private static void Room6(Transform r, float cx) // carousel crowd
        {
            Place(r, "CAR_carousel", "Carousel", new Vector3(cx, 0, 4.6f), 0f, 5.6f, null);
            Place(r, "CAR_swing_chair_ride", "SwingRide", new Vector3(cx - 19f, 0, -5.4f), 0f, 5.4f, null, false);
            AudienceRow(r, cx, -3.0f, 6, 3.6f);
            for (int x = -15; x <= 15; x += 10)
                Place(r, "CAR_evil_clown_statue", "CarouselDummy", new Vector3(cx + x, 0, 2.6f), 180f, 2.3f, null);
            Ringmaster(r, new Vector3(cx + 18f, 0, 3.2f), "Ringmaster_Carousel", true);
        }

        private static void Room7(Transform r, float cx) // hanging dummy bow-rope puzzle 2
        {
            Place(r, "CAR_carnival_sign_arch", "RopeArch", new Vector3(cx - 2f, 0, 2.8f), 90f, 4.4f, null);
            var crate = Place(r, "CORE_Prop_Crate", "HangingCrate_Ch3", new Vector3(cx - 2f, 2.3f, 0f), 15f, 0.65f, null);
            var ropeGo = new GameObject("RopeTarget_Ch3"); ropeGo.transform.SetParent(r);
            ropeGo.transform.position = new Vector3(cx - 2f, 3.1f, 0f);
            var trig = ropeGo.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.7f, 1.5f, 0.7f);
            var chain = Place(r, "PSX_Chain", "RopeChain", new Vector3(cx - 2f, 3.2f, 0f), 0f, 1.2f, _psxDark, false);
            if (crate != null)
            {
                var rb = crate.AddComponent<Rigidbody>(); rb.mass = 8f; rb.isKinematic = true;
                var rope = ropeGo.AddComponent<RopeTarget>();
                rope.heldProp = rb; rope.ropeVisual = chain;
            }
            Place(r, "CAR_duck_shooting_gallery", "ShootingGallery", new Vector3(cx - 17f, 0, 3.5f), 180f, 2.6f, null);
            AudienceRow(r, cx + 8f, -3.1f, 4, 3.0f);
            Puzzle(r, "ch3_hanging_dummy_rope", 2, 2.5f);
        }

        private static void Room8(Transform r, float cx) // mirror maze exit + secret
        {
            Place(r, "CAR_mirror_maze_front", "MazeFrontL", new Vector3(cx + 8f, 0, 3.8f), 180f, 3.8f, null);
            Place(r, "CAR_mirror_maze_front", "MazeFrontR", new Vector3(cx + 8f, 0, -3.8f), 0f, 3.8f, null);
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorExit_Ch3", new Vector3(cx + 16f, 0, 0f), -90f, 3.0f, null);
            if (mirror != null) { mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f); mirror.transform.position = new Vector3(cx + 16f, 1.5f, 0f); }
            PracticalLight(r, new Vector3(cx + 15f, 1.8f, 0f), new Color(0.65f, 0.9f, 1f), 22f);
            Secret(r, new Vector3(cx - 18f, 0, -3.4f), "ch3_act1_spiral_statue");
            Handprint(r, new Vector3(cx + 13.5f, 0f, 0.18f), 90f);
            Ringmaster(r, new Vector3(cx - 6f, 0, 3.3f), "Ringmaster_Exit", false);
            Place(r, "CAR_evil_clown_statue", "DummyExit", new Vector3(cx - 9f, 0, 3.3f), 180f, 2.4f, null);
            AudienceRow(r, cx - 2f, -3.1f, 5, 2.8f);
        }


        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch3Act1");
            railGo.transform.SetParent(_root);
            var spline = railGo.AddComponent<SplineContainer>();
            var s = spline.Spline; s.Clear();
            for (int i = 0; i <= 8; i++)
                s.Add(new BezierKnot(new Vector3(-14f + i * 70f, 1.0f + (i % 3) * 0.35f, 0f)));
            var camGo = GameObject.Find("Main Camera");
            var archer = GameObject.Find("Archer"); var tink = GameObject.Find("Tinkerer");
            if (camGo != null)
            {
                var dio = camGo.GetComponent<SplineDioramaCamera>();
                if (dio == null) dio = camGo.AddComponent<SplineDioramaCamera>();
                dio.rail = spline;
                dio.targets = new[] { archer != null ? archer.transform : null, tink != null ? tink.transform : null };
                dio.baseDistance = 6.2f; dio.minDistance = 4.8f; dio.maxDistance = 8f;
                dio.offsetDirection = new Vector3(0f, 0.24f, -1f);
                dio.interiorMaxAbsZ = 3.0f; dio.interiorMaxY = 2.6f;
                var cam = camGo.GetComponent<Camera>();
                if (cam != null) { cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.03f, 0.03f, 0.07f); }
            }
        }

        private static void Checkpoints()
        {
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys == null) { var go = new GameObject("CheckpointSystem"); sys = go.AddComponent<CheckpointSystem>(); }
            sys.checkpoints.Clear();
            foreach (int i in new[] { 0, 2, 4, 6, 7 })
            {
                string id = $"ch3_act1_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 56f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint { id = id, point = go.transform, chapter = 3, act = 1 });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.11f);
            RenderSettings.fogDensity = 0.0065f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.40f, 0.36f, 0.40f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.72f, 0.68f, 0.80f); l.intensity = 0.75f; }
        }

        private static void PlacePlayers()
        {
            var archer = GameObject.Find("Archer"); var tink = GameObject.Find("Tinkerer");
            if (archer != null) { archer.transform.position = new Vector3(-10f, 0.05f, 0.3f); archer.transform.rotation = Quaternion.Euler(0, 90, 0); }
            if (tink != null) { tink.transform.position = new Vector3(-11f, 0.05f, -0.5f); tink.transform.rotation = Quaternion.Euler(0, 90, 0); }
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        [MenuItem("SPIRAL/Ch3 Act1 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/ch3_act1"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var dio = camGo.GetComponent<SplineDioramaCamera>();
            if (dio != null) dio.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                camGo.transform.position = new Vector3(cx - 5.5f, 2.5f, -3.7f);
                camGo.transform.LookAt(new Vector3(cx + 3f, 0.9f, 1.6f));
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Ch3_Act1_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch3Act1] captured 8 room screenshots -> " + dir);
        }
    }
}
