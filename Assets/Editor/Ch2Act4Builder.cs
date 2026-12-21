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
    public static class Ch2Act4Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch2_Act4.unity";
        private static Material _kk, _psx, _psxDark, _stone, _glass, _dark, _chalk, _spiral, _water;
        private static PhysicsMaterial _physStone, _physWood;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch2 Act4 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch2_Act4_Necropolis").transform;

            string[] names = { "Hands Gallery", "Fuse Heart",
                "Weevil Pantry Deep", "Sorting Line Chase", "Bow Rope Final",
                "Hands Inspection Deep", "Overseer Arena", "Mirror Escape" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch2_act4_r{i + 25}"; zone.displayName = names[i];
                zone.chapter = 2; zone.act = 4;
                Shell(room.transform, cx, i);
                switch (i)
                {
                    case 0: RoomBoss1(room.transform, cx); break;
                    case 1: Room3(room.transform, cx); break;
                    case 2: Room4(room.transform, cx); break;
                    case 3: RoomChase(room.transform, cx); break;
                    case 4: Room5(room.transform, cx); break;
                    case 5: Room6(room.transform, cx); break;
                    case 6: RoomBossArena(room.transform, cx); break;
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
                "Assets_Raw/Core/_previews/ch2_act4_audit.txt")), report.ToTable());
            Debug.Log("[Ch2Act4] BUILD DONE\n" + report.ToTable());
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
            Directory.CreateDirectory("Assets/Materials/Ch2");
            string path = $"Assets/Materials/Ch2/{name}.mat";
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
            _kk = Mat("Ind_Wall", "Assets/Textures/Ch2/Wall.png", new Color(0.72f, 0.66f, 0.58f));
            _psx = Mat("Ind_Concrete", "Assets/Textures/Ch2/Concrete.png", new Color(0.78f, 0.74f, 0.68f));
            _psxDark = Mat("Ind_Pipes", "Assets/Textures/Ch2/Pipes.png", new Color(0.66f, 0.60f, 0.54f));
            _stone = Mat("Factory_Dark", null, new Color(0.20f, 0.18f, 0.16f));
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
                : model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch2Act4] missing " + path); return null; }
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
                Place(room, "IND_Palet_single", "Floor", new Vector3(cx + x, -0.58f, 0f), 0f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorN", new Vector3(cx + x, -0.58f, 3.4f), 90f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorS", new Vector3(cx + x, -0.58f, -3.4f), 270f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorM1", new Vector3(cx + x, -0.58f, 1.7f), 45f, 0.62f, _kk);
                Place(room, "IND_Palet_single", "FloorM2", new Vector3(cx + x, -0.58f, -1.7f), 135f, 0.62f, _kk);
            }
            // North wall (varied), south wall (behind camera), end arches.
            string[] walls = { "IND_Wall", "IND_Wall_corner_1", "IND_Building_13", "IND_Wall", "IND_Ventilation_1", "IND_Wall_column" };
            for (int x = -28; x <= 28; x += 4)
            {
                float[] heights = { 6.2f, 3.9f, 5.0f, 3.6f, 6.8f, 4.4f, 5.6f, 4.0f };
                float[] widths = { 5.2f, 4.2f, 5.6f, 3.8f, 5.0f, 4.0f, 5.4f, 4.6f };
                Place(room, walls[(idx + (x + 28) / 4 + 12) % walls.Length], "NorthWall",
                    new Vector3(cx + x, 0f, widths[idx]), 180f, heights[idx], (x / 4) % 2 == 0 ? _psx : _psxDark);
                Place(room, walls[(idx + 3 + (x + 28) / 4 + 12) % walls.Length], "SouthWall",
                    new Vector3(cx + x, 0f, -widths[idx]), 0f, heights[idx], _psxDark);
            }
            Place(room, "IND_Pipes_arch", "EntryArch", new Vector3(cx - 31.6f, 0f, 0f), 90f, 5.0f, _kk);
            Place(room, "IND_Pipes_arch", "ExitArch", new Vector3(cx + 31.6f, 0f, 0f), 90f, 5.0f, _kk);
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
            string[] props = { "IND_Barrel_1", "IND_Barrel_2", "IND_Box_wood", "IND_Bags_1", "IND_Palet_stack", "IND_Metal_cabinet_1", "IND_Metal_cabinet_2", "IND_Box_wide_wood", "PSX_Barrel", "PSX_Box" };
            var rng = new System.Random(1700 + idx * 37);
            for (int x = -28; x <= 28; x += 4)
            {
                if (x >= -2 && x <= 6) continue; // keep play lane clear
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

        private static GameObject Conveyor(Transform r, Vector3 pos, float len, string name)
        {
            var belt = Place(r, "IND_Palet_single", name, pos, 0f, 0.55f, _psxDark, false);
            if (belt != null)
            {
                belt.transform.localScale = new Vector3(belt.transform.localScale.x * len / 1.75f,
                    belt.transform.localScale.y, belt.transform.localScale.z * 0.8f);
                var zone = new GameObject(name + "_Zone"); zone.transform.SetParent(r);
                zone.transform.position = pos + Vector3.up * 0.6f;
                var col = zone.AddComponent<BoxCollider>(); col.isTrigger = true;
                col.size = new Vector3(len, 2.4f, 1.6f);
                zone.AddComponent<ConveyorBelt>();
            }
            for (float x = -len / 2f; x <= len / 2f; x += 3f)
                Place(r, "IND_Wall_column", "BeltLeg", pos + new Vector3(x, -0.0f, 0.65f), 0f, 0.55f, _psxDark);
            return belt;
        }

        private static void Weevil(Transform r, Vector3 pos, string name)
        {
            var w = Place(r, "MIXAMO_Parasite_L_Starkie", name, pos, 90f, 0.42f, _dark, false);
            Place(r, "KK_ribcage", name + "Shell", pos + new Vector3(0, 0.04f, 0), 90f, 0.48f, _dark, false);
            if (w != null)
            {
                w.AddComponent<WeevilSwarm>();
                var anim = w.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("CrouchMove", 0, 0.2f); }
            }
        }

        private static GameObject Overseer(Transform r, Vector3 pos, string name, bool patrol)
        {
            var o = Place(r, "MIXAMO_Pumpkinhulk_L_Shaw", name, pos, 180f, 3.4f, _dark, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
                if (patrol)
                {
                    var p = o.AddComponent<DollPatrol>();
                    p.pointA = pos + new Vector3(-14f, 0, 0); p.pointB = pos + new Vector3(14f, 0, 0);
                    p.speed = 0.5f; p.pauseSeconds = 2.5f;
                }
            }
            return o;
        }

        private static void Room1(Transform r, float cx) // factory gate arrival
        {
            Place(r, "IND_Cargo_1_close", "CargoGate", new Vector3(cx - 14f, 0, 3.6f), 0f, 3.0f, _kk);
            Place(r, "IND_Fence_long", "GateFence", new Vector3(cx - 8f, 0, -3.4f), 90f, 1.8f, _psxDark);
            Place(r, "IND_Roadblock", "Roadblock", new Vector3(cx + 6f, 0, 2.8f), 20f, 1.0f, _kk);
            Place(r, "IND_Cooling_tower", "CoolingTower", new Vector3(cx + 16f, 0, 4.2f), 0f, 5.5f, _psx);
            Place(r, "CORE_Prop_Lantern", "GateLantern", new Vector3(cx - 4f, 0, -2.8f), 0f, 0.5f, null);
            Overseer(r, new Vector3(cx + 20f, 0, 3.4f), "Overseer_Silhouette", false);
            PracticalLight(r, new Vector3(cx + 18f, 3.6f, 3.6f), new Color(0.85f, 0.55f, 0.25f), 14f);
        }

        private static void Room2(Transform r, float cx) // sorting hall, conveyor intro
        {
            Conveyor(r, new Vector3(cx, 0.55f, 1.6f), 26f, "SortingBelt");
            var crate = Place(r, "CORE_Prop_Crate", "BeltCrate", new Vector3(cx - 10f, 1.15f, 1.6f), 10f, 0.6f, null);
            if (crate != null) { foreach (var mc in crate.GetComponentsInChildren<MeshCollider>()) mc.convex = true; var rb = crate.AddComponent<Rigidbody>(); rb.mass = 6f; rb.constraints = RigidbodyConstraints.FreezeRotation; }
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "IND_Metal_cabinet_2", "SortCabinet", new Vector3(cx + x, 0, 3.9f), 180f, 2.0f, _psx);
                Place(r, "IND_Bags_1", "CandySacks", new Vector3(cx + x + 4, 0, -3.6f), x, 1.3f, _kk);
            }
            Place(r, "IND_Generator", "Generator", new Vector3(cx + 20f, 0, -3.2f), 180f, 1.4f, _psxDark);
        }

        private static void Room3(Transform r, float cx) // fuse routing puzzle 1
        {
            var valveGo = Place(r, "CORE_Prop_Valve", "FuseValve", new Vector3(cx - 10f, 0.4f, 3.6f), 180f, 0.95f, null);
            var gate = Place(r, "IND_Fence_long", "FuseGate", new Vector3(cx + 12f, 0, 0f), 90f, 2.4f, _psxDark);
            if (valveGo != null && gate != null)
            {
                var v = valveGo.AddComponent<ValveInteractable>();
                v.wheel = valveGo.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.4f); v.turnDegrees = 360f;
            }
            Place(r, "IND_Pipes_horizontal_long", "FusePipes", new Vector3(cx, 2.6f, 4.1f), 90f, 1.2f, _psxDark, false);
            Place(r, "IND_Generator", "FuseBox", new Vector3(cx - 16f, 0, -3.4f), 0f, 1.5f, _psx);
            PracticalLight(r, new Vector3(cx - 16f, 1.8f, -3.2f), new Color(0.55f, 0.95f, 0.75f), 10f);
            Place(r, "CORE_Prop_Lever", "FuseLever", new Vector3(cx + 4f, 0, -3.4f), 0f, 0.9f, null);
            Puzzle(r, "ch2_fuse_routing_3", 3, 3f);
        }

        private static void Room4(Transform r, float cx) // weevil cellar, flashlight stealth
        {
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "IND_Cargo_2_full", "CellarCrate", new Vector3(cx + x, 0, 3.4f), 0f, 1.7f, _kk);
                Place(r, "IND_Barrel_3", "CellarBarrel", new Vector3(cx + x + 4, 0, -3.4f), 0f, 1.0f, _psx);
            }
            Weevil(r, new Vector3(cx - 8f, 0, 1.2f), "Weevil_A");
            Weevil(r, new Vector3(cx + 2f, 0, -1.4f), "Weevil_B");
            Weevil(r, new Vector3(cx + 12f, 0, 1.0f), "Weevil_C");
            // secret only in mirror room (quota)
