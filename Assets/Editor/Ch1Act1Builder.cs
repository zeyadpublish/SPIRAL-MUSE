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
    /// <summary>Chapter 1 Act 1 — Sunken Necropolis: Arrival (8 rooms).
    /// Copies Testbed (players/camera/tools/AI/checkpoints), strips its
    /// environment, builds 8 enclosed rooms along +X from itch.io KayKit
    /// Halloween (CC0) + PSX Dungeon (CC BY) + Sketchfab core props.
    /// Rail >= 200 m. Cold teal mood, chalk handprints, glass cases.</summary>
    public static class Ch1Act1Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch1_Act1.unity";
        private static Material _kk, _psx, _psxDark, _stone, _glass, _dark, _chalk, _spiral, _water;
        private static PhysicsMaterial _physStone, _physWood;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch1 Act1 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch1_Act1_Necropolis").transform;

            string[] names = { "Flooded Street Entry", "Tomb Corridor", "Glass-Case Gallery",
                "Boost Ledge", "Bow Rope Puzzle", "Doll Stealth", "Valve Co-op", "Mirror Exit" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch1_act1_r{i + 1}"; zone.displayName = names[i];
                zone.chapter = 1; zone.act = 1;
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
                PracticalLight(room.transform, new Vector3(cx - 6f, 2.6f, 2.8f), new Color(1f, 0.62f, 0.32f), 22f);
                PracticalLight(room.transform, new Vector3(cx + 7f, 2.2f, -2.6f), new Color(1f, 0.72f, 0.42f), 18f);
            }
            RailAndCamera();
            Checkpoints();
            Mood();
            PlacePlayers();
            AddToBuildSettings();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch1_act1_audit.txt")), report.ToTable());
            Debug.Log("[Ch1Act1] BUILD DONE\n" + report.ToTable());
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
            Directory.CreateDirectory("Assets/Materials/Ch1");
            string path = $"Assets/Materials/Ch1/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (tex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
                if (t != null) m.SetTexture("_BaseMap", t);
            }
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
            _kk = Mat("KayKit_Teal", "Assets/Textures/Ch1/halloweenbits_texture.png", new Color(0.80f, 0.78f, 0.74f));
            _psx = Mat("PSX_Dungeon_Teal", "Assets/Textures/Ch1/Dungeon_Map.png", new Color(0.84f, 0.82f, 0.78f));
            _psxDark = Mat("PSX_Dungeon_Dark", "Assets/Textures/Ch1/TEX_Wall_03.png", new Color(0.56f, 0.55f, 0.53f));
            _stone = Mat("Necropolis_Stone", null, new Color(0.24f, 0.23f, 0.22f));
            _glass = Mat("Case_Glass", null, new Color(0.78f, 0.86f, 0.87f, 0.18f), true);
            _dark = Mat("Silhouette", null, new Color(0.05f, 0.07f, 0.08f));
            _chalk = Mat("Chalk_Handprint", "Assets/Textures/Ch1/chalk_handprint.png", new Color(1f, 1f, 1f, 0.92f), true);
            _spiral = Mat("Chalk_Spiral", "Assets/Textures/Ch1/chalk_spiral.png", new Color(1f, 1f, 1f, 0.18f), true);
            _water = Mat("Flood_Water", "Assets/Textures/Ch1/TEX_Water_01.png", new Color(0.28f, 0.36f, 0.39f, 0.5f), true);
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
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch1Act1] missing " + path); return null; }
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
                if (mat != null) r.sharedMaterial = mat;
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

        private static void Handprint(Transform parent, Vector3 pos, float rotY, bool wall = false)
        {
            var go = Place(parent, "KK_plaque_candles", "ChalkHandprint", pos, rotY, 0.42f, _chalk, false);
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
            // Floor: PSX tiles + dirt patches, flooded sheen strips.
            for (int x = -12; x <= 12; x += 6)
            {
                Place(room, "PSX_Floor_Tiles", "Floor", new Vector3(cx + x, -0.02f, 0f), 0f, 0.35f, _stone);
                Place(room, "PSX_Floor_Tiles", "FloorN", new Vector3(cx + x, -0.02f, 3.4f), 90f, 0.35f, _psxDark);
                Place(room, "PSX_Floor_Tiles", "FloorS", new Vector3(cx + x, -0.02f, -3.4f), 270f, 0.35f, _psxDark);
            }
            // North wall (varied), south wall (behind camera), end arches.
            string[] walls = { "PSX_Wall_01", "PSX_Windowed_Wall_01", "PSX_Wall_02", "PSX_Skull_Wall", "PSX_Wall_Ruin", "PSX_Wall_Decor_01" };
            for (int x = -12; x <= 12; x += 4)
            {
                Place(room, walls[(idx + (x + 12) / 4) % walls.Length], "NorthWall",
                    new Vector3(cx + x, 0f, 4.6f), 180f, 4.6f, (x / 4) % 2 == 0 ? _psx : _psxDark);
                Place(room, walls[(idx + 3 + (x + 12) / 4) % walls.Length], "SouthWall",
                    new Vector3(cx + x, 0f, -4.6f), 0f, 4.6f, _psxDark);
            }
            Place(room, "KK_arch_gate", "EntryArch", new Vector3(cx - 13.6f, 0f, 0f), 90f, 4.4f, _kk);
            Place(room, "KK_arch", "ExitArch", new Vector3(cx + 13.6f, 0f, 0f), 90f, 4.4f, _kk);
            Place(room, "PSX_Chandelier", "Chandelier", new Vector3(cx, 3.1f, 0f), 0f, 1.1f, _psx, false);
            Place(room, "KK_lantern_hanging", "HangLantern", new Vector3(cx - 6f, 2.2f, 2.8f), 0f, 0.7f, _kk, false);
            Place(room, "KK_candle_triple", "Candles", new Vector3(cx + 7f, 0f, -2.6f), 20f, 0.55f, _kk);
            Handprint(room, new Vector3(cx - 9f, 0f, 0.8f), 90f);
            Handprint(room, new Vector3(cx + 2f, 0f, -0.6f), 90f);
            Handprint(room, new Vector3(cx + 10f, 1.1f, 4.25f), 180f, true);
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

        private static void Room1(Transform r, float cx) // flooded street entry
        {
            for (int x = -10; x <= 10; x += 5)
                Place(r, "PSX_Floor_Tiles", "FloodWater", new Vector3(cx + x, 0.06f, (x % 10 == 0) ? 1.4f : -1.2f), 0f, 0.1f, _water, false);
            Place(r, "KK_tree_dead_large", "DeadTree", new Vector3(cx - 8f, 0, 3.2f), 30f, 5.2f, _kk);
            Place(r, "KK_fence_gate", "StreetGate", new Vector3(cx - 11f, 0, -2.5f), 90f, 2.4f, _kk);
            Place(r, "KK_bench_decorated", "Bench", new Vector3(cx + 4f, 0, 3.1f), 180f, 0.9f, _kk);
            Place(r, "KK_gravestone", "TiltedStone", new Vector3(cx + 8f, 0, 2.6f), -15f, 1.3f, _kk);
            Place(r, "CORE_Prop_Lantern", "StreetLantern", new Vector3(cx - 4f, 0, -2.8f), 0f, 0.5f, null);
            var spiral = Place(r, "KK_plaque", "ChalkSpiralSign", new Vector3(cx + 11.5f, 1.2f, 4.25f), 180f, 1.0f, _spiral, false);
        }

        private static void Room2(Transform r, float cx) // tomb corridor
        {
            for (int x = -9; x <= 9; x += 6)
            {
                Place(r, "KK_coffin", "Coffin", new Vector3(cx + x, 0, 3.3f), 180f + x, 0.75f, _kk);
                Place(r, "KK_grave_A", "Grave", new Vector3(cx + x + 3, 0, -3.3f), x, 1.4f, _kk);
            }
            Place(r, "KK_crypt", "Crypt", new Vector3(cx + 9f, 0, 2.18f), 180f, 3.0f, _kk);
            Place(r, "KK_ribcage", "Ribcage", new Vector3(cx - 2f, 0, -2.18f), 70f, 1.6f, _kk);
            Place(r, "PSX_Debris", "Debris", new Vector3(cx + 1f, 0, 1.8f), 40f, 0.7f, _psx);
            Place(r, "KK_bone_A", "Bones", new Vector3(cx - 6f, 0, 1.6f), 10f, 0.5f, _kk);
        }

        private static void Room3(Transform r, float cx) // glass-case gallery
        {
            for (int x = -9; x <= 9; x += 4) GlassCase(r, new Vector3(cx + x, 0, 3.55f), 180f);
            GlassCase(r, new Vector3(cx - 5f, 0, -3.55f), 0f);
            GlassCase(r, new Vector3(cx + 6f, 0, -3.55f), 0f);
            Place(r, "KK_shrine_candles", "Shrine", new Vector3(cx, 0, -3.2f), 0f, 1.8f, _kk);
            Place(r, "KK_plaque_candles", "Plaque", new Vector3(cx + 11f, 0, 3.4f), 180f, 1.2f, _kk);
        }

        private static void Room4(Transform r, float cx) // boost ledge
        {
            Place(r, "PSX_Block_Arch", "LedgeBase", new Vector3(cx + 3f, 0, 0f), 90f, 1.05f, _psx);
            Place(r, "PSX_Block", "LedgeTop", new Vector3(cx + 6.5f, 0, 0f), 0f, 1.05f, _psxDark);
            Place(r, "PSX_Stairs", "BrokenStairs", new Vector3(cx - 4f, 0, 2.8f), 180f, 1.6f, _psx);
            Place(r, "KK_pillar", "Pillar", new Vector3(cx - 8f, 0, -3f), 0f, 3.4f, _kk);
            Place(r, "PSX_Pillar_Collapsed_01", "FallenPillar", new Vector3(cx + 9f, 0, -2.6f), 80f, 1.0f, _psx);
            var puzzle = new GameObject("Puzzle_BoostLedge"); puzzle.transform.SetParent(r);
            puzzle.transform.position = new Vector3(cx + 3f, 0, 0);
            var pc = puzzle.AddComponent<CoopPuzzleController>();
            pc.puzzleId = "ch1_boost_ledge"; pc.steps = 2; pc.estimatedMinutes = 2f;
            var boostGo = new GameObject("BoostPoint"); boostGo.transform.SetParent(r);
            boostGo.transform.position = new Vector3(cx + 1.2f, 0, 0);
            var ledge = new GameObject("LedgeTarget"); ledge.transform.SetParent(r);
            ledge.transform.position = new Vector3(cx + 4.2f, 1.1f, 0);
            var tink = GameObject.Find("Tinkerer");
            var boost = boostGo.AddComponent<CoopBoost>();
            boost.ledgeTarget = ledge.transform;
            if (tink != null) boost.partner = tink.GetComponent<Player.WeightedChildController>();
            Handprint(r, new Vector3(cx + 4.2f, 1.15f, 0.18f), 90f);
        }

        private static void Room5(Transform r, float cx) // bow rope puzzle
        {
            Place(r, "PSX_Arch_Fence", "RopeArch", new Vector3(cx + 4f, 0, 0f), 90f, 3.6f, _psx);
            var crate = Place(r, "CORE_Prop_Crate", "HangingCrate_Ch1", new Vector3(cx + 4f, 2.0f, 0f), 15f, 0.65f, null);
            var ropeGo = new GameObject("RopeTarget_Ch1"); ropeGo.transform.SetParent(r);
            ropeGo.transform.position = new Vector3(cx + 4f, 2.85f, 0f);
            var trig = ropeGo.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.5f, 0.7f, 0.5f);
            var chain = Place(r, "PSX_Chain", "RopeChain", new Vector3(cx + 4f, 2.6f, 0f), 0f, 1.0f, _psx, false);
            if (crate != null)
            {
                var rb = crate.AddComponent<Rigidbody>(); rb.mass = 8f; rb.isKinematic = true;
                var rope = ropeGo.AddComponent<RopeTarget>();
                rope.heldProp = rb; rope.ropeVisual = chain;
            }
            Place(r, "PSX_Barrel", "Barrel", new Vector3(cx - 6f, 0, 2.8f), 0f, 1.0f, _psx);
            Place(r, "PSX_Box", "Box", new Vector3(cx - 3f, 0, -2.18f), 25f, 0.8f, _psx);
            Place(r, "KK_skull_candle", "SkullCandle", new Vector3(cx + 8f, 0, 2.7f), 180f, 0.7f, _kk);
            var puzzle = new GameObject("Puzzle_BowRope"); puzzle.transform.SetParent(r);
            var pc = puzzle.AddComponent<CoopPuzzleController>();
            pc.puzzleId = "ch1_bow_rope"; pc.steps = 2; pc.estimatedMinutes = 2.5f;
        }

        private static void Room6(Transform r, float cx) // doll stealth
        {
            for (int x = -9; x <= 9; x += 6)
            {
                Place(r, "KK_coffin_decorated", "HideCoffin", new Vector3(cx + x, 0, 2.2f), 180f, 0.85f, _kk);
                Place(r, "KK_fence_broken", "HideFence", new Vector3(cx + x + 3, 0, -2.2f), 0f, 1.3f, _kk);
            }
            GlassCase(r, new Vector3(cx - 11f, 0, 3.55f), 180f);
            GlassCase(r, new Vector3(cx + 11f, 0, 3.55f), 180f);
            var doll = Place(r, "MIXAMO_Zombiegirl_W_Kurniawan", "GiantDoll_Silhouette",
                new Vector3(cx, 0, 3.1f), 180f, 3.3f, _dark, false);
            if (doll != null)
            {
                var patrol = doll.AddComponent<DollPatrol>();
                patrol.pointA = new Vector3(cx - 9f, 0, 3.1f);
                patrol.pointB = new Vector3(cx + 9f, 0, 3.1f);
                var anim = doll.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Idle", 0, 0.3f); anim.Update(0.1f); }
            }
            PracticalLight(r, new Vector3(cx, 3.4f, 3.4f), new Color(0.78f, 0.84f, 0.92f), 12f);
            var arena = new GameObject("Stealth_DollGallery"); arena.transform.SetParent(r);
            var sa = arena.AddComponent<StealthArenaZone>();
            sa.arenaId = "ch1_doll_stealth"; sa.estimatedMinutes = 3f;
        }

        private static void Room7(Transform r, float cx) // valve co-op
        {
            var valveGo = Place(r, "CORE_Prop_Valve", "Valve_Ch1", new Vector3(cx - 5f, 0.4f, 3.4f), 180f, 0.9f, null);
            var gate = Place(r, "KK_fence_gate", "ValveGate", new Vector3(cx + 5f, 0, 0f), 90f, 2.6f, _kk);
            if (valveGo != null && gate != null)
            {
                var v = valveGo.AddComponent<ValveInteractable>();
                v.wheel = valveGo.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.2f); v.turnDegrees = 360f;
            }
            Place(r, "PSX_Chain", "GateChain", new Vector3(cx + 5f, 2.4f, 1.8f), 0f, 1.4f, _psx, false);
            Place(r, "CORE_Prop_Cart", "DrayCart", new Vector3(cx - 9f, 0, -2.4f), 80f, 1.2f, null);
            Place(r, "PSX_Barrel", "Barrel2", new Vector3(cx + 9f, 0, 2.18f), 0f, 1.0f, _psx);
            var puzzle = new GameObject("Puzzle_ValveGate"); puzzle.transform.SetParent(r);
            var pc = puzzle.AddComponent<CoopPuzzleController>();
            pc.puzzleId = "ch1_valve_gate"; pc.steps = 3; pc.estimatedMinutes = 3f;
        }

        private static void Room8(Transform r, float cx) // mirror exit + secret
        {
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorExit", new Vector3(cx + 9f, 0, 0f), -90f, 3.0f, null);
            if (mirror != null) { mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f); mirror.transform.position = new Vector3(cx + 9f, 1.5f, 0f); }
            PracticalLight(r, new Vector3(cx + 8f, 1.8f, 0f), new Color(0.65f, 0.95f, 1f), 22f);
            Place(r, "KK_shrine", "MirrorShrine", new Vector3(cx + 4f, 0, 3.2f), 180f, 2.0f, _kk);
            Place(r, "KK_post_skull", "SkullPost", new Vector3(cx - 6f, 0, -3f), 0f, 1.9f, _kk);
            var statue = Place(r, "CORE_Collectible_SpiralStatue", "SpiralStatue_Secret_Ch1",
                new Vector3(cx - 9f, 0.55f, -3.3f), 40f, 0.55f, null, false);
            Place(r, "PSX_Block", "SecretPlinth", new Vector3(cx - 9f, 0, -3.3f), 0f, 0.55f, _psxDark);
            if (statue != null)
            {
                var sec = statue.AddComponent<SecretCollectible>();
                sec.secretId = "ch1_act1_spiral_statue";
                var trig = statue.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.9f;
            }
            Handprint(r, new Vector3(cx + 7.2f, 0f, 0.18f), 90f);
        }

        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch1Act1");
            railGo.transform.SetParent(_root);
            var spline = railGo.AddComponent<SplineContainer>();
            var s = spline.Spline;
            s.Clear();
            for (int i = 0; i <= 8; i++)
                s.Add(new BezierKnot(new Vector3(-12f + i * 28f, 1.0f, 0f)));
            var camGo = GameObject.Find("Main Camera");
            var archer = GameObject.Find("Archer"); var tink = GameObject.Find("Tinkerer");
            if (camGo != null)
            {
                var dio = camGo.GetComponent<SplineDioramaCamera>();
                if (dio == null) dio = camGo.AddComponent<SplineDioramaCamera>();
                dio.rail = spline;
                dio.targets = new[] { archer != null ? archer.transform : null, tink != null ? tink.transform : null };
                dio.baseDistance = 7.5f; dio.minDistance = 5.5f; dio.maxDistance = 10f;
                dio.offsetDirection = new Vector3(0f, 0.44f, -1f);
                dio.interiorMaxAbsZ = 3.9f; dio.interiorMaxY = 3.2f;
                var cam = camGo.GetComponent<Camera>();
                if (cam != null) { cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.015f, 0.02f, 0.025f); }
            }
        }

        private static void Checkpoints()
        {
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys == null)
            {
                var go = new GameObject("CheckpointSystem"); sys = go.AddComponent<CheckpointSystem>();
            }
            sys.checkpoints.Clear();
            int[] rooms = { 0, 2, 4, 6, 7 };
            foreach (int i in rooms)
            {
                string id = $"ch1_act1_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 28f - 10f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint
                {
                    id = id, point = go.transform, chapter = 1, act = 1
                });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.075f, 0.085f);
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.ambientLight = new Color(0.34f, 0.35f, 0.36f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.78f, 0.80f, 0.84f); l.intensity = 0.55f; }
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
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        [MenuItem("SPIRAL/Ch1 Act1 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/ch1_act1"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var dio = camGo.GetComponent<SplineDioramaCamera>();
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
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch1Act1] captured 8 room screenshots -> " + dir);
        }
    }
}
