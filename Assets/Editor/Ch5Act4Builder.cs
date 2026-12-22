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
    /// <summary>Chapter 5 Act 4 — Furnace Warden Boss (bonus, rooms 25-32).
    /// Furnace Warden melts glass cases and recasts hollow workers.
    /// Ash crawlers hunt low, wind-up dolls patrol, pulleys/steam/gears.
    /// Assets: Kenney Factory Kit CC0 (Factory12), itch PSX Industrial,
    /// HQ conveyor/crates/lantern/doll, Mixamo warden/crawlers, Sketchfab core.
    /// Act quota slice: boss 3 phases (sound-hunting), 1 puzzle, 1 secret; stealth/chases already at chapter max.</summary>
    public static class Ch5Act4Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch5_Act4.unity";
        private static Material _floor, _wall, _ash, _bone, _rust, _dark, _glass, _chalk, _ember, _metal, _soot;
        private static PhysicsMaterial _physStone;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch5 Act4 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch5_Act4_Foundry").transform;
            string[] names = { "Molten Descent", "Silent Rows", "Last Pulley",
                "Bellows Gallery", "Hollow Choir", "Crucible Heart",
                "Furnace Arena", "Mirror Escape" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch5_act4_r{i + 1}"; zone.displayName = names[i];
                zone.chapter = 5; zone.act = 4;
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
                // Foundry practicals: furnace ember + ash-teal fill.
                PracticalLight(room.transform, new Vector3(cx - 6f, 3.0f, 2.6f), new Color(1f, 0.52f, 0.20f), 105f);
                PracticalLight(room.transform, new Vector3(cx + 7f, 2.4f, -2.6f), new Color(1f, 0.75f, 0.45f), 42f);
                PracticalLight(room.transform, new Vector3(cx, 2.2f, -3.4f), new Color(0.50f, 0.75f, 0.80f), 32f);
            }
            RailAndCamera(); Checkpoints(); Mood(); PlacePlayers(); AddToBuildSettings();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch5_act4_audit.txt")), report.ToTable());
            Debug.Log("[Ch5Act4] BUILD DONE\n" + report.ToTable());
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
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys != null) sys.checkpoints.Clear();
        }

        private static Material Mat(string name, string tex, Color tint, bool transparent = false)
        {
            Directory.CreateDirectory("Assets/Materials/Ch5");
            string path = $"Assets/Materials/Ch5/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(tex) : null);
            if (tex != null) m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0.25f); m.SetFloat("_Smoothness", transparent ? 0.85f : 0.35f);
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
            _floor = Mat("Foundry4_Floor", "Assets/Textures/Slice_StoneTiles.png", new Color(0.58f, 0.44f, 0.36f));
            _wall = Mat("Foundry4_Wall", "Assets/Textures/Ch1/TEX_Wall_03.png", new Color(0.64f, 0.50f, 0.39f));
            _ash = Mat("Foundry4_Ash", "Assets/Textures/Quality/stone_albedo.png", new Color(0.58f, 0.55f, 0.52f));
            _bone = Mat("Foundry4_Bone", "Assets/Textures/Quality/bone_albedo.png", new Color(0.74f, 0.68f, 0.56f));
            _soot = Mat("Foundry4_Soot", "Assets/Textures/Quality/stone_albedo.png", new Color(0.22f, 0.19f, 0.17f));
            _metal = Mat("Foundry4_Metal", "Assets/Textures/Ch1/TEX_Metal_01.png", new Color(0.48f, 0.42f, 0.36f));
            _rust = Mat("Foundry4_Rust", "Assets/Textures/Ch1/TEX_Rusty_Metal_01.png", new Color(0.58f, 0.34f, 0.20f));
            _dark = Mat("Foundry4_Silhouette", null, new Color(0.08f, 0.06f, 0.05f));
            _glass = Mat("Foundry4_Glass", null, new Color(0.95f, 0.62f, 0.35f, 0.30f), true);
            _chalk = Mat("Foundry4_Chalk", "Assets/Textures/Ch1/chalk_handprint.png", new Color(0.58f, 0.54f, 0.48f, 0.85f), true);
            _ember = Mat("Foundry4_Ember", null, new Color(0.85f, 0.32f, 0.10f));
            _ember.EnableKeyword("_EMISSION");
            _ember.SetColor("_EmissionColor", new Color(1.6f, 0.45f, 0.10f));
            EditorUtility.SetDirty(_ember);
            _physStone = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/PhysicsMaterials/Stone.physicMaterial");
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static GameObject Place(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, Material mat = null, bool collide = true)
        {
            string path = model.StartsWith("FAC_") ? "Assets/Models/Factory12/" + model.Substring(4) + ".fbx"
                : model.StartsWith("SL_") ? "Assets/Models/Slice2/" + model + ".fbx"
                : model.StartsWith("HQ_") ? "Assets/Models/HQ/" + model + ".fbx"
                : model.StartsWith("CORE_") ? "Assets/Models/Core/" + model + ".fbx"
                : model.StartsWith("MIXAMO_") ? "Assets/Models/Mixamo/" + model + ".fbx"
                : model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch5Act4] missing " + path); return null; }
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
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;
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

        private static void Handprint(Transform parent, Vector3 pos, float rotY)
        {
            var go = Place(parent, "KK_plaque_candles", "ChalkHandprint", pos, rotY, 0.5f, _chalk, false);
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(90f, rotY, 0f);
            go.transform.position = pos + Vector3.up * 0.03f;
        }

        private static void PracticalLight(Transform parent, Vector3 pos, Color color, float intensity)
        {
            var go = new GameObject("PracticalLight");
            go.transform.SetParent(parent); go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = 12f;
            l.shadows = LightShadows.None;
        }

        private static void Shell(Transform room, float cx, int idx)
        {
            for (int x = -30; x <= 30; x += 3)
            {
                Place(room, "IND_Palet_single", "Floor", new Vector3(cx + x, -0.58f, 0f), 0f, 0.62f, _floor);
                Place(room, "IND_Palet_single", "FloorN", new Vector3(cx + x, -0.58f, 3.4f), 90f, 0.62f, _floor);
                Place(room, "IND_Palet_single", "FloorS", new Vector3(cx + x, -0.58f, -3.4f), 270f, 0.62f, _ash);
                Place(room, "IND_Palet_single", "FloorM1", new Vector3(cx + x, -0.58f, 1.7f), 45f, 0.62f, _floor);
                Place(room, "IND_Palet_single", "FloorM2", new Vector3(cx + x, -0.58f, -1.7f), 135f, 0.62f, _floor);
            }
            for (int x = -27; x <= 27; x += 6)
            {
                Place(room, "IND_Wall", "WallN", new Vector3(cx + x, 0f, 5.4f), 0f, 4.8f, _wall);
                Place(room, "IND_Wall_column", "WallColumn", new Vector3(cx + x + 3, 0f, 5.0f), 180f, 4.8f, _soot);
                Place(room, "IND_Concrete_miniwall_long", "WallS", new Vector3(cx + x, 0f, -5.9f), 180f, 0.65f, _soot);
                Place(room, "IND_Pipes_vertical_long", "WallPipe", new Vector3(cx + x - 2, 0f, 4.6f), 180f, 3.6f, _rust);
            }
            Place(room, "IND_Pipes_arch", "EntryArch", new Vector3(cx - 29f, 0f, 0f), 90f, 4.8f, _rust, false);
            Place(room, "IND_Pipes_arch", "ExitArch", new Vector3(cx + 29f, 0f, 0f), 90f, 4.8f, _rust, false);
            for (int x = -24; x <= 24; x += 8)
            {
                Place(room, "IND_Pipes_horizontal_long", "CeilingPipe", new Vector3(cx + x, 3.8f, 1.5f), 90f, 0.8f, _metal, false);
                Place(room, "HQ_Lantern", "FoundryLantern", new Vector3(cx + x + 2, 0f, -3.9f), x * 3, 0.9f, null);
                Place(room, "IND_Barrel_1", "AshBarrel", new Vector3(cx + x - 3, 0f, -4.0f), x, 0.95f, _rust);
            }
            Handprint(room, new Vector3(cx - 9f, 0f, 0.8f), 90f);
            Handprint(room, new Vector3(cx + 2f, 0f, -0.6f), 90f);
            Dress(room, cx, idx);
        }

        private static void Dress(Transform room, float cx, int idx)
        {
            string[] props = { "IND_Metal_cabinet_1", "IND_Cargo_1_close",
                "IND_Box_wood", "IND_Barrel_2", "IND_Generator",
                "IND_Ventilation_1", "IND_Bags_1", "IND_Metal_cabinet_2" };
            Material[] mats = { _metal, _rust, _ash, _soot, _metal, _ash, _ash, _metal };
            var rng = new System.Random(5300 + idx * 41);
            for (int x = -26; x <= 26; x += 5)
            {
                if (x >= -4 && x <= 8) continue;
                int p = rng.Next(props.Length);
                Place(room, props[p], "DressN",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, 3.9f), 180f + rng.Next(40) - 20,
                    1.2f + (float)rng.NextDouble() * 0.9f, mats[p]);
                if (x >= -11 && x <= 8) continue;
                p = rng.Next(props.Length);
                Place(room, props[p], "DressS",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, -4.45f), rng.Next(40) - 20,
                    0.42f + (float)rng.NextDouble() * 0.22f, mats[p]);
            }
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
            Place(r, "IND_Metal_cabinet_1", "SecretCabinet", pos, 0f, 0.55f, _rust);
            if (statue != null)
            {
                var sec = statue.AddComponent<SecretCollectible>();
                sec.secretId = id;
                var trig = statue.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.9f;
            }
        }

        private static GameObject Warden(Transform r, Vector3 pos, string name, bool patrol, float speed = 0.4f)
        {
            // Furnace Warden: hulking silhouette, hunts by sound/heat.
            var o = Place(r, "MIXAMO_Pumpkinhulk_L_Shaw", name, pos, 180f, 3.8f, _dark, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
                if (patrol)
                {
                    var p = o.AddComponent<DollPatrol>();
                    p.pointA = pos + new Vector3(-16f, 0, 0); p.pointB = pos + new Vector3(16f, 0, 0);
                    p.speed = speed; p.pauseSeconds = 2.6f;
                }
                PracticalLight(r, pos + new Vector3(0f, 2.2f, -0.8f), new Color(1f, 0.42f, 0.14f), 18f);
            }
            return o;
        }

        private static GameObject Crawler(Transform r, Vector3 pos, string name, float speed = 0.32f)
        {
            // Ash crawler: low goblin silhouette patrolling the ash rows.
            var o = Place(r, "MIXAMO_goblin_d_shareyko", name, pos, 180f, 1.1f, _soot, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
                var p = o.AddComponent<DollPatrol>();
                p.pointA = pos + new Vector3(-11f, 0, 0); p.pointB = pos + new Vector3(11f, 0, 0);
                p.speed = speed; p.pauseSeconds = 2.2f;
            }
            return o;
        }

        private static GameObject WindUpDoll(Transform r, Vector3 pos, string name, bool patrol)
        {
            var o = Place(r, "SL_HorrorDoll", name, pos, 180f, 1.7f, _ash, false);
            if (o != null && patrol)
            {
                var p = o.AddComponent<DollPatrol>();
                p.pointA = pos + new Vector3(-9f, 0, 0); p.pointB = pos + new Vector3(9f, 0, 0);
                p.speed = 0.28f; p.pauseSeconds = 3.4f;
            }
            // Wind-up key: valve wheel on the doll's back.
            Place(r, "CORE_Prop_Valve", name + "_Key", pos + new Vector3(0f, 0.9f, 0.45f), 180f, 0.55f, _metal, false);
            return o;
        }

        private static void Stealth(Transform r, string id, float mins)
        {
            var a = new GameObject("Stealth_" + id); a.transform.SetParent(r);
            var sa = a.AddComponent<StealthArenaZone>(); sa.arenaId = id; sa.estimatedMinutes = mins;
        }

        private static void ValveGate(Transform r, float cx, string wheelName, string puzzleId, float wheelX, float wheelZ)
        {
            var winch = Place(r, "FAC_pipe-large-valve", wheelName, new Vector3(cx + wheelX, 0f, wheelZ), 180f, 1.6f, _rust);
            var gate = Place(r, "KK_fence_gate", wheelName + "_Gate", new Vector3(cx + 12f, 0, 0f), 90f, 2.8f, _soot);
            if (winch != null && gate != null)
            {
                var v = winch.AddComponent<ValveInteractable>();
                v.wheel = winch.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 2.6f, 0f); v.turnDegrees = 720f;
            }
            Puzzle(r, puzzleId, 3, 3.5f);
        }

        private static void Gear(Transform r, Vector3 pos, float size, string name)
        {
            var g = Place(r, "FAC_cog-a", name, pos, 0f, size, _rust, false);
            if (g != null)
            {
                var b = BoundsOf(g);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                g.transform.localScale *= size / Mathf.Max(0.01f, maxDim);
                g.transform.rotation = Quaternion.Euler(90f, 0f, 15f);
                b = BoundsOf(g);
                g.transform.position += new Vector3(pos.x - b.center.x,
                    pos.y + size * 0.5f - b.center.y, pos.z - b.center.z);
            }
        }

        private static void Pullback(Transform r, float cx, float extra, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(r);
            go.transform.position = new Vector3(cx, 1f, 0f);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true;
            col.size = new Vector3(30f, 4f, 8f);
            var zone = go.AddComponent<CameraPullbackZone>(); zone.extraDistance = extra;
        }

        private static void MachineRow(Transform r, float cx, float z, int count, float spacing)
        {
            string[] machines = { "FAC_machine", "FAC_hopper-high-square", "FAC_machine-fortified", "FAC_scanner-high" };
            for (int i = 0; i < count; i++)
            {
                float x = cx - (count - 1) * spacing / 2f + i * spacing;
                Place(r, machines[i % machines.Length], "FoundryMachine",
                    new Vector3(x, 0, z), z > 0 ? 180f : 0f, 2.6f, i % 2 == 0 ? _metal : _rust);
                Place(r, "IND_Barrel_3", "SlagBarrel", new Vector3(x + spacing * 0.42f, 0, z), 180f, 0.95f, _soot);
            }
        }

        private static void Room1(Transform r, float cx) // molten descent, warden far
        {
            Pullback(r, cx, 2.5f, "Pullback_Entry");
            MachineRow(r, cx, 3.6f, 5, 8f);
            Place(r, "IND_Cooling_tower", "FurnaceStack", new Vector3(cx - 18f, 0, 4.2f), 180f, 5.2f, _rust, false);
            Place(r, "HQ_Conveyor", "CaseConveyor", new Vector3(cx + 8f, 0.2f, -3.8f), 90f, 1.0f, _metal);
            for (int i = 0; i < 4; i++)
            {
                float x = cx + 2f + i * 7f;
                Place(r, "HQ_Coffin", "GlassCaseToMelt", new Vector3(x, 0.7f, -3.8f), 90f, 1.1f, _ash, false);
                Handprint(r, new Vector3(x + 1f, 0f, 0.9f), 90f);
            }
            Gear(r, new Vector3(cx + 20f, 0f, 3.7f), 3.0f, "DescentGear");
            Warden(r, new Vector3(cx + 22f, 0, 2.4f), "FurnaceWarden_Descent", false);
            WindUpDoll(r, new Vector3(cx - 21f, 0, -3.4f), "WindUpDoll_Descent", false);
        }
        private static void Room2(Transform r, float cx) // silent rows + secret (no stealth marker: at max)
        {
            MachineRow(r, cx, 3.8f, 4, 10f);
            for (int i = 0; i < 6; i++)
            {
                float x = cx - 20f + i * 8f;
                Place(r, "IND_Bags_1", "AshPile", new Vector3(x, 0, -2.4f), i * 37f, 0.9f, _ash);
                Place(r, "HQ_Coffin", "SilentCase", new Vector3(x + 3f, 0, 1.8f), 90f, 1.5f, _ash, false);
                Handprint(r, new Vector3(x + 1f, 0f, -0.6f), 90f);
            }
            Crawler(r, new Vector3(cx + 10f, 0, -1.2f), "AshCrawler_Silent", 0.26f);
            Place(r, "KK_fence_broken", "SecretFence", new Vector3(cx - 22f, 0, 3.2f), -25f, 1.6f, _metal, false);
            Secret(r, new Vector3(cx - 23f, 0, 3.7f), "ch5_act4_spiral_statue_silent_rows");
        }
        private static void Room3(Transform r, float cx) // last pulley, the act's one puzzle
        {
            Place(r, "IND_Pipes_arch", "PulleyArch", new Vector3(cx + 2f, 0, 0.6f), 90f, 5.0f, _rust, false);
            Place(r, "IND_Pipes_arch", "PulleyArch2", new Vector3(cx + 6f, 0, 0.6f), 90f, 5.0f, _soot, false);
            Gear(r, new Vector3(cx, 3.4f, 0.6f), 1.6f, "PulleyGearL");
            Gear(r, new Vector3(cx + 4f, 3.4f, 0.6f), 1.6f, "PulleyGearR");
            Gear(r, new Vector3(cx + 6f, 3.6f, 0.6f), 2.0f, "PulleyGearBig");
            Place(r, "KK_fence", "PulleyCage", new Vector3(cx + 2f, 1.1f, 0.6f), 0f, 2.2f, _metal, false);
            WindUpDoll(r, new Vector3(cx + 2f, 1.15f, 0.6f), "CagedHollowDoll", false);
            MachineRow(r, cx, 3.8f, 4, 10f);
            ValveGate(r, cx, "LastPulleyValve", "ch5_last_pulley", -15f, 3.2f);
        }
        private static void Room4(Transform r, float cx) // bellows gallery, wind-up rows
        {
            for (int i = 0; i < 5; i++)
            {
                float x = cx - 18f + i * 9f;
                WindUpDoll(r, new Vector3(x, 0, 3.4f), "GalleryDoll_" + i, false);
                Place(r, "IND_Ventilation_2", "BellowsVent", new Vector3(x + 3f, 0, -3.2f), 0f, 1.9f, _metal);
                PracticalLight(r, new Vector3(x + 3f, 1.7f, -2.6f), new Color(1f, 0.55f, 0.25f), 14f);
            }
            WindUpDoll(r, new Vector3(cx - 6f, 0, 0.4f), "WindUpPatrol_A", true);
            WindUpDoll(r, new Vector3(cx + 10f, 0, -0.8f), "WindUpPatrol_B", true);
            Gear(r, new Vector3(cx + 21f, 0f, 3.6f), 2.6f, "GalleryGear");
        }
        private static void Room5(Transform r, float cx) // hollow choir, recast workers
        {
            MachineRow(r, cx, 3.8f, 5, 9f);
            for (int i = 0; i < 6; i++)
            {
                float x = cx - 20f + i * 8f;
                WindUpDoll(r, new Vector3(x, 0, -3.3f), "HollowWorker_" + i, false);
                Place(r, "HQ_CratesBarrels", "ChoirCrates", new Vector3(x + 3f, 0, 1.6f), i * 23f, 1.4f, _rust);
                Handprint(r, new Vector3(x + 1f, 0f, -0.8f), 90f);
            }
            Crawler(r, new Vector3(cx + 14f, 0, 0.6f), "AshCrawler_Choir", 0.28f);
            Gear(r, new Vector3(cx - 23f, 0f, 3.6f), 2.4f, "ChoirGear");
        }
        private static void Room6(Transform r, float cx) // crucible heart, gears and pots
        {
            Gear(r, new Vector3(cx - 8f, 0f, 3.8f), 3.4f, "HeartGearNorth");
            Gear(r, new Vector3(cx - 8f, 0f, -3.8f), 3.4f, "HeartGearSouth");
            Gear(r, new Vector3(cx + 2f, 0f, 3.8f), 2.2f, "HeartGearNorthSmall");
            Gear(r, new Vector3(cx + 2f, 0f, -3.8f), 2.2f, "HeartGearSouthSmall");
            Place(r, "IND_Liquid_reservoir_2", "CruciblePotN", new Vector3(cx + 14f, 0, 3.2f), 180f, 2.6f, _rust, false);
            Place(r, "IND_Liquid_reservoir_2", "CruciblePotS", new Vector3(cx + 14f, 0, -3.2f), 0f, 2.6f, _rust, false);
            Place(r, "IND_Cooling_tower", "HeartStack", new Vector3(cx + 20f, 0, 4.0f), 180f, 5.4f, _rust, false);
            PracticalLight(r, new Vector3(cx + 14f, 2.4f, 0f), new Color(1f, 0.40f, 0.12f), 44f);
            Warden(r, new Vector3(cx - 20f, 0, 2.6f), "FurnaceWarden_Heart", false);
        }
        private static void Room7(Transform r, float cx) // furnace arena, boss phases 1-2 sound hunt
        {
            Pullback(r, cx, 4f, "Pullback_BossReveal");
            Place(r, "IND_Cooling_tower", "ArenaStack", new Vector3(cx + 19f, 0, 3.9f), 180f, 5.8f, _rust, false);
            Place(r, "IND_Liquid_reservoir_2", "ArenaFurnace", new Vector3(cx + 16f, 0, 0.6f), 180f, 2.6f, _rust, false);
            PracticalLight(r, new Vector3(cx + 16f, 2.6f, 0f), new Color(1f, 0.42f, 0.14f), 52f);
            MachineRow(r, cx - 14f, 3.8f, 3, 9f);
            for (int i = 0; i < 4; i++)
            {
                float x = cx - 18f + i * 9f;
                Place(r, "HQ_Coffin", "ArenaCase", new Vector3(x, 0, -3.5f), 90f, 1.6f, _ash, false);
                Place(r, "IND_Bags_1", "ArenaAshPile", new Vector3(x + 4f, 0, -2.6f), i * 41f, 0.85f, _ash);
                Handprint(r, new Vector3(x + 1f, 0f, -0.8f), 90f);
            }
            Gear(r, new Vector3(cx + 4f, 0f, 3.8f), 3.0f, "ArenaGear");
            WindUpDoll(r, new Vector3(cx - 22f, 0, -3.4f), "WindUpDoll_ArenaEdge", false);
            var bossGo = Warden(r, new Vector3(cx + 10f, 0, 1.8f), "FurnaceWarden_Boss", false);
            if (bossGo != null)
            {
                bossGo.transform.localScale *= 1.25f;
                var boss = bossGo.AddComponent<FurnaceWardenBoss>();
                var furnace = GameObject.Find("ArenaFurnace");
                if (furnace != null) boss.furnacePoint = furnace.transform;
            }
            var bpGo = new GameObject("Boss_FurnaceWarden"); bpGo.transform.SetParent(r);
            var bp = bpGo.AddComponent<BossPhaseController>();
            bp.bossName = "Furnace Warden"; bp.phaseCount = 3; bp.estimatedMinutes = 7f;
        }
        private static void Room8(Transform r, float cx) // mirror escape, boss phase 3 furnace lure
        {
            Pullback(r, cx, 2f, "Pullback_Mirror");
            MachineRow(r, cx - 12f, 3.8f, 3, 9f);
            Gear(r, new Vector3(cx + 10f, 0f, 3.8f), 2.6f, "MirrorGear");
            Gear(r, new Vector3(cx + 4f, 0f, -3.8f), 2.0f, "MirrorGearSmall");
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorExit_Ch5Act4", new Vector3(cx + 16f, 0, 0f), -90f, 3.2f, null);
            if (mirror != null)
            {
                mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f);
                mirror.transform.position = new Vector3(cx + 16f, 1.6f, 0f);
                var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                if (silver != null) foreach (var rend in mirror.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial = silver;
                var bossGo = GameObject.Find("FurnaceWarden_Boss");
                if (bossGo != null) { var boss = bossGo.GetComponent<FurnaceWardenBoss>(); if (boss != null) boss.mirrorPoint = mirror.transform; }
            }
            PracticalLight(r, new Vector3(cx + 15f, 1.8f, 0f), new Color(0.65f, 0.90f, 1f), 24f);
            Handprint(r, new Vector3(cx + 13.5f, 0f, 0.18f), 90f);
            Handprint(r, new Vector3(cx + 12.6f, 0f, -0.5f), 90f);
            WindUpDoll(r, new Vector3(cx + 2f, 0, -3.4f), "WindUpDoll_Mirror", false);
        }

        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch5Act4");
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
                dio.baseDistance = 6.2f; dio.minDistance = 4.8f; dio.maxDistance = 11f;
                dio.offsetDirection = new Vector3(-0.22f, 0.20f, -1f);
                dio.interiorMaxAbsZ = 3.9f; dio.interiorMaxY = 2.05f; dio.lookHeight = 0.58f;
                var cam = camGo.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.05f, 0.02f, 0.01f); cam.nearClipPlane = 0.08f;
                    if (camGo.GetComponent<CameraOcclusionFade>() == null) camGo.AddComponent<CameraOcclusionFade>();
                }
            }
        }

        private static void Checkpoints()
        {
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys == null) { var go = new GameObject("CheckpointSystem"); sys = go.AddComponent<CheckpointSystem>(); }
            sys.checkpoints.Clear();
            foreach (int i in new[] { 0, 2, 4, 6, 7 })
            {
                string id = $"ch5_act4_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 56f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint { id = id, point = go.transform, chapter = 5, act = 4 });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.13f, 0.06f, 0.04f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.54f, 0.38f, 0.28f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(1f, 0.72f, 0.48f); l.intensity = 1.35f; }
        }

        private static void PlacePlayers()
        {
            var archer = GameObject.Find("Archer"); var tink = GameObject.Find("Tinkerer");
            if (archer != null) { archer.transform.position = new Vector3(-10.62f, 0.05f, 0.95f); archer.transform.rotation = Quaternion.Euler(0, 90, 0); }
            if (tink != null) { tink.transform.position = new Vector3(-10f, 0.05f, 0.55f); tink.transform.rotation = Quaternion.Euler(0, 90, 0); }
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        [MenuItem("SPIRAL/Ch5 Act4 Build Capture")]
        public static void BuildCapture() { Build(); CaptureRooms(); }


        [MenuItem("SPIRAL/Ch5 Audit Chapter")]
        public static void AuditChapter()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch5_Act1.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch5_Act2.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch5_Act3.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch5_cumulative_audit.txt")), report.ToTable());
            Debug.Log("[Ch5Act4] CHAPTER AUDIT\n" + report.ToTable());
        }

        [MenuItem("SPIRAL/Ch5 Act4 Build Capture Audit")]
        public static void BuildCaptureAudit() { Build(); CaptureRooms(); AuditChapter(); }

        [MenuItem("SPIRAL/Ch5 Act4 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/slice_ch5_v23"));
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
                cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Ch5_Act4_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch5Act4] captured 8 room screenshots -> " + dir);
        }
    }
}