// stealth quota in Hands Gallery
        }

        private static void Room5(Transform r, float cx) // conveyor crossing + bow rope
        {
            Conveyor(r, new Vector3(cx + 6f, 0.55f, -1.8f), 24f, "FuseBelt");
            Place(r, "IND_Pipes_arch", "RopeArch", new Vector3(cx - 2f, 0, 2.6f), 90f, 4.2f, _psxDark);
            var crate = Place(r, "CORE_Prop_Crate", "HangingCrate_Ch2Act4", new Vector3(cx - 2f, 2.3f, 0f), 15f, 0.65f, null);
            var ropeGo = new GameObject("RopeTarget_Ch2"); ropeGo.transform.SetParent(r);
            ropeGo.transform.position = new Vector3(cx - 2f, 3.1f, 0f);
            var trig = ropeGo.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.7f, 1.5f, 0.7f);
            var chain = Place(r, "PSX_Chain", "RopeChain", new Vector3(cx - 2f, 3.2f, 0f), 0f, 1.2f, _psx, false);
            if (crate != null)
            {
                var rb = crate.AddComponent<Rigidbody>(); rb.mass = 8f; rb.isKinematic = true;
                var rope = ropeGo.AddComponent<RopeTarget>();
                rope.heldProp = rb; rope.ropeVisual = chain;
            }
            Place(r, "IND_Liquid_reservoir_2", "SyrupTank", new Vector3(cx - 18f, 0, 3.6f), 0f, 3.2f, _psx);
            Place(r, "IND_Generator", "RopeFuseBox", new Vector3(cx + 14f, 0, -3.4f), 0f, 1.5f, _psx);
            // bow beat, no puzzle marker (quota)
        }

        private static void Room6(Transform r, float cx) // hands inspection stealth
        {
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "IND_Box_wide_wood", "InspectionTable", new Vector3(cx + x, 0, 2.4f), 0f, 0.85f, _kk);
                Place(r, "IND_Metal_cabinet_1", "HideCabinet", new Vector3(cx + x + 4, 0, -2.6f), 0f, 1.6f, _psx);
                var child = Place(r, "CORE_Char_PlushAlt", "SortedChild", new Vector3(cx + x, 0.85f, 2.4f), 180f, 0.72f, _dark, false);
                if (child != null) { var a = child.GetComponentInChildren<Animator>(); if (a != null) a.enabled = false; }
            }
            Overseer(r, new Vector3(cx, 0, 3.3f), "Overseer_Patrol", true);
            PracticalLight(r, new Vector3(cx, 3.8f, 3.4f), new Color(0.9f, 0.6f, 0.3f), 16f);
            // overseer patrol gauntlet (no arena marker; stealth quota in Weevil Vault)
        }

        private static void Room7(Transform r, float cx) // weighted cart + fuse gate puzzle 2
        {
            var cart = Place(r, "CORE_Prop_Cart", "WeightedCart_Ch2", new Vector3(cx - 8f, 0, 0f), 90f, 1.25f, null);
            if (cart != null)
            {
                cart.transform.position += Vector3.up * 0.18f;
                var rb = cart.AddComponent<Rigidbody>(); rb.mass = 26f;
                rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ;
                foreach (var mc in cart.GetComponentsInChildren<MeshCollider>(true)) { mc.convex = true; if (_physWood != null) mc.sharedMaterial = _physWood; }
                var body = cart.AddComponent<PushableBody>();
                body.requiredPushers = 2; body.pushForcePerChild = 220f;
                foreach (float dz in new[] { -0.55f, 0.55f })
                {
                    var h = Place(r, "CORE_Prop_Lever", "CartHandle",
                        new Vector3(cx - 9.1f, 0.55f, dz), 90f, 0.55f, null, false);
                    if (h != null)
                    {
                        h.transform.position = new Vector3(cx - 9.1f, 0.55f, dz);
                        var ph = h.AddComponent<PushHandle>();
                        ph.body = body; ph.follow = cart.transform; ph.localAxis = Vector3.forward; ph.grabRadius = 0.8f;
                    }
                }
            }
            var valveGo = Place(r, "CORE_Prop_Valve", "CartValve", new Vector3(cx + 14f, 0.4f, 3.6f), 180f, 0.95f, null);
            var gate = Place(r, "IND_Fence_long", "CartGate", new Vector3(cx + 18f, 0, 0f), 90f, 2.4f, _psxDark);
            if (valveGo != null && gate != null)
            {
                var v = valveGo.AddComponent<ValveInteractable>();
                v.wheel = valveGo.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.4f); v.turnDegrees = 360f;
            }
            // cart beat unused in act4
        }

        private static void Room8(Transform r, float cx) // loading dock mirror + secret
        {
            Place(r, "IND_Cargo_1_open", "DockCargo", new Vector3(cx - 14f, 0, 3.6f), 0f, 3.0f, _kk);
            Place(r, "IND_Cargo_2_empty", "DockCart", new Vector3(cx + 2f, 0, -3.4f), 0f, 1.6f, _psx);
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorExit_Ch2", new Vector3(cx + 16f, 0, 0f), -90f, 3.0f, null);
            if (mirror != null) { mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f); mirror.transform.position = new Vector3(cx + 16f, 1.5f, 0f); }
            PracticalLight(r, new Vector3(cx + 15f, 1.8f, 0f), new Color(0.65f, 0.95f, 1f), 22f);
            Secret(r, new Vector3(cx - 18f, 0, -3.4f), "ch2_act4_spiral_statue_final");
            Handprint(r, new Vector3(cx + 13.5f, 0f, 0.18f), 90f);
            var bossGo = Overseer(r, new Vector3(cx - 4f, 0, 2.2f), "Overseer_Mirror", false);
            if (bossGo != null)
            {
                bossGo.transform.localScale *= 1.35f;
                var boss = bossGo.AddComponent<OverseerBoss>();
                var mp = new GameObject("MirrorPoint"); mp.transform.SetParent(r);
                mp.transform.position = new Vector3(cx + 14f, 0f, 0f);
                boss.mirrorPoint = mp.transform;
            }
        }

        private static void RoomChase(Transform r, float cx) // conveyor chase, overseer pursuit
        {
            Conveyor(r, new Vector3(cx, 0.55f, 1.8f), 34f, "ChaseBelt");
            var crate = Place(r, "CORE_Prop_Crate", "ChaseBeltCrate", new Vector3(cx - 12f, 1.15f, 1.8f), 10f, 0.6f, null);
            if (crate != null) { foreach (var mc in crate.GetComponentsInChildren<MeshCollider>()) mc.convex = true; var rb = crate.AddComponent<Rigidbody>(); rb.mass = 6f; rb.constraints = RigidbodyConstraints.FreezeRotation; }
            Overseer(r, new Vector3(cx - 20f, 0, 3.2f), "Overseer_Chase", true);
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "IND_Roadblock", "ChaseBarrier", new Vector3(cx + x, 0, -2.8f), 15f, 1.0f, _kk);
                Place(r, "IND_Bags_1", "ChaseSacks", new Vector3(cx + x + 4, 0, 3.8f), x, 1.3f, _kk);
            }
            var chase = new GameObject("Chase_Conveyor"); chase.transform.SetParent(r);
            var cc = chase.AddComponent<ChaseSequenceController>();
            cc.chaseId = "ch2_sorting_line_chase"; cc.estimatedMinutes = 2f;
        }

        private static void RoomBoss1(Transform r, float cx) // 25 sorting-hands phase 1, stealth
        {
            Conveyor(r, new Vector3(cx, 0.55f, 1.8f), 30f, "HandsBelt");
            for (int x = -18; x <= 18; x += 9)
            {
                Place(r, "IND_Box_wide_wood", "SortTable", new Vector3(cx + x, 0, 3.6f), 0f, 0.85f, _kk);
                var child = Place(r, "CORE_Char_PlushAlt", "SortedChild", new Vector3(cx + x, 0.85f, 3.6f), 180f, 0.72f, _dark, false);
                if (child != null) { var a = child.GetComponentInChildren<Animator>(); if (a != null) a.enabled = false; }
                Place(r, "IND_Metal_cabinet_1", "HideCabinet", new Vector3(cx + x + 4, 0, -2.8f), 0f, 1.7f, _psx);
            }
            var bossGo = Overseer(r, new Vector3(cx + 6f, 0, 3.2f), "Overseer_Boss_Phase1", false);
            if (bossGo != null)
            {
                bossGo.transform.localScale *= 1.35f;
                var boss = bossGo.AddComponent<OverseerBoss>();
                var gazeGo = new GameObject("InspectionLight"); gazeGo.transform.SetParent(r);
                var gl = gazeGo.AddComponent<Light>();
                gl.type = LightType.Spot; gl.color = new Color(1f, 0.82f, 0.55f);
                gl.intensity = 70f; gl.range = 20f; gl.spotAngle = 36f; gl.shadows = LightShadows.None;
                boss.gazeLight = gl;
            }
            var arena = new GameObject("Stealth_HandsGallery"); arena.transform.SetParent(r);
            var sa = arena.AddComponent<StealthArenaZone>();
            sa.arenaId = "ch2_hands_gallery"; sa.estimatedMinutes = 4f;
        }

        private static void RoomBossArena(Transform r, float cx) // 31 boss phase 2 chase arena
        {
            Conveyor(r, new Vector3(cx, 0.55f, 1.8f), 34f, "ArenaBelt");
            for (int x = -14; x <= 14; x += 7)
            {
                Place(r, "IND_Wall_column", "ArenaPillar", new Vector3(cx + x, 0, 3.6f), 0f, 4.6f, _kk);
                Place(r, "IND_Wall_column", "ArenaPillarS", new Vector3(cx + x, 0, -3.6f), 0f, 4.6f, _kk);
                Place(r, "IND_Bags_1", "ArenaSacks", new Vector3(cx + x + 3, 0, 3.9f), x, 1.3f, _kk);
            }
            Place(r, "IND_Pipes_arch", "ArenaGate", new Vector3(cx + 16f, 0, 0f), 90f, 4.6f, _kk);
            var bossGo = Overseer(r, new Vector3(cx - 12f, 0, 1.6f), "Overseer_Boss", false);
            if (bossGo != null) { bossGo.transform.localScale *= 1.35f; bossGo.AddComponent<OverseerBoss>(); }
            var bpGo = new GameObject("Boss_MultiArmedOverseer"); bpGo.transform.SetParent(r);
            var bp = bpGo.AddComponent<BossPhaseController>();
            bp.bossName = "Multi-Armed Overseer"; bp.phaseCount = 3; bp.estimatedMinutes = 9f;
        }

        [MenuItem("SPIRAL/Ch2 Chapter Audit")]
        public static void ChapterAudit()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch2_Act1.unity", OpenSceneMode.Single);
            for (int i = 2; i <= 4; i++)
                EditorSceneManager.OpenScene($"Assets/Scenes/Ch2_Act{i}.unity", OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch2_chapter_audit.txt")), report.ToTable());
            Debug.Log("[Ch2] CHAPTER AUDIT\n" + report.ToTable());
        }

        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch2Act4");
            railGo.transform.SetParent(_root);
            var spline = railGo.AddComponent<SplineContainer>();
            var s = spline.Spline;
            s.Clear();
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
                string id = $"ch2_act4_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 56f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint
                {
                    id = id, point = go.transform, chapter = 2, act = 4
                });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.11f, 0.12f);
            RenderSettings.fogDensity = 0.007f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.40f, 0.36f);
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


        [MenuItem("SPIRAL/Ch2 Act4 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/ch2_act4"));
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
                File.WriteAllBytes(Path.Combine(dir, $"Ch2_Act4_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch2Act4] captured 8 room screenshots -> " + dir);
        }
    }
}
