using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Opening cutscene scene (Zeyad canon): park slides/swings,
    /// giant fence + huge forest, monster grab Mira legs / Ren face, run to
    /// Spiral, wake in many-level prison, then Ch1 gameplay. V2 visual
    /// upgrade: real Sketchfab models (Assets/Models/Opening2, CC BY,
    /// credited) — kids playground PBR, pine tree + pine forest pack, iron
    /// fence + gate leaves, prison cell door, snail spiral house, lanky
    /// creature watcher; itch KayKit/PSX dressing, HQ crates/lantern/angel,
    /// Mixamo Mutant + animations. Zero primitives.</summary>
    public static class OpeningBuilder
    {
        private const string ScenePath = "Assets/Scenes/Opening.unity";
        private static Material _grass, _dirt, _wood, _iron, _stone, _dark, _slide;

        public static void Build()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            MakeMaterials();
            var root = new GameObject("OpeningCutscene").transform;

            // Ground: textured dirt/grass tiles park side, dark forest floor
            for (int x = -24; x <= 16; x += 4)
                for (int z = -8; z <= 14; z += 4)
                    Place(root, "KK_floor_dirt", "Ground", new Vector3(x, -1.85f, z), (x * 7 + z * 13) % 90, 2.0f,
                        z > 4 ? _dark : ((x / 4 + z / 4) % 2 == 0 ? _grass : _dirt));
            // Foreground framing (diorama depth, edges of frame)
            Place(root, "KK_lantern_standing", "FGLamp", new Vector3(-3.4f, 0f, -2.2f), 0f, 2.6f, null);
            Place(root, "KK_bench", "FGBench", new Vector3(3.9f, 0f, -2.4f), 168f, 0.85f, _wood);
            Place(root, "KK_tree_dead_large", "FGTree", new Vector3(-7.8f, 0f, -0.6f), 40f, 6f, _dark);
            Place(root, "KK_bench_decorated", "FGBench2", new Vector3(5.5f, 0f, -1.4f), -25f, 0.85f, _wood);

            // Giant iron fence along z=5 with opening gap at x=-9.5,
            // gate leaves torn ajar at the opening
            for (float x = -23f; x <= 15f; x += 3.55f)
            {
                if (Mathf.Abs(x + 9.5f) < 3.4f) continue; // the opening
                Place(root, "KK_fence_gate", "GiantFence", new Vector3(x, 0f, 4.2f), 0f, 4.6f, _iron);
            }
            Place(root, "KK_fence_gate", "GateLeafL", new Vector3(-12.4f, 0f, 5.6f), 55f, 4.2f, _iron);
            Place(root, "KK_fence_gate", "GateLeafR", new Vector3(-6.6f, 0f, 5.4f), -38f, 4.2f, _iron);
            Place(root, "KK_fence_broken", "BrokenFenceL", new Vector3(-13.4f, 0f, 4.2f), 18f, 2.2f, _iron);
            Place(root, "KK_fence_broken", "BrokenFenceR", new Vector3(-5.6f, 0f, 4.4f), -24f, 2.0f, _iron);
            Place(root, "KK_fence_pillar", "FencePillarL", new Vector3(-12.6f, 0f, 5f), 0f, 4.4f, _stone);
            Place(root, "KK_fence_pillar", "FencePillarR", new Vector3(-6.4f, 0f, 5f), 0f, 4.4f, _stone);

            // Huge forest behind fence: pine pack backdrop + pine clones
            var rng = new System.Random(7);
            for (int i = 0; i < 30; i++)
            {
                float x = -26f + (float)rng.NextDouble() * 48f;
                float z = 7.2f + (float)rng.NextDouble() * 7.5f;
                if (x > -13f && x < -6f && z < 11f) continue; // monster path
                Place(root, i % 3 == 0 ? "KK_tree_dead_medium" : "KK_tree_dead_large",
                    "ForestTree", new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f,
                    7f + (float)rng.NextDouble() * 4.5f, _dark);
            }
            for (int i = 0; i < 8; i++) // dead trees near fence, horror fringe
            {
                float x = -24f + i * 5.3f + (float)rng.NextDouble() * 2f;
                if (Mathf.Abs(x + 9.5f) < 3f) continue;
                Place(root, i % 2 == 0 ? "KK_tree_dead_large" : "KK_tree_dead_medium",
                    "DeadTree", new Vector3(x, 0f, 6.4f), (float)rng.NextDouble() * 360f,
                    5.5f + (float)rng.NextDouble() * 2f, _dark);
            }
            // Spiral snail house far in forest + lanky watcher silhouette
            PlaceOP(root, "OP_SnailHouse", "SpiralHouseFar", new Vector3(-19f, 0f, 13f), 115f, 7.5f, 12f, null);
            PlaceOP(root, "OP_Lanky", "LankyWatcher", new Vector3(11.5f, 0f, 10.5f), 195f, 6.5f, 5f, _dark);

            // Real playground (slide + swings, PBR) + park dressing
            PlaceOP(root, "OP_Playground", "Playground", new Vector3(0.4f, 0f, 0.2f), 55f, 2.7f, 8f, null);
            Place(root, "KK_bench", "ParkBench", new Vector3(-3.6f, 0f, -1.8f), 12f, 0.8f, _wood);
            Place(root, "KK_bench_decorated", "ParkBench2", new Vector3(8.2f, 0f, -2.2f), -14f, 0.8f, _wood);
            Place(root, "KK_lantern_standing", "ParkLamp", new Vector3(-5.5f, 0f, -0.5f), 0f, 2.4f, null);
            Place(root, "KK_lantern_standing", "ParkLamp2", new Vector3(8.5f, 0f, 0.5f), 0f, 2.4f, null);
            Place(root, "KK_lantern_standing", "ParkLamp3", new Vector3(-7.6f, 0f, -2.6f), 160f, 2.4f, null);
            Place(root, "KK_bench", "ParkBench3", new Vector3(10.4f, 0f, 2.6f), 30f, 0.85f, _wood);
            PlaceHQ(root, "HQ_Lantern", "ParkLantern", new Vector3(-4.4f, 0f, 2.8f), 0f, 0.55f);

            // Prison (x=28): many levels, cell bars, stairs, platforms
            for (int lvl = 0; lvl < 4; lvl++)
            {
                float y = lvl * 2.6f;
                for (float x = 21f; x <= 35f; x += 3.5f)
                {
                    Place(root, "PSX_Wall_01", "PrisonWall", new Vector3(x, y, 4.5f), 0f, 2.6f, _stone);
                    if (lvl > 0) Place(root, "PSX_Floor_Tiles", "PrisonLevel", new Vector3(x, y - 0.15f, 2.2f), 0f, 0.3f, _stone);
                    PlaceOP(root, "OP_PrisonDoor", "CellDoor", new Vector3(x, y, 0.6f), 0f, 2.45f, 3.4f, null);
                }
                Place(root, "PSX_Stairs", "PrisonStairs", new Vector3(34.5f, y, 2.4f), -90f, 2.6f, _stone);
            }
            for (float x = 21f; x <= 35f; x += 3.5f)
                Place(root, "PSX_Floor_Tiles", "PrisonFloor", new Vector3(x, -0.1f, 2.2f), 0f, 0.3f, _stone);
            Place(root, "KK_lantern_hanging", "PrisonLamp", new Vector3(28f, 2.2f, 2.2f), 0f, 1.1f, null);
            Place(root, "KK_bench", "PrisonBench", new Vector3(23.2f, 0f, 1.2f), -20f, 0.85f, _wood);
            PlaceHQ(root, "HQ_Lantern", "PrisonLantern", new Vector3(31.8f, 0f, 1.0f), 0f, 0.6f);
            Place(root, "PSX_Chain", "PrisonChain", new Vector3(26.2f, 1.6f, 3.6f), 0f, 1.8f, _iron);
            Place(root, "PSX_Chain", "PrisonChain2", new Vector3(30.4f, 1.9f, 3.6f), 0f, 1.5f, _iron);

            // Characters: HERO Mira/Ren (approved dirty homeless kids, never chibi)
            var mira = SpawnPlayer("Assets/Models/CharactersHero/HERO_Mira.fbx", "Mira", new Vector3(2.6f, 0f, 1.6f), 195f);
            var ren = SpawnPlayer("Assets/Models/CharactersHero/HERO_Ren.fbx", "Ren", new Vector3(-2.0f, 0f, 1.5f), -70f);
            var monster = SpawnMonster(new Vector3(-9.5f, 0f, 8.5f));

            var holdL = new GameObject("MiraHold"); holdL.transform.SetParent(monster.transform, false);
            holdL.transform.localPosition = new Vector3(-0.45f, 1.15f, 0.35f);
            var holdR = new GameObject("RenHold"); holdR.transform.SetParent(monster.transform, false);
            holdR.transform.localPosition = new Vector3(0.45f, 1.35f, 0.35f);
            var wakeM = new GameObject("WakeMira"); wakeM.transform.position = new Vector3(27.2f, 0.05f, 2.4f);
            wakeM.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var wakeR = new GameObject("WakeRen"); wakeR.transform.position = new Vector3(28.8f, 0.05f, 2.4f);
            wakeR.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Camera + light + fog mood (dusk park -> dark forest)
            var cam = Camera.main;
            cam.transform.position = new Vector3(0.2f, 1.35f, -3.6f);
            cam.transform.LookAt(new Vector3(0.2f, 1.0f, 1.8f));
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.10f, 0.12f);
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun) { sun.color = new Color(0.75f, 0.62f, 0.5f); sun.intensity = 1.7f;
                sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f); }
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.06f, 0.11f, 0.13f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.68f);
            PointLight(root, new Vector3(-5.5f, 2.3f, -0.5f), new Color(1f, 0.66f, 0.38f), 26f);
            PointLight(root, new Vector3(0f, 2.4f, -2.2f), new Color(1f, 0.72f, 0.45f), 20f);
            PointLight(root, new Vector3(8.5f, 2.3f, 0.5f), new Color(1f, 0.66f, 0.38f), 22f);
            PointLight(root, new Vector3(28f, 2.4f, 1.4f), new Color(1f, 0.6f, 0.34f), 30f);
            PointLight(root, new Vector3(-19f, 3.5f, 9f), new Color(1f, 0.55f, 0.28f), 40f);

            var dir = new GameObject("OpeningDirector").AddComponent<OpeningCutscene>();
            dir.mira = mira.transform; dir.ren = ren.transform; dir.monster = monster.transform;
            dir.cam = cam.transform; dir.miraHold = holdL.transform; dir.renHold = holdR.transform;
            dir.prisonWakeMira = wakeM.transform; dir.prisonWakeRen = wakeR.transform;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Opening] BUILD DONE scene=" + ScenePath);
        }

        private static GameObject SpawnPlayer(string prefabPath, string name, Vector3 pos, float rotY)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogError("[Opening] missing player " + prefabPath); return new GameObject(name); }
            var go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var b = BoundsOf(go);
            float s = 0.98f / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                name == "Mira" ? "Assets/Animations/ArcherMixamo.controller"
                               : "Assets/Animations/TinkererMixamo.controller");
            anim.applyRootMotion = false;
            var heroMat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/HERO_{name}.mat");
            if (heroMat) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = heroMat;
            return go;
        }

        private static GameObject SpawnMonster(Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Mixamo/MIXAMO_Mutant.fbx");
            var go = Object.Instantiate(prefab);
            go.name = "Monster"; go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var b = BoundsOf(go);
            float s = 4.3f / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, -b.min.y, pos.z - b.center.z);
            var anim = go.GetComponentInChildren<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ArcherMixamo.controller");
            anim.applyRootMotion = false;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Mixamo/Materials/Mutant_diffuse.mat");
            if (mat) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            return go;
        }

        private static void PointLight(Transform parent, Vector3 pos, Color c, float intensity)
        {
            var go = new GameObject("PracticalLight");
            go.transform.SetParent(parent); go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = 12f;
        }

        private static void MakeMaterials()
        {
            _grass = Mat("Opening_Grass", new Color(0.42f, 0.58f, 0.34f));
            _dirt = Mat("Opening_Dirt", new Color(0.52f, 0.42f, 0.30f));
            _wood = Mat("Opening_Wood", new Color(0.42f, 0.30f, 0.19f));
            _iron = Mat("Opening_Iron", new Color(0.30f, 0.24f, 0.18f));
            _stone = Mat("Opening_Stone", new Color(0.34f, 0.36f, 0.38f));
            _dark = Mat("Opening_Dark", new Color(0.07f, 0.10f, 0.10f));
            _slide = Mat("Opening_Slide", new Color(0.55f, 0.22f, 0.16f));
            // Textured ground/stone (existing quality PBR set) over flat tints
            Tex(_dirt, "Assets/Textures/Quality/stone_albedo.png",
                "Assets/Textures/Quality/stone_normal.png", 3f);
            Tex(_stone, "Assets/Textures/Quality/stone_albedo.png",
                "Assets/Textures/Quality/stone_normal.png", 2f);
            Tex(_grass, "Assets/Textures/Ch1/TEX_Ground_04.png", null, 3f);
        }

        private static void Tex(Material m, string albedo, string normal, float tiling)
        {
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
            if (a) { m.SetTexture("_BaseMap", a); m.mainTextureScale = new Vector2(tiling, tiling); }
            var n = normal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normal) : null;
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
        }

        private static Material Mat(string name, Color tint)
        {
            Directory.CreateDirectory("Assets/Materials/Opening");
            string path = $"Assets/Materials/Opening/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", tint);
            m.SetColor("_EmissionColor", tint * 0.35f); m.EnableKeyword("_EMISSION");
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(m);
            return m;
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
            Vector3 pos, float rotY, float height, Material mat)
        {
            string path = model.StartsWith("IND_") ? "Assets/Models/Itch/Ch2/" + model + ".fbx"
                : model.StartsWith("CORE_") ? "Assets/Models/Core/" + model + ".fbx"
                : "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Opening] missing " + path); return null; }
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one;
            var b = BoundsOf(go);
            float s = height / Mathf.Max(0.01f, b.size.y);
            float maxW = name == "Ground" ? 4.2f : name.Contains("Fence") || name == "CellBars" ? 2.3f : name.Contains("Tree") || name == "SpiralFar" || name.Contains("Prison") ? 99f : 3.0f;
            if (b.size.x * s > maxW) s = maxW / Mathf.Max(0.01f, b.size.x);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh; mc.convex = false;
            }
            return go;
        }

        /// <summary>Place an Opening2 Sketchfab FBX keeping its imported
        /// PBR materials unless mat override given. Height-scaled, width-capped.</summary>
        private static GameObject PlaceOP(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, float maxW, Material mat)
        {
            return PlacePath(parent, "Assets/Models/Opening2/" + model + ".obj",
                name, pos, rotY, height, maxW, mat, true);
        }

        private static GameObject PlaceHQ(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height)
        {
            return PlacePath(parent, "Assets/Models/HQ/" + model + ".fbx",
                name, pos, rotY, height, 6f, null);
        }

        private static GameObject PlacePath(Transform parent, string path, string name,
            Vector3 pos, float rotY, float height, float maxW, Material mat, bool zUp = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Opening] missing " + path); return null; }
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.position = Vector3.zero;
            go.transform.rotation = zUp
                ? Quaternion.Euler(0f, rotY, 0f) * Quaternion.Euler(-90f, 0f, 0f)
                : Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one;
            var b = BoundsOf(go);
            float s = height / Mathf.Max(0.01f, b.size.y);
            if (b.size.x * s > maxW) s = maxW / Mathf.Max(0.01f, b.size.x);
            go.transform.localScale = Vector3.one * s;
            b = BoundsOf(go);
            Debug.Log($"[Opening] place {name} rawY={b.size.y / s:F2} scale={s:F3} final={b.size}");
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null) m.SetFloat("_Cull", 0f);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.mainTexture != null && (m.mainTexture.name.Contains("TreeAtlas") || m.mainTexture.name.Contains("TRANSPARENT")))
                    {
                        Debug.Log("[Opening] cutout mat=" + m.name + " shader=" + m.shader.name);
                        m.SetFloat("_AlphaClip", 1f);
                        m.SetFloat("_Cutoff", 0.45f);
                        m.SetFloat("_Cull", 0f);
                        m.EnableKeyword("_ALPHATEST_ON");
                        m.SetOverrideTag("RenderType", "TransparentCutout");
                        m.renderQueue = 2450;
                    }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh; mc.convex = false;
            }
            return go;
        }

        private static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path == ScenePath);
            int idx = scenes.FindIndex(s => s.path.Contains("Ch1_Act1"));
            if (idx < 0) idx = scenes.Count;
            scenes.Insert(idx, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Opening] build order=" + string.Join(",", scenes.Select(s => s.path)));
        }
    }
}
