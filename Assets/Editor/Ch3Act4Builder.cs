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
    /// <summary>Chapter 3 Act 4 — Floating Carnevale: BossAndMirror (8 rooms, rooms 25-32).
    /// Ringmaster + dummy, audience children who cannot leave seats.
    /// itch LowPolyCarnival (reodesuxz, free commercial) + Mixamo
    /// Whiteclown + Sketchfab core. Seated silence stealth, last winch, ringmaster chase, puppet gallery,
    /// carousel heart, mirror maze deep, Ringmaster & Dummy boss 3 phases, mirror escape.
    /// 1 puzzle, 1 stealth, 1 chase, 2 secrets, boss 3 phases (chapter quota completion).</summary>
    public static class Ch3Act4Builder
    {
        private const string ScenePath = "Assets/Scenes/Ch3_Act4.unity";
        private static Material _kk, _psx, _psxDark, _stone, _glass, _dark, _chalk, _spiral, _water;
        private static PhysicsMaterial _physStone, _physWood;
        private static Transform _root;

        [MenuItem("SPIRAL/Ch3 Act4 Build")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Testbed.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            StripEnvironment();
            MakeMaterials();
            _root = new GameObject("Ch3_Act4_Carnevale").transform;
            string[] names = { "Seated Silence", "Last Winch", "Ringmaster Chase",
                "Puppet Gallery", "Carousel Heart", "Mirror Maze Deep",
                "Ringmaster And Dummy", "Mirror Escape" };
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                var room = new GameObject($"Room{i + 1}_{names[i].Replace(' ', '_')}");
                room.transform.SetParent(_root);
                var zone = room.AddComponent<RoomZone>();
                zone.roomId = $"ch3_act4_r{i + 1}"; zone.displayName = names[i];
                zone.chapter = 3; zone.act = 4;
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
                PracticalLight(room.transform, new Vector3(cx - 6f, 2.8f, 2.8f), new Color(1f, 0.58f, 0.30f), 26f);
                PracticalLight(room.transform, new Vector3(cx + 7f, 2.4f, -2.6f), new Color(0.85f, 0.30f, 0.38f), 15f);
            }
            RailAndCamera(); Checkpoints(); Mood(); PlacePlayers(); AddToBuildSettings();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch3_act4_audit.txt")), report.ToTable());
            Debug.Log("[Ch3Act4] BUILD DONE\n" + report.ToTable());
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
            string path = model.StartsWith("C13_") ? "Assets/Models/Carnival13/" + model.Substring(4) + ".fbx"
                : model.StartsWith("HQ_") ? "Assets/Models/HQ/" + model + ".fbx"
                : model.StartsWith("CORE_") || model.StartsWith("MIXAMO_")
                ? (model.StartsWith("CORE_") ? "Assets/Models/Core/" : "Assets/Models/Mixamo/") + model + ".fbx"
                : model.StartsWith("CAR_") ? "Assets/Models/Itch/Ch3/" + model + ".fbx"
                : model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Ch3Act4] missing " + path); return null; }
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
                else if (model.StartsWith("CAR_") || model.StartsWith("C13_")) r.sharedMaterials = Muted(r.sharedMaterials);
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
            var rng = new System.Random(3200 + idx * 41);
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


        private static void Stealth(Transform r,string id,float mins){var a=new GameObject("Stealth_"+id);a.transform.SetParent(r);var sa=a.AddComponent<StealthArenaZone>();sa.arenaId=id;sa.estimatedMinutes=mins;}
        private static void WinchPuzzle(Transform r,float cx,string wheelName,string puzzleId)
        {
            var winch = Place(r, "CORE_Prop_Valve", wheelName, new Vector3(cx - 10f, 0.4f, 3.6f), 180f, 1.1f, null);
            var gate = Place(r, "CAR_iron_fence", wheelName+"_Gate", new Vector3(cx + 12f, 0, 0f), 90f, 2.6f, null);
            if (gate != null) gate.transform.localScale = new Vector3(gate.transform.localScale.x * 3.2f, gate.transform.localScale.y, gate.transform.localScale.z);
            if (winch != null && gate != null){var v=winch.AddComponent<ValveInteractable>();v.wheel=winch.transform;v.gate=gate.transform;v.gateOpenOffset=new Vector3(0f,0f,3.6f);v.turnDegrees=720f;}
            Place(r, "PSX_Chain", "WinchChain", new Vector3(cx + 12f, 3.0f, 0f), 0f, 1.6f, _psxDark, false);
            Puzzle(r, puzzleId, 3, 3f);
        }
        private static void Shards(Transform r,float cx)
        {
            for (int x = -20; x <= 20; x += 4)
            {
                var shard = Place(r, "CAR_mirror_maze_front", "MirrorShard", new Vector3(cx + x, -2.55f, (x % 8 == 0) ? 1.1f : -1.1f), x * 7, 3.0f, _glass, false);
                if (shard != null) shard.transform.rotation = Quaternion.Euler(88f, x * 7, 0f);
            }
            var zone = new GameObject("ShardFloorZone"); zone.transform.SetParent(r);
            zone.transform.position = new Vector3(cx, 1f, 0f);
            var col = zone.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(44f, 2.4f, 5.5f);
            zone.AddComponent<ShardFloor>();
        }

        private static void Spotlight(Transform r,float cx,string id,float speed)
        {
            var sweepGo=new GameObject(id);sweepGo.transform.SetParent(r);sweepGo.transform.position=new Vector3(cx,0f,0f);
            var beamGo=new GameObject(id+"_Beam");beamGo.transform.SetParent(r);var beam=beamGo.AddComponent<Light>();
            beam.type=LightType.Spot;beam.color=new Color(1f,0.88f,0.65f);beam.intensity=90f;beam.range=16f;beam.spotAngle=34f;beam.shadows=LightShadows.None;
            var sweep=sweepGo.AddComponent<SpotlightSweep>();sweep.beam=beam;sweep.sweepWidth=30f;sweep.speed=speed;sweep.beamRadius=2.4f;
        }

        private static void Pullback(Transform r, float cx, float extra, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(r);
            go.transform.position = new Vector3(cx, 1f, 0f);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true;
            col.size = new Vector3(30f, 4f, 8f);
            var zone = go.AddComponent<CameraPullbackZone>(); zone.extraDistance = extra;
        }
        private static void CarnivalDensity(Transform r, float cx, int idx)
        {
            string[] north = { "C13_ticket_booth", "C13_popcorn_cart", "C13_ring_toss_stall",
                "C13_duck_shooting_gallery", "C13_cotton_candy_stand", "C13_strength_tester",
                "C13_fortune_teller_tent", "C13_haunted_house" };
            Place(r, north[idx % north.Length], "FinaleDensityN", new Vector3(cx - 20f, 0, 5.8f), 180f, 3.4f, null, false);
            Place(r, north[(idx + 3) % north.Length], "FinaleDensityN2", new Vector3(cx + 21f, 0, 5.8f), 180f, 3.2f, null, false);
            Place(r, "C13_string_lights_pole", "FinaleStringS", new Vector3(cx - 14f, 0, -4.1f), 0f, 3.4f, null, false);
            Place(r, "C13_skull_pumpkin_lantern", "FinaleLanternS", new Vector3(cx + 13f, 0, -3.8f), 30f, 0.6f, null);
        }
        private static void Room1(Transform r, float cx) // seated silence stealth
        {
            CarnivalDensity(r, cx, 0); Pullback(r, cx, 2.5f, "Pullback_Entry");
            AudienceRow(r, cx, 2.9f, 8, 3.2f); AudienceRow(r, cx, -3.1f, 8, 3.2f);
            for (int x=-18;x<=18;x+=9){Place(r,"CAR_popcorn_cart","SilenceCover",new Vector3(cx+x,0,2.0f),180f,2.0f,null);Place(r,"CAR_ring_toss_stall","SilenceCoverS",new Vector3(cx+x+4,0,-2.4f),0f,2.0f,null);}
            Spotlight(r,cx-6f,"SpotlightSilenceA",0.38f); Spotlight(r,cx+12f,"SpotlightSilenceB",0.29f);
            Place(r,"CAR_evil_clown_statue","DummySilence",new Vector3(cx+18f,0,3.5f),180f,2.6f,null);
            Ringmaster(r, new Vector3(cx+15f, 0, 3.6f), "Ringmaster_Silence", true);
            Stealth(r,"ch3_seated_silence",4.5f);
        }
        private static void Room2(Transform r, float cx) // last winch puzzle + secret 1
        {
            CarnivalDensity(r, cx, 1);
            WinchPuzzle(r,cx,"WinchWheel_Final","ch3_last_winch");
            Place(r,"C13_circus_wagon","CircusWagonFinal",new Vector3(cx-19f,0,5.6f),165f,3.6f,null,false);
            AudienceRow(r, cx+3f, -3.1f, 5, 3.2f);
            Place(r,"CAR_evil_clown_statue","WinchDummyFinal",new Vector3(cx+19f,0,3.4f),180f,2.4f,null);
            Secret(r,new Vector3(cx-18f,0,-3.4f),"ch3_act4_spiral_statue_winch");
        }
        private static void Room3(Transform r, float cx) // ringmaster chase
        {
            CarnivalDensity(r, cx, 2); Pullback(r, cx, 3f, "Pullback_Chase");
            Place(r,"CAR_roller_coaster_piece","CoasterFinal",new Vector3(cx,0,7.5f),90f,6f,null,false);
            AudienceRow(r,cx,3.1f,7,3.6f); AudienceRow(r,cx,-3.1f,7,3.6f);
            var rm=Ringmaster(r,new Vector3(cx-16f,0,2.6f),"Ringmaster_FinalChase",true);
            if(rm!=null){var p=rm.GetComponent<DollPatrol>();if(p!=null){p.pointA=new Vector3(cx-36f,0,2.6f);p.pointB=new Vector3(cx+14f,0,2.6f);p.speed=1.7f;p.pauseSeconds=0f;}}
            var ch=new GameObject("Chase_RingmasterFinal");ch.transform.SetParent(r);var cc=ch.AddComponent<ChaseSequenceController>();cc.chaseId="ch3_ringmaster_final_chase";cc.estimatedMinutes=2.5f;
        }
        private static void Room4(Transform r, float cx) // puppet gallery
        {
            CarnivalDensity(r, cx, 3);
            AudienceRow(r,cx,2.9f,8,3.2f); AudienceRow(r,cx,-3.1f,8,3.2f); AudienceRow(r,cx,1.55f,6,3.8f);
            for(int x=-18;x<=18;x+=9) Place(r,"CAR_evil_clown_statue","GalleryPuppet",new Vector3(cx+x,0,(x%18==0)?3.5f:-3.5f),180f,2.3f,null);
            Place(r,"C13_mirror_maze_front","GalleryMazeN",new Vector3(cx,0,5.2f),180f,3.8f,null,false);
            Handprint(r,new Vector3(cx-6f,0f,0.6f),90f); Handprint(r,new Vector3(cx+7f,0f,-0.6f),90f);
        }
        private static void Room5(Transform r, float cx) // carousel heart
        {
            CarnivalDensity(r, cx, 4);
            Place(r,"CAR_carousel","HeartCarousel",new Vector3(cx+9f,0,5.6f),25f,5.6f,null,false);
            PracticalLight(r,new Vector3(cx+9f,3.2f,3.4f),new Color(1f,0.66f,0.40f),20f);
            Place(r,"CAR_swing_chair_ride","HeartSwing",new Vector3(cx-19f,0,5.6f),0f,5.2f,null,false);
            AudienceRow(r,cx-4f,-3.1f,6,3.4f);
            Place(r,"CAR_evil_clown_statue","CarouselDummyFinal",new Vector3(cx-8f,0,3.5f),180f,2.4f,null);
        }
        private static void Room6(Transform r, float cx) // mirror maze deep + secret 2
        {
            CarnivalDensity(r, cx, 5);
            Shards(r,cx);
            Place(r,"C13_mirror_maze_front","DeepMazeN",new Vector3(cx,0,4.6f),180f,3.8f,null,false);
            Place(r,"C13_mirror_maze_front","DeepMazeS",new Vector3(cx,0,-4.6f),0f,3.8f,null,false);
            Spotlight(r,cx,"SpotlightDeep",0.33f);
            Secret(r,new Vector3(cx+18f,0,-3.4f),"ch3_act4_spiral_statue_maze");
            Place(r,"CAR_evil_clown_statue","MazeDummyFinal",new Vector3(cx-16f,0,3.5f),180f,2.4f,null);
        }
        private static void Room7(Transform r, float cx) // boss arena phases 1-2
        {
            CarnivalDensity(r, cx, 6); Pullback(r, cx, 4f, "Pullback_BossReveal");
            Place(r,"HQ_Ferris","BossFerrisBackdrop",new Vector3(cx+16f,0,10f),0f,9f,null,false);
            Place(r,"CAR_big_top_tent","BossBigTop",new Vector3(cx-18f,0,8.5f),20f,7.5f,null,false);
            AudienceRow(r,cx,3.1f,8,3.4f); AudienceRow(r,cx,-3.1f,8,3.4f);
            var dummy=Place(r,"CAR_evil_clown_statue","Dummy_Boss",new Vector3(cx+10f,0.9f,3.2f),180f,3.0f,null);
            Place(r,"IND_Palet_stack","DummyBossStage",new Vector3(cx+10f,0,3.2f),0f,0.9f,_kk);
            var bossGo=Ringmaster(r,new Vector3(cx+15f,0,2.8f),"Ringmaster_Boss",false);
            if(bossGo!=null)
            {
                bossGo.transform.localScale *= 1.25f;
                var boss=bossGo.AddComponent<RingmasterBoss>();
                boss.dummyPoint = dummy!=null ? dummy.transform : null;
                var spotGo=new GameObject("DummySpotlight");spotGo.transform.SetParent(r);
                var spot=spotGo.AddComponent<Light>();spot.type=LightType.Spot;
                spot.color=new Color(1f,0.88f,0.65f);spot.intensity=110f;spot.range=18f;
                spot.spotAngle=32f;spot.shadows=LightShadows.None;
                boss.dummySpotlight=spot;
            }
            var bpGo=new GameObject("Boss_RingmasterAndDummy");bpGo.transform.SetParent(r);
            var bp=bpGo.AddComponent<BossPhaseController>();
            bp.bossName="Ringmaster & Dummy";bp.phaseCount=3;bp.estimatedMinutes=7f;
            Spotlight(r,cx-10f,"SpotlightBossA",0.4f);
        }
        private static void Room8(Transform r, float cx) // mirror escape phase 3
        {
            CarnivalDensity(r, cx, 7); Pullback(r, cx, 2f, "Pullback_Mirror");
            Place(r,"C13_mirror_maze_front","EscapeMazeL",new Vector3(cx+8f,0,3.8f),180f,3.8f,null,false);
            Place(r,"C13_mirror_maze_front","EscapeMazeR",new Vector3(cx+8f,0,-3.8f),0f,3.8f,null,false);
            var mirror=Place(r,"CORE_Prop_MirrorPortal","MirrorExit_Ch3Final",new Vector3(cx+16f,0,0f),-90f,3.2f,null);
            if(mirror!=null)
            {
                mirror.transform.rotation=Quaternion.Euler(-90f,-90f,0f);
                mirror.transform.position=new Vector3(cx+16f,1.6f,0f);
                var silver=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
                if(silver!=null) foreach(var rend in mirror.GetComponentsInChildren<Renderer>(true)) rend.sharedMaterial=silver;
                var bossGo=GameObject.Find("Ringmaster_Boss");
                if(bossGo!=null){var boss=bossGo.GetComponent<RingmasterBoss>();if(boss!=null)boss.mirrorPoint=mirror.transform;}
            }
            PracticalLight(r,new Vector3(cx+15f,1.8f,0f),new Color(0.65f,0.9f,1f),24f);
            Handprint(r,new Vector3(cx+13.5f,0f,0.18f),90f);
            AudienceRow(r,cx-4f,-3.1f,6,2.8f);
            Place(r,"CAR_evil_clown_statue","DummyEscape",new Vector3(cx-10f,0,3.3f),180f,2.4f,null);
            Ringmaster(r,new Vector3(cx-14f,0,3.4f),"Ringmaster_EscapeWatcher",false);
        }

        private static void RailAndCamera()
        {
            var railGo = new GameObject("CameraRail_Ch3Act4");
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
                if (cam != null) { cam.fieldOfView = 42f; cam.backgroundColor = new Color(0.04f, 0.02f, 0.04f); cam.nearClipPlane = 0.08f;
                if (camGo.GetComponent<CameraOcclusionFade>() == null) camGo.AddComponent<CameraOcclusionFade>(); }
            }
        }

        private static void Checkpoints()
        {
            var sys = Object.FindFirstObjectByType<CheckpointSystem>();
            if (sys == null) { var go = new GameObject("CheckpointSystem"); sys = go.AddComponent<CheckpointSystem>(); }
            sys.checkpoints.Clear();
            foreach (int i in new[] { 0, 2, 4, 6, 7 })
            {
                string id = $"ch3_act4_cp{i + 1}";
                var go = new GameObject("Checkpoint_" + id);
                go.transform.SetParent(_root);
                go.transform.position = new Vector3(i * 56f - 24f, 0.02f, 0f);
                var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(2f, 2f, 4f);
                var trig = go.AddComponent<CheckpointTrigger>(); trig.checkpointId = id; trig.system = sys;
                sys.checkpoints.Add(new CheckpointSystem.Checkpoint { id = id, point = go.transform, chapter = 3, act = 4 });
            }
        }

        private static void Mood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.10f, 0.05f, 0.07f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.34f, 0.34f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.82f, 0.68f, 0.62f); l.intensity = 0.85f; }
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


        [MenuItem("SPIRAL/Ch3 Audit Chapter")]
        public static void AuditChapter()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act2.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act3.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch3_cumulative_audit.txt")), report.ToTable());
            Debug.Log("[Ch3Act4] CHAPTER AUDIT\n" + report.ToTable());
        }

        [MenuItem("SPIRAL/Ch3 Act4 Capture Rooms")]
        public static void CaptureRooms()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets_Raw/Core/_previews/slice_ch3_v15"));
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
                File.WriteAllBytes(Path.Combine(dir, $"Ch3_Act4_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Ch3Act4] captured 8 room screenshots -> " + dir);
        }
    }
}
