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
    /// <summary>Chapter 1 Act 3 — Sunken Necropolis: BossAndMirror (8 rooms).
    /// Copies Testbed (players/camera/tools/AI/checkpoints), strips its
    /// environment, builds 8 enclosed rooms along +X from itch.io KayKit
    /// Halloween (CC0) + PSX Dungeon (CC BY) + Sketchfab core props.
    /// Rail >= 200 m. Cold teal mood, chalk handprints, glass cases.</summary>
    public static class Ch1Act4Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch1_Act4.unity";
        private static Material _kk, _psx, _psxDark, _stone, _glass, _dark, _chalk, _spiral, _water;
        private static PhysicsMaterial _physStone, _physWood;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch1 Act4 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch1_Act4_Necropolis").transform;

            string[] names = { "Zipline Pit", "Cart BossAndMirror", "Beetle Split",
                "Beetle Crypts", "Case Chapel", "Doll Chase Causeway",
                "Rope Counterweight", "Mirror Gate" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 64f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch1_act4_r{i + 25}"; zone.displayName = names[i];
                zone.chapter = 1; zone.act = 4;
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
                PracticalLight(room.transform, new Vector3(cx - 6f, 2.6f, 2.8f), new Color(1f, 0.72f, 0.42f), 26f);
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
                "Assets_Raw/Core/_previews/ch1_act4_audit.txt")), report.ToTable());
            Debug.Log("[Ch1Act4] BUILD DONE\n" + report.ToTable());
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
            _kk = Mat("KayKit_Teal", "Assets/Textures/Ch1/halloweenbits_texture.png", new Color(0.84f, 0.82f, 0.76f));
            _psx = Mat("PSX_Dungeon_Teal", "Assets/Textures/Ch1/Dungeon_Map.png", new Color(0.96f, 0.94f, 0.88f));
            _psxDark = Mat("PSX_Dungeon_Dark", "Assets/Textures/Ch1/TEX_Wall_03.png", new Color(0.78f, 0.76f, 0.72f));
            _stone = Mat("Necropolis_Stone", null, new Color(0.22f, 0.22f, 0.21f));
            _glass = Mat("Case_Glass", null, new Color(0.55f, 0.9f, 0.92f, 0.22f), true);
            _dark = Mat("Silhouette", null, new Color(0.05f, 0.07f, 0.08f));
            _chalk = Mat("Chalk_Handprint", "Assets/Textures/Ch1/chalk_handprint.png", new Color(1.6f, 1.6f, 1.45f, 0.98f), true);
            _spiral = Mat("Chalk_Spiral", "Assets/Textures/Ch1/chalk_spiral.png", new Color(1f, 1f, 1f, 0.18f), true);
            _water = Mat("Flood_Water", "Assets/Textures/Ch1/TEX_Water_01.png", new Color(0.3f, 0.62f, 0.66f, 0.55f), true);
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
            if (prefab == null) { Debug.LogError("[Ch1Act4] missing " + path); return null; }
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
            // Floor: PSX tiles + dirt patches, flooded sheen strips.
            for (int x = -30; x <= 30; x += 3)
            {
                Place(room, "KK_floor_dirt", "Floor", new Vector3(cx + x, -0.58f, 0f), 0f, 0.62f, _kk);
                Place(room, "KK_floor_dirt", "FloorN", new Vector3(cx + x, -0.58f, 3.4f), 90f, 0.62f, _kk);
                Place(room, "KK_floor_dirt", "FloorS", new Vector3(cx + x, -0.58f, -3.4f), 270f, 0.62f, _kk);
                Place(room, "KK_floor_dirt", "FloorM1", new Vector3(cx + x, -0.58f, 1.7f), 45f, 0.62f, _kk);
                Place(room, "KK_floor_dirt", "FloorM2", new Vector3(cx + x, -0.58f, -1.7f), 135f, 0.62f, _kk);
            }
            // North wall (varied), south wall (behind camera), end arches.
            string[] walls = { "PSX_Wall_01", "PSX_Windowed_Wall_01", "PSX_Wall_02", "PSX_Skull_Wall", "PSX_Wall_Ruin", "PSX_Wall_Decor_01" };
            for (int x = -28; x <= 28; x += 4)
            {
                float[] heights = { 6.2f, 3.9f, 5.0f, 3.6f, 6.8f, 4.4f, 5.6f, 4.0f };
                float[] widths = { 5.2f, 4.2f, 5.6f, 3.8f, 5.0f, 4.0f, 5.4f, 4.6f };
                Place(room, walls[(idx + (x + 28) / 4 + 12) % walls.Length], "NorthWall",
                    new Vector3(cx + x, 0f, widths[idx]), 180f, heights[idx], (x / 4) % 2 == 0 ? _psx : _psxDark);
                Place(room, walls[(idx + 3 + (x + 28) / 4 + 12) % walls.Length], "SouthWall",
                    new Vector3(cx + x, 0f, -widths[idx]), 0f, heights[idx], _psxDark);
            }
            Place(room, "KK_arch_gate", "EntryArch", new Vector3(cx - 31.6f, 0f, 0f), 90f, 5.0f, _kk);
            Place(room, "KK_arch", "ExitArch", new Vector3(cx + 31.6f, 0f, 0f), 90f, 5.0f, _kk);
            Place(room, "PSX_Chandelier", "Chandelier", new Vector3(cx, 3.1f, 0f), 0f, 1.1f, _psx, false);
            Place(room, "KK_lantern_hanging", "HangLantern", new Vector3(cx - 6f, 2.2f, 2.8f), 0f, 0.7f, _kk, false);
            Place(room, "KK_candle_triple", "Candles", new Vector3(cx + 7f, 0f, -2.6f), 20f, 0.55f, _kk);
            Handprint(room, new Vector3(cx - 9f, 0f, 0.8f), 90f);
            Handprint(room, new Vector3(cx + 2f, 0f, -0.6f), 90f);
            Handprint(room, new Vector3(cx + 10f, 1.1f, 4.25f), 180f, true);
            Dress(room, cx, idx);
        }

        private static void Dress(Transform room, float cx, int idx)
        {
            string[] props = { "KK_coffin", "KK_grave_A", "KK_shrine_candles", "KK_bone_B",
                "PSX_Barrel", "PSX_Box", "KK_post_skull", "KK_ribcage", "KK_candle_triple",
                "KK_gravestone", "KK_bench_decorated", "KK_coffin_decorated" };
            var rng = new System.Random(1700 + idx * 37);
            for (int x = -28; x <= 28; x += 4)
            {
                if (idx == 6 && x >= -2 && x <= 10) continue; // clear bow firing lane
                float zN = 3.55f + (float)rng.NextDouble() * 0.6f;
                float zS = -4.15f - (float)rng.NextDouble() * 0.4f;
                Place(room, props[rng.Next(props.Length)], "DressN",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, zN), rng.Next(360), 0.7f + (float)rng.NextDouble() * 1.3f, _kk);
                Place(room, props[rng.Next(props.Length)], "DressS",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, zS), rng.Next(360), 0.7f + (float)rng.NextDouble() * 1.3f, _kk);
                if (x % 8 == 0)
                {
                    Place(room, "PSX_Chain", "HangChain", new Vector3(cx + x, 3.0f, 2.2f), 0f, 1.4f, _psx, false);
                    Place(room, "KK_lantern_hanging", "HangLantern2", new Vector3(cx + x, 2.3f, -2.2f), 0f, 0.7f, _kk, false);
                }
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

        private static void Beetle(Transform r, Vector3 pos, float patrolLen)
        {
            // No beetle model in allowed packs: Mixamo Parasite scaled small
            // + ribcage shell, dark silhouette, patrol = beetle enemy.
            var b = Place(r, "MIXAMO_Parasite_L_Starkie", "Beetle", pos, 90f, 0.55f, _dark, false);
            Place(r, "KK_ribcage", "BeetleShell", pos + new Vector3(0, 0.05f, 0), 90f, 0.6f, _dark, false);
            if (b != null)
            {
                var p = b.AddComponent<DollPatrol>();
                p.pointA = pos + new Vector3(-patrolLen, 0, 0);
                p.pointB = pos + new Vector3(patrolLen, 0, 0);
                p.speed = 0.55f; p.pauseSeconds = 1.2f;
                var anim = b.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("CrouchMove", 0, 0.2f); }
            }
        }


        private static GameObject Doll(Transform r, Vector3 pos, float h, string name)
        {
            var doll = Place(r, "MIXAMO_Zombiegirl_W_Kurniawan", name, pos, 90f, h, _dark, false);
            if (doll != null)
            {
                var anim = doll.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
            }
            return doll;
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

        private static void Room1(Transform r, float cx) // 25 stone-gaze stealth, boss phase 1
        {
            for (int x = -12; x <= 12; x += 6) GlassCase(r, new Vector3(cx + x, 0, 3.9f), 180f);
            for (int x = -9; x <= 9; x += 6)
            {
                Place(r, "KK_coffin", "HideCoffin", new Vector3(cx + x, 0, 1.8f), 90f, 1.1f, _kk);
                Place(r, "KK_fence", "HideFence", new Vector3(cx + x + 3, 0, -1.8f), 0f, 1.2f, _kk);
            }
            var doll = Doll(r, new Vector3(cx + 4f, 0, 2.6f), 4.3f, "GiantDoll_Gaze");
            if (doll != null)
            {
                var boss = doll.AddComponent<GiantDollBoss>();
                var gazeGo = new GameObject("GazeLight"); gazeGo.transform.SetParent(r);
                var gl = gazeGo.AddComponent<Light>();
                gl.type = LightType.Spot; gl.color = new Color(0.85f, 0.92f, 1f);
                gl.intensity = 60f; gl.range = 18f; gl.spotAngle = 36f; gl.shadows = LightShadows.None;
                boss.gazeLight = gl;
            }
            var arena = new GameObject("Stealth_GazeGallery"); arena.transform.SetParent(r);
            var sa = arena.AddComponent<StealthArenaZone>();
            sa.arenaId = "ch1_gaze_gallery"; sa.estimatedMinutes = 4f;
        }

        private static void Room2(Transform r, float cx) // 26 glass-case capture puzzle + secret
        {
            GlassCase(r, new Vector3(cx, 0, 0f), 180f);
            GlassCase(r, new Vector3(cx - 6f, 0, 3.9f), 180f);
            GlassCase(r, new Vector3(cx + 6f, 0, 3.9f), 180f);
            GlassCase(r, new Vector3(cx + 3f, 2.3f, 3.9f), 180f);
            var v1 = Place(r, "CORE_Prop_Valve", "CaseReleaseValve", new Vector3(cx - 7f, 0.4f, -3.2f), 0f, 0.95f, null);
            var gate = Place(r, "KK_fence_gate", "CaseGate", new Vector3(cx + 10f, 0, 0f), 90f, 3.0f, _kk);
            if (v1 != null && gate != null)
            {
                var v = v1.AddComponent<ValveInteractable>();
                v.wheel = v1.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.6f); v.turnDegrees = 360f;
            }
            Place(r, "CORE_Prop_Lever", "CaseLever", new Vector3(cx + 7f, 0, -3.2f), 0f, 0.85f, null);
            Place(r, "KK_shrine_candles", "CaptureShrine", new Vector3(cx - 12f, 0, -3.4f), 0f, 2.2f, _kk);
            Secret(r, new Vector3(cx - 13f, 0, 3.6f), "ch1_act4_statue_a");
            Puzzle(r, "ch1_case_capture", 4, 4f);
        }

        private static void Room3(Transform r, float cx) // 27 doll pursuit (chase staging, marker in arena)
        {
            for (int x = -14; x <= 14; x += 4)
                Place(r, "PSX_Floor_Tiles", "PursuitWater", new Vector3(cx + x, 0.07f, (x % 8 == 0) ? 1.2f : -1.0f), 0f, 0.1f, _water, false);
            for (int x = -12; x <= 12; x += 6)
            {
                Place(r, "KK_fence_broken", "PursuitFence", new Vector3(cx + x, 0, -3.0f), 0f, 1.1f, _kk);
                Place(r, "KK_ribcage", "PursuitRibs", new Vector3(cx + x + 3, 0, 2.6f), x * 2, 1.6f, _kk);
            }
            var doll = Doll(r, new Vector3(cx - 14f, 0, 2.4f), 4.0f, "GiantDoll_Pursuit");
            if (doll != null)
            {
                var patrol = doll.AddComponent<DollPatrol>();
                patrol.pointA = new Vector3(cx - 14f, 0, 2.4f);
                patrol.pointB = new Vector3(cx + 12f, 0, 2.4f);
                patrol.speed = 1.0f; patrol.pauseSeconds = 0.4f;
            }
            Place(r, "PSX_Stairs", "PursuitStairs", new Vector3(cx + 9f, 0, -2.4f), 0f, 2.2f, _psxDark);
        }

        private static void Room4(Transform r, float cx) // 28 mirror shards + beetles
        {
            for (int x = -10; x <= 10; x += 5)
            {
                var m = Place(r, "CORE_Prop_MirrorPortal", "ShardMirror", new Vector3(cx + x, 0, 3.8f), 180f, 2.4f, null);
                if (m != null) { m.transform.rotation = Quaternion.Euler(-90f, 180f, 0f); m.transform.position = new Vector3(cx + x, 1.2f, 3.8f); }
                GlassCase(r, new Vector3(cx + x + 2, 0, -3.9f), 0f);
            }
            Beetle(r, new Vector3(cx - 4f, 0, 0.8f), 5f);
            Beetle(r, new Vector3(cx + 6f, 0, -0.8f), 5f);
            PracticalLight(r, new Vector3(cx, 2.0f, 0f), new Color(0.65f, 0.95f, 1f), 20f);
        }

        private static void Room5(Transform r, float cx) // 29 counterweight bow rope
        {
            Place(r, "KK_pillar", "LiftPostA", new Vector3(cx + 3f, 0, -1.8f), 0f, 5.4f, _kk);
            Place(r, "KK_pillar", "LiftPostB", new Vector3(cx + 3f, 0, 1.8f), 0f, 5.4f, _kk);
            Place(r, "PSX_Block_Arch", "LiftPlatform", new Vector3(cx + 3f, 0, 0f), 90f, 1.4f, _psx);
            var crate = Place(r, "CORE_Prop_Crate", "Counterweight", new Vector3(cx - 2f, 2.6f, 0f), 15f, 0.7f, null);
            var ropeGo = new GameObject("RopeTarget_Act4"); ropeGo.transform.SetParent(r);
            ropeGo.transform.position = new Vector3(cx - 2f, 3.1f, 0f);
            var trig = ropeGo.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.7f, 1.5f, 0.7f);
            var chain = Place(r, "PSX_Chain", "LiftChain", new Vector3(cx - 2f, 3.2f, 0f), 0f, 1.2f, _psx, false);
            if (crate != null)
            {
                var rb = crate.AddComponent<Rigidbody>(); rb.mass = 10f; rb.isKinematic = true;
                var rope = ropeGo.AddComponent<RopeTarget>();
                rope.heldProp = rb; rope.ropeVisual = chain;
            }
            Place(r, "CORE_Prop_Lever", "PullHandle_Lift", new Vector3(cx - 6f, 0, -2.6f), 0f, 0.85f, null);
        }

        private static void Room6(Transform r, float cx) // 30 glass vault deep + secret
        {
            for (int x = -12; x <= 12; x += 4) GlassCase(r, new Vector3(cx + x, 0, 3.9f), 180f);
            for (int x = -10; x <= 10; x += 5)
            {
                GlassCase(r, new Vector3(cx + x, 2.3f, 3.9f), 180f);
                GlassCase(r, new Vector3(cx + x + 2, 0, -3.9f), 0f);
            }
            Place(r, "KK_crypt", "VaultCrypt", new Vector3(cx + 13f, 0, 2.2f), 180f, 2.8f, _kk);
            Place(r, "KK_shrine", "VaultShrine", new Vector3(cx - 4f, 0, -3.2f), 0f, 2.0f, _kk);
            Secret(r, new Vector3(cx + 13f, 0, -3.6f), "ch1_act4_statue_b");
        }

        private static void Room7(Transform r, float cx) // 31 boss arena: chase phase 2
        {
            for (int x = -14; x <= 14; x += 7)
            {
                Place(r, "KK_pillar", "ArenaPillar", new Vector3(cx + x, 0, 3.6f), 0f, 4.6f, _kk);
                Place(r, "KK_pillar", "ArenaPillarS", new Vector3(cx + x, 0, -3.6f), 0f, 4.6f, _kk);
                GlassCase(r, new Vector3(cx + x + 3, 0, 4.1f), 180f);
            }
            Place(r, "KK_arch_gate", "ArenaGate", new Vector3(cx + 15f, 0, 0f), 90f, 4.2f, _kk);
            var doll = Doll(r, new Vector3(cx - 10f, 0, 1.6f), 4.6f, "GiantDoll_Boss");
            if (doll != null) doll.AddComponent<GiantDollBoss>();
            var bossGo = new GameObject("Boss_GiantDoll"); bossGo.transform.SetParent(r);
            var bp = bossGo.AddComponent<BossPhaseController>();
            bp.bossName = "Giant Doll"; bp.phaseCount = 3; bp.estimatedMinutes = 8f;
            var chase = new GameObject("Chase_BossArena"); chase.transform.SetParent(r);
            var cc = chase.AddComponent<ChaseSequenceController>();
            cc.chaseId = "ch1_boss_chase"; cc.estimatedMinutes = 3f;
        }

        private static void Room8(Transform r, float cx) // 32 mirror escape, phase 3
        {
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorEscape", new Vector3(cx + 12f, 0, 0f), -90f, 4.2f, null);
            if (mirror != null) { mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f); mirror.transform.position = new Vector3(cx + 12f, 2.1f, 0f); }
            PracticalLight(r, new Vector3(cx + 11f, 2.2f, 0f), new Color(0.65f, 0.95f, 1f), 30f);
            var doll = Doll(r, new Vector3(cx - 4f, 0, 2.2f), 4.4f, "GiantDoll_Mirror");
            if (doll != null)
            {
                var boss = doll.AddComponent<GiantDollBoss>();
                var mp = new GameObject("MirrorPoint"); mp.transform.SetParent(r);
                mp.transform.position = new Vector3(cx + 10.5f, 0f, 0f);
                boss.mirrorPoint = mp.transform;
            }
            GlassCase(r, new Vector3(cx - 9f, 0, 3.9f), 180f);
            GlassCase(r, new Vector3(cx + 2f, 0, -3.9f), 0f);
            Place(r, "KK_bench", "QuietBench", new Vector3(cx - 2f, 0, 2.8f), 180f, 0.85f, _kk);
            Handprint(r, new Vector3(cx + 9f, 0f, 0.4f), 90f);
            Handprint(r, new Vector3(cx + 9f, 0f, -0.6f), 90f);
        }

        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch1Act4");
            railGo.transform.SetParent(_root);
            var spline = railGo.AddComponent<SplineContainer>();
            var s = spline.Spline;
            s.Clear();
            for (int i = 0; i <= 8; i++)
                s.Add(new BezierKnot(new Vector3(-16f + i * 80f, 1.0f + (i % 3) * 0.35f, 0f)));
            var camGo = GameObject.Find("Main Camera");
            var archer = GameObject.Find("Archer"); var tink = GameObject.Find("Tinkerer");
            if (camGo != null)
            {
                var dio = camGo.GetComponent<SplineDioramaCamera>();
                if (dio == null) dio = camGo.AddComponent<SplineDioramaCamera>();
                dio.rail = spline;
                dio.targets = new[] { archer != null ? archer.transform : null, tink != null ? tink.transform : null };
                dio.baseDistance = 7.5f; dio.minDistance = 5.5f; dio.maxDistance = 10f;
                dio.offsetDirection = new Vector3(0f, 0.32f, -1f);
                dio.interiorMaxAbsZ = 4.6f; dio.interiorMaxY = 3.2f;
                var cam = camGo.GetComponent<Camera>();
                if (cam != null) { cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.02f, 0.06f, 0.07f); }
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
                string id = $"ch1_act4_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 64f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint
                {
                    id = id, point = go.transform, chapter = 1, act = 4
                });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.11f, 0.12f);
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.34f, 0.32f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.75f, 0.72f, 0.66f); l.intensity = 0.8f; }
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

        [MenuItem("SPIRAL/Ch1 Chapter Audit")]
        public static void ChapterAudit()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            for (int i = 2; i <= 4; i++)
                EditorSceneManager.OpenScene($"Assets/Scenes/Ch1_Act{i}.unity", OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch1_chapter_audit.txt")), report.ToTable());
            Debug.Log("[Ch1] CHAPTER AUDIT\n" + report.ToTable());
        }

        [MenuItem("SPIRAL/Ch1 Act4 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/ch1_act4"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var dio = camGo.GetComponent<SplineDioramaCamera>();
            if (dio != null) dio.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 64f;
                camGo.transform.position = new Vector3(cx - 5.5f, 2.5f, -3.7f);
                camGo.transform.LookAt(new Vector3(cx + 3f, 0.9f, 1.6f));
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Ch1_Act4_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch1Act4] captured 8 room screenshots -> " + dir);
        }
    }
}
