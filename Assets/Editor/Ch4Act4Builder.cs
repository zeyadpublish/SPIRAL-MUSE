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
    /// <summary>Chapter 4 Act 4 — Abandoned Institute: Hypnotist boss
    /// (8 rooms, rooms 25-32). Elongated Hypnotist erases memory of home;
    /// boss 3 phases (pendulum gaze / name hunt / mirror lure), mirror escape.
    /// Assets: CGTrader Abandoned Hospital F07 FBX (atlaskits, Royalty Free),
    /// itch Modular Hospital textures (Madduck), HQ hospital bed (tris.blend
    /// CC BY) + wheelchair (IZaRTaX CC BY), Mixamo nurses/hypnotist, Sketchfab core.
    /// 1 puzzle, 1 secret, boss 3 phases (chapter quota completion).</summary>
    public static class Ch4Act4Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch4_Act4.unity";
        private static Material _floor, _wall, _mint, _bone, _rust, _dark, _glass, _chalk, _curtain, _metal, _sheet;
        private static PhysicsMaterial _physStone;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch4 Act4 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch4_Act4_Institute").transform;
            string[] names = { "Memory Ward", "Pendulum Hall", "Name Vault",
                "Twin Mirror Valves", "Nurse Gallery", "Erasure Theatre",
                "Hypnotist Arena", "Mirror Escape" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                var room = new GameObject($"Room{i + 25}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch4_act4_r{i + 25}"; zone.displayName = names[i];
                zone.chapter = 4; zone.act = 4;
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
                // Cold institute practicals: sickly mint + one warm practical.
                PracticalLight(room.transform, new Vector3(cx - 6f, 3.0f, 2.6f), new Color(0.55f, 0.85f, 0.95f), 34f);
                PracticalLight(room.transform, new Vector3(cx + 7f, 2.4f, -2.6f), new Color(1f, 0.72f, 0.45f), 20f);
                PracticalLight(room.transform, new Vector3(cx, 2.2f, -3.4f), new Color(0.55f, 0.85f, 0.78f), 18f);
            }
            RailAndCamera(); Checkpoints(); Mood(); PlacePlayers(); AddToBuildSettings();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch4_act4_audit.txt")), report.ToTable());
            Debug.Log("[Ch4Act4] BUILD DONE\n" + report.ToTable());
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
            Directory.CreateDirectory("Assets/Materials/Ch4");
            string path = $"Assets/Materials/Ch4/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(tex) : null);
            if (tex != null) m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", transparent ? 0.85f : 0.2f);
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
            _floor = Mat("Inst_Floor", "Assets/Textures/Slice_StoneTiles.png", new Color(0.38f, 0.50f, 0.52f));
            _wall = Mat("Inst_Wall", "Assets/Textures/Ch4/Walls_1_BaseColor.png", new Color(0.46f, 0.58f, 0.60f));
            _mint = Mat("Inst_Mint", "Assets/Textures/Quality/stone_albedo.png", new Color(0.34f, 0.52f, 0.55f));
            _bone = Mat("Inst_Bone", "Assets/Textures/Quality/bone_albedo.png", new Color(0.62f, 0.60f, 0.52f));
            _sheet = Mat("Inst_Sheet", "Assets/Textures/Ch4/bed_BaseColor.png", new Color(0.42f, 0.46f, 0.44f));
            _curtain = Mat("Inst_Curtain", "Assets/Textures/Quality/stone_albedo.png", new Color(0.28f, 0.44f, 0.48f));
            _metal = Mat("Inst_Metal", "Assets/Textures/Quality/metal_albedo.png", new Color(0.45f, 0.50f, 0.50f));
            _rust = Mat("Inst_Rust", "Assets/Textures/Ch1/TEX_Rusty_Metal_01.png", new Color(0.50f, 0.38f, 0.30f));
            _dark = Mat("Inst_Silhouette", null, new Color(0.06f, 0.08f, 0.08f));
            _glass = Mat("Inst_Glass", null, new Color(0.60f, 0.85f, 0.82f, 0.32f), true);
            _chalk = Mat("Inst_Chalk", "Assets/Textures/Ch1/chalk_handprint.png", new Color(0.55f, 0.55f, 0.50f, 0.85f), true);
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
            string path = model.StartsWith("H16_") ? "Assets/Models/Hospital16/" + model + ".fbx"
                : model.StartsWith("HQ_") ? "Assets/Models/HQ/" + model + ".fbx"
                : model.StartsWith("CORE_") ? "Assets/Models/Core/" + model + ".fbx"
                : model.StartsWith("MIXAMO_") ? "Assets/Models/Mixamo/" + model + ".fbx"
                : model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch4Act4] missing " + path); return null; }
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
                Place(room, "IND_Palet_single", "FloorS", new Vector3(cx + x, -0.58f, -3.4f), 270f, 0.62f, _mint);
                Place(room, "IND_Palet_single", "FloorM1", new Vector3(cx + x, -0.58f, 1.7f), 45f, 0.62f, _floor);
                Place(room, "IND_Palet_single", "FloorM2", new Vector3(cx + x, -0.58f, -1.7f), 135f, 0.62f, _floor);
            }
            // Institute walls: modular-hospital textured PSX walls + ward doors.
            for (int x = -27; x <= 27; x += 6)
            {
                Place(room, "PSX_Wall_01", "WallN", new Vector3(cx + x, 0f, 5.2f), 0f, 4.6f, _wall);
                Place(room, "PSX_Wall_02", "WallN2", new Vector3(cx + x + 3, 0f, 5.6f), 180f, 4.6f, _mint);
                Place(room, "PSX_Wall_Half", "WallS", new Vector3(cx + x, 0f, -5.4f), 180f, 2.2f, _wall);
                Place(room, "H16_Door_Leaf_Hospital_Vision_0m86", "WardDoorN", new Vector3(cx + x + 2, 0f, 4.7f), 180f, 2.6f, _mint);
                Place(room, "H16_Radiator_Cast_Iron_1m2", "Radiator", new Vector3(cx + x - 2, 0f, 4.55f), 180f, 0.9f, _rust);
            }
            Place(room, "H16_Arch_corridor", "EntryArch", new Vector3(cx - 29f, 0f, 0f), 90f, 4.8f, _wall, false);
            Place(room, "H16_Arch_ward", "ExitArch", new Vector3(cx + 29f, 0f, 0f), 90f, 4.8f, _wall, false);
            for (int x = -24; x <= 24; x += 8)
            {
                Place(room, "H16_Light_Troffer_2x4_Flicker", "CeilingLight", new Vector3(cx + x, 3.9f, 0f), 0f, 0.35f, _bone, false);
                Place(room, "H16_Papers_Scattered_Floor", "Papers", new Vector3(cx + x + 2, 0.02f, -2.8f), x * 3, 0.18f, _bone, false);
                Place(room, "H16_Bin_Pedal_Clinical", "ClinicalBin", new Vector3(cx + x - 3, 0f, -3.9f), x, 0.8f, _metal);
            }
            Handprint(room, new Vector3(cx - 9f, 0f, 0.8f), 90f);
            Handprint(room, new Vector3(cx + 2f, 0f, -0.6f), 90f);
            Dress(room, cx, idx);
        }

        private static void Dress(Transform room, float cx, int idx)
        {
            string[] props = { "H16_Cart_Linen_Hamper", "H16_Cart_Linen_Hamper",
                "H16_Chair_Stacking_Grey_Steel", "H16_Box_Medical_Supply_Stack_Open",
                "H16_Table_Overbed", "H16_Cart_Linen_Hamper",
                "H16_Cabinet_Instrument_Stainless_1m2_Looted", "H16_Chair_Stacking_Grey_Steel_Toppled" };
            Material[] mats = { _curtain, _mint, _metal, _bone, _metal, _sheet, _metal, _metal };
            var rng = new System.Random(4200 + idx * 41);
            for (int x = -26; x <= 26; x += 5)
            {
                if (x >= -4 && x <= 8) continue;
                int p = rng.Next(props.Length);
                Place(room, props[p], "DressN",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, 3.7f), 180f + rng.Next(40) - 20,
                    1.2f + (float)rng.NextDouble() * 0.9f, mats[p]);
                if (x >= -11 && x <= 8) continue;
                p = rng.Next(props.Length);
                Place(room, props[p], "DressS",
                    new Vector3(cx + x + (float)rng.NextDouble() * 2f, 0, -4.35f), rng.Next(40) - 20,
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
            Place(r, "H16_Locker_Bedside_Ward", "SecretLocker", pos, 0f, 0.55f, _mint);
            if (statue != null)
            {
                var sec = statue.AddComponent<SecretCollectible>();
                sec.secretId = id;
                var trig = statue.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.9f;
            }
        }

        private static GameObject Nurse(Transform r, Vector3 pos, string name, bool patrol, float speed = 0.4f)
        {
            // Blind nurse: elongated pale figure, hunts by sound (patrol + scan pauses).
            var o = Place(r, "MIXAMO_Zombiegirl_W_Kurniawan", name, pos, 180f, 2.5f, _dark, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Walk", 0, 0.2f); }
                if (patrol)
                {
                    var p = o.AddComponent<DollPatrol>();
                    p.pointA = pos + new Vector3(-13f, 0, 0); p.pointB = pos + new Vector3(13f, 0, 0);
                    p.speed = speed; p.pauseSeconds = 3.2f;
                }
            }
            return o;
        }

        private static GameObject Hypnotist(Transform r, Vector3 pos, string name)
        {
            var o = Place(r, "MIXAMO_Parasite_L_Starkie", name, pos, 180f, 3.6f, _dark, false);
            if (o != null)
            {
                var anim = o.GetComponentInChildren<Animator>();
                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
                if (anim != null && ctrl != null) { anim.runtimeAnimatorController = ctrl; anim.Play("Idle", 0, 0.2f); }
            }
            return o;
        }

        private static void Stealth(Transform r, string id, float mins)
        {
            var a = new GameObject("Stealth_" + id); a.transform.SetParent(r);
            var sa = a.AddComponent<StealthArenaZone>(); sa.arenaId = id; sa.estimatedMinutes = mins;
        }

        private static void ValveGate(Transform r, float cx, string wheelName, string puzzleId, float wheelX, float wheelZ)
        {
            var winch = Place(r, "CORE_Prop_Valve", wheelName, new Vector3(cx + wheelX, 0.4f, wheelZ), 180f, 1.1f, null);
            var gate = Place(r, "H16_Screen_Curtain_Ward_Mobile_Torn", wheelName + "_Gate", new Vector3(cx + 12f, 0, 0f), 90f, 2.6f, _curtain);
            if (gate != null) gate.transform.localScale = new Vector3(gate.transform.localScale.x * 1.6f, gate.transform.localScale.y, gate.transform.localScale.z);
            if (winch != null && gate != null)
            {
                var v = winch.AddComponent<ValveInteractable>();
                v.wheel = winch.transform; v.gate = gate.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.8f); v.turnDegrees = 720f;
            }
            Puzzle(r, puzzleId, 3, 3.5f);
        }

        private static void Pullback(Transform r, float cx, float extra, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(r);
            go.transform.position = new Vector3(cx, 1f, 0f);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true;
            col.size = new Vector3(30f, 4f, 8f);
            var zone = go.AddComponent<CameraPullbackZone>(); zone.extraDistance = extra;
        }

        private static void BedRow(Transform r, float cx, float z, int count, float spacing, bool hq)
        {
            for (int i = 0; i < count; i++)
            {
                float x = cx - (count - 1) * spacing / 2f + i * spacing;
                if (hq && i % 2 == 0)
                    Place(r, "HQ_HospitalBed", "HQBed", new Vector3(x, 0, z), z > 0 ? 180f : 0f, 1.35f, null);
                else
                    Place(r, i % 2 == 0 ? "H16_Bed_Hospital_Ward_Bare" : "H16_Bed_ICU_Electric_Stripped",
                        "WardBed", new Vector3(x, 0, z), z > 0 ? 180f : 0f, 1.25f, _sheet);
                Place(r, "H16_Locker_Bedside_Ward", "BedsideLocker", new Vector3(x + spacing * 0.42f, 0, z), 180f, 0.85f, _mint);
                
            }
        }

        private static void Room1(Transform r, float cx) // memory ward entry
        {
            Pullback(r, cx, 2.5f, "Pullback_Entry");
            BedRow(r, cx, 3.3f, 6, 6.4f, true);
            BedRow(r, cx + 3f, -3.5f, 5, 6.4f, false);
            for (int i = 0; i < 5; i++)
            {
                float x = cx - 18f + i * 9f;
                Handprint(r, new Vector3(x + 1f, 0f, 0.9f), 90f);
                Place(r, "H16_Clock_Wall_Ward_Stopped", "StoppedClock", new Vector3(x + 4f, 2.6f, 4.6f), 180f, 0.7f, _bone, false);
            }
            Place(r, "H16_Sign_Wall_Ward_4", "MemorySign", new Vector3(cx, 2.0f, 4.6f), 180f, 1.0f, _bone, false);
            Hypnotist(r, new Vector3(cx + 20f, 0, 3.8f), "Hypnotist_MemoryWard");
            Nurse(r, new Vector3(cx - 14f, 0, -3.6f), "Nurse_MemoryWard", false);
        }
        private static void Room2(Transform r, float cx) // pendulum hall
        {
            for (int i = 0; i < 4; i++)
            {
                float x = cx - 18f + i * 11f;
                var m = Place(r, "CORE_Prop_MirrorPortal", "PendulumMirror", new Vector3(x, 0, 3.9f), 180f, 3.0f, null, false);
                if (m != null) { var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                    if (silver != null) foreach (var rend in m.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial = silver; }
                Place(r, "H16_Stand_IV_Four_Hook_Empty", "PendulumStand", new Vector3(x + 4f, 0, 0.6f), i * 40f, 2.2f, _metal);
                Place(r, "H16_Cabinet_Instrument_Stainless_1m2_Looted", "PendulumCabinet", new Vector3(x + 6f, 0, -3.6f), 0f, 1.9f, _metal);
            }
            var beamGo = new GameObject("PendulumBeam"); beamGo.transform.SetParent(r);
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot; beam.color = new Color(0.82f, 0.88f, 1f);
            beam.intensity = 120f; beam.range = 24f; beam.spotAngle = 20f; beam.shadows = LightShadows.None;
            beamGo.transform.position = new Vector3(cx, 4.0f, 1.8f);
            beamGo.transform.LookAt(new Vector3(cx - 6f, 0.2f, -0.6f));
            Hypnotist(r, new Vector3(cx + 19f, 0, 3.8f), "Hypnotist_PendulumHall");
        }
        private static void Room3(Transform r, float cx) // name vault + secret
        {
            for (int i = 0; i < 6; i++)
            {
                float x = cx - 20f + i * 8f;
                Place(r, "H16_Locker_Bedside_Ward", "NameLocker", new Vector3(x, 0, 3.9f), 180f, 1.7f, _mint);
                Place(r, "H16_Box_Medical_Supply_Stack_Open", "NameBox", new Vector3(x + 3f, 0, -3.5f), i * 27f, 0.9f, _bone);
                Handprint(r, new Vector3(x + 1f, 0f, -0.8f), 90f);
            }
            Place(r, "H16_Counter_Nurse_Station_L_3m2_Ransacked", "VaultCounter", new Vector3(cx, 0, 3.2f), 180f, 1.4f, _mint);
            Nurse(r, new Vector3(cx + 16f, 0, -3.4f), "Nurse_NameVault", false);
            Place(r, "H16_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "SecretCurtain", new Vector3(cx - 20f, 0.6f, -3.2f), 90f, 2.6f, _curtain, false);
            Secret(r, new Vector3(cx - 22f, 0, -3.6f), "ch4_act4_spiral_statue_name_vault");
        }
        private static void Room4(Transform r, float cx) // twin mirror valves: the act's one puzzle
        {
            for (int i = 0; i < 3; i++)
            {
                float x = cx - 14f + i * 12f;
                var m = Place(r, "CORE_Prop_MirrorPortal", "ValveMirror", new Vector3(x, 0, 3.9f), 180f, 2.8f, null, false);
                if (m != null) { var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                    if (silver != null) foreach (var rend in m.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial = silver; }
                Place(r, "H16_Trolley_Instrument_Stainless_Empty", "ValveTrolley", new Vector3(x + 4f, 0, -3.4f), 0f, 1.1f, _metal);
            }
            // Split-path co-op: north valve (Ren) + south valve (Mira) feed one gate.
            ValveGate(r, cx, "TwinMirrorValveNorth", "ch4_twin_mirror_valves", -13f, 3.4f);
            var south = Place(r, "CORE_Prop_Valve", "TwinMirrorValveSouth", new Vector3(cx - 13f, 0.4f, -3.4f), 0f, 1.1f, null);
            if (south != null)
            {
                var gate = GameObject.Find("TwinMirrorValveNorth_Gate");
                var v = south.AddComponent<ValveInteractable>();
                v.wheel = south.transform; v.gate = gate != null ? gate.transform : south.transform;
                v.gateOpenOffset = new Vector3(0f, 0f, 3.8f); v.turnDegrees = 720f;
            }
            Hypnotist(r, new Vector3(cx + 19f, 0, 3.8f), "Hypnotist_TwinValves");
        }
        private static void Room5(Transform r, float cx) // nurse gallery
        {
            BedRow(r, cx, 3.3f, 6, 6.4f, false);
            for (int x = -18; x <= 18; x += 9)
                Place(r, "H16_Screen_Curtain_Ward_Mobile_Torn", "GalleryScreen", new Vector3(cx + x, 0, -2.0f), x * 2, 2.0f, _curtain);
            Nurse(r, new Vector3(cx - 12f, 0, 0.6f), "Nurse_GalleryA", true, 0.34f);
            Nurse(r, new Vector3(cx + 10f, 0, -0.8f), "Nurse_GalleryB", true, 0.30f);
            Place(r, "HQ_Wheelchair", "GalleryWheelchair", new Vector3(cx + 18f, 0, -3.2f), 35f, 1.1f, null);
        }
        private static void Room6(Transform r, float cx) // erasure theatre
        {
            for (int i = 0; i < 5; i++)
            {
                float x = cx - 18f + i * 9f;
                Place(r, "H16_Seating_Beam_Hospital_Teal_5_Vandalised", "TheatreSeats", new Vector3(x, 0, 3.4f), 180f, 0.9f, _mint);
                Place(r, "H16_Monitor_Patient_Stand_Dead", "TheatreMonitor", new Vector3(x + 3f, 0, -3.6f), 0f, 1.7f, _dark);
                Handprint(r, new Vector3(x + 1f, 0f, 0.9f), 90f);
            }
            for (int i = 0; i < 3; i++)
                Place(r, "H16_Bed_ICU_Electric_Stripped", "TheatreTable", new Vector3(cx - 12f + i * 11f, 0, 0.8f), 90f, 1.3f, _sheet);
            Hypnotist(r, new Vector3(cx + 8f, 0, 2.6f), "Hypnotist_ErasureTheatre");
            PracticalLight(r, new Vector3(cx + 8f, 3.4f, 1.6f), new Color(0.75f, 0.82f, 1f), 22f);
        }
        private static void Room7(Transform r, float cx) // hypnotist arena, boss phases 1-2
        {
            Pullback(r, cx, 4f, "Pullback_BossReveal");
            BedRow(r, cx - 6f, 3.5f, 5, 6.4f, true);
            BedRow(r, cx - 6f, -3.6f, 5, 6.4f, false);
            for (int i = 0; i < 3; i++)
            {
                float x = cx - 14f + i * 12f;
                var m = Place(r, "CORE_Prop_MirrorPortal", "ArenaMirror", new Vector3(x, 0, 4.1f), 180f, 3.1f, null, false);
                if (m != null) { var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                    if (silver != null) foreach (var rend in m.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial = silver; }
            }
            Place(r, "H16_Counter_Nurse_Station_L_3m2_Ransacked", "ArenaCounter", new Vector3(cx + 18f, 0, -3.4f), 0f, 1.4f, _mint);
            Nurse(r, new Vector3(cx - 20f, 0, -3.4f), "Nurse_ArenaEdge", false);
            var bossGo = Hypnotist(r, new Vector3(cx + 13f, 0, 2.2f), "Hypnotist_Boss");
            if (bossGo != null)
            {
                bossGo.transform.localScale *= 1.3f;
                var boss = bossGo.AddComponent<HypnotistBoss>();
                var spotGo = new GameObject("HypnotistGazeSpotlight");
                spotGo.transform.SetParent(r);
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot; spot.color = new Color(0.80f, 0.88f, 1f);
                spot.intensity = 130f; spot.range = 26f; spot.enabled = false; // StartPhase(1) enables spot.spotAngle = 24f;
                spot.shadows = LightShadows.None;
                boss.gazeSpotlight = spot;
                boss.pendulumPoint = bossGo.transform;
            }
            var bpGo = new GameObject("Boss_ElongatedHypnotist"); bpGo.transform.SetParent(r);
            var bp = bpGo.AddComponent<BossPhaseController>();
            bp.bossName = "Elongated Hypnotist"; bp.phaseCount = 3; bp.estimatedMinutes = 7f;
            PracticalLight(r, new Vector3(cx + 9f, 3.6f, 0.4f), new Color(0.72f, 0.82f, 1f), 14f);
        }
        private static void Room8(Transform r, float cx) // mirror escape, boss phase 3 lure
        {
            Pullback(r, cx, 2f, "Pullback_Mirror");
            BedRow(r, cx - 10f, 3.3f, 4, 6.4f, true);
            BedRow(r, cx - 10f, -3.5f, 4, 6.4f, false);
            var mirror = Place(r, "CORE_Prop_MirrorPortal", "MirrorExit_Ch4Act4", new Vector3(cx + 16f, 0, 0f), -90f, 3.2f, null);
            if (mirror != null)
            {
                mirror.transform.rotation = Quaternion.Euler(-90f, -90f, 0f);
                mirror.transform.position = new Vector3(cx + 16f, 1.6f, 0f);
                var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                if (silver != null) foreach (var rend in mirror.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial = silver;
                var bossGo = GameObject.Find("Hypnotist_Boss");
                if (bossGo != null) { var boss = bossGo.GetComponent<HypnotistBoss>(); if (boss != null) boss.mirrorPoint = mirror.transform; }
            }
            PracticalLight(r, new Vector3(cx + 15f, 1.8f, 0f), new Color(0.65f, 0.90f, 1f), 24f);
            Handprint(r, new Vector3(cx + 13.5f, 0f, 0.18f), 90f);
            Handprint(r, new Vector3(cx + 12.6f, 0f, -0.5f), 90f);
            Nurse(r, new Vector3(cx + 4f, 0, -3.6f), "Nurse_Escape", false);
        }
        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch4Act4");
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
                    cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.02f, 0.05f, 0.05f); cam.nearClipPlane = 0.08f;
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
                string id = $"ch4_act4_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 56f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint { id = id, point = go.transform, chapter = 4, act = 4 });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.05f, 0.14f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.50f, 0.64f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.66f, 0.84f, 0.90f); l.intensity = 0.85f; }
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


        [MenuItem("SPIRAL/Ch4 Audit Chapter")]
        public static void AuditChapter()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch4_Act1.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch4_Act2.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch4_Act3.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch4_cumulative_audit.txt")), report.ToTable());
            Debug.Log("[Ch4Act4] CHAPTER AUDIT\n" + report.ToTable());
        }

        [MenuItem("SPIRAL/Ch4 Act4 Build Capture Audit")]
        public static void BuildCaptureAudit() { Build(); CaptureRooms(); AuditChapter(); }

        [MenuItem("SPIRAL/Ch4 Act4 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/slice_ch4_v19"));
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
                File.WriteAllBytes(Path.Combine(dir, $"Ch4_Act4_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch4Act4] captured 8 room screenshots -> " + dir);
        }
    }
}
