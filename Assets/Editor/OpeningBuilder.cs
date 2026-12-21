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
    /// Spiral, wake in many-level prison, then Ch1 gameplay. Assets: itch
    /// KayKit fence/trees/bench + PSX stairs/walls/chains (free, credited),
    /// Sketchfab core spiral statue, Mixamo Mutant + animations. Playground
    /// slide/swing kitbashed from real meshes (zero primitives) pending
    /// Sketchfab playground manifest via main agent.</summary>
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

            // Ground: dirt tiles park side, dark forest floor beyond fence
            for (int x = -24; x <= 16; x += 4)
                for (int z = -8; z <= 12; z += 4)
                    Place(root, "IND_Palet_single", "Ground", new Vector3(x, -0.35f, z), (x + z) % 90, 0.4f,
                        z > 5 ? _dark : ((x / 4 + z / 4) % 2 == 0 ? _grass : _dirt));

            // Giant fence along z=5 with opening gap at x=-9.5
            for (float x = -22f; x <= 14f; x += 2.2f)
            {
                if (Mathf.Abs(x + 9.5f) < 2.4f) continue; // the opening
                var fp = Place(root, "KK_fence", "GiantFence", new Vector3(x, 0f, 5f), 0f, 3.4f, _iron); if (fp) { var sc = fp.transform.localScale; fp.transform.localScale = new Vector3(sc.x, sc.y * 4.2f, sc.z); }
            }
            Place(root, "KK_fence_broken", "BrokenFenceL", new Vector3(-12.2f, 0f, 5f), 18f, 3.0f, _iron);
            Place(root, "KK_fence_broken", "BrokenFenceR", new Vector3(-6.8f, 0f, 5.2f), -24f, 2.7f, _iron);
            Place(root, "KK_fence_pillar", "FencePillarL", new Vector3(-11.8f, 0f, 5f), 0f, 3.8f, _stone);
            Place(root, "KK_fence_pillar", "FencePillarR", new Vector3(-7.2f, 0f, 5f), 0f, 3.8f, _stone);

            // Huge forest behind fence
            var rng = new System.Random(7);
            for (int i = 0; i < 46; i++)
            {
                float x = -26f + (float)rng.NextDouble() * 46f;
                float z = 7.5f + (float)rng.NextDouble() * 9f;
                Place(root, i % 2 == 0 ? "KK_tree_dead_large" : "KK_tree_dead_medium",
                    "ForestTree", new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f,
                    6.5f + (float)rng.NextDouble() * 4f, _dark);
            }
            // Spiral silhouette far in forest
            Place(root, "CORE_Collectible_SpiralStatue", "SpiralFar", new Vector3(-20f, 0f, 11f), 20f, 7f, _dark);

            // Playground: swing kitbash (pillars + chains + bench seat)
            Place(root, "KK_fence_pillar", "SwingPostL", new Vector3(3.2f, 0f, -0.8f), 0f, 2.6f, _iron);
            Place(root, "KK_fence_pillar", "SwingPostR", new Vector3(6.4f, 0f, -0.8f), 0f, 2.6f, _iron);
            var bar = Place(root, "KK_fence", "SwingBar", new Vector3(4.8f, 2.45f, -0.8f), 90f, 0.5f, _iron);
            if (bar) bar.transform.rotation = Quaternion.Euler(0f, 90f, 90f);
            Place(root, "PSX_Chain", "SwingChainL", new Vector3(4.1f, 1.15f, -0.8f), 0f, 1.5f, _iron);
            Place(root, "PSX_Chain", "SwingChainR", new Vector3(5.5f, 1.15f, -0.8f), 0f, 1.5f, _iron);
            Place(root, "KK_bench", "SwingSeat", new Vector3(4.8f, 0.95f, -0.8f), 0f, 0.55f, _wood);
            // Slide kitbash (stairs up + inclined bench chute)
            Place(root, "PSX_Stairs", "SlideStairs", new Vector3(-3.4f, 0f, -0.6f), 90f, 1.9f, _iron);
            var chute = Place(root, "KK_bench_decorated", "SlideChute", new Vector3(-1.2f, 0.75f, -0.6f), 90f, 0.6f, _slide);
            if (chute) chute.transform.rotation = Quaternion.Euler(0f, 90f, -32f);
            Place(root, "KK_bench", "ParkBench", new Vector3(0.6f, 0f, -1.6f), 12f, 0.8f, _wood);
            Place(root, "KK_lantern_standing", "ParkLamp", new Vector3(-5.5f, 0f, -0.5f), 0f, 2.4f, null);
            Place(root, "KK_lantern_standing", "ParkLamp2", new Vector3(8.5f, 0f, 0.5f), 0f, 2.4f, null);

            // Prison (x=28): many levels, cell bars, stairs, platforms
            for (int lvl = 0; lvl < 4; lvl++)
            {
                float y = lvl * 2.6f;
                for (float x = 21f; x <= 35f; x += 3.5f)
                {
                    Place(root, "PSX_Wall_01", "PrisonWall", new Vector3(x, y, 4.5f), 0f, 2.6f, _stone);
                    if (lvl > 0) Place(root, "PSX_Floor_Tiles", "PrisonLevel", new Vector3(x, y - 0.15f, 2.2f), 0f, 0.3f, _stone);
                    Place(root, "KK_fence", "CellBars", new Vector3(x, y, 0.6f), 0f, 2.3f, _iron);
                }
                Place(root, "PSX_Stairs", "PrisonStairs", new Vector3(34.5f, y, 2.4f), -90f, 2.6f, _stone);
            }
            for (float x = 21f; x <= 35f; x += 3.5f)
                Place(root, "PSX_Floor_Tiles", "PrisonFloor", new Vector3(x, -0.1f, 2.2f), 0f, 0.3f, _stone);
            Place(root, "KK_lantern_hanging", "PrisonLamp", new Vector3(28f, 2.2f, 2.2f), 0f, 1.1f, null);

            // Characters
            var mira = SpawnPlayer("Assets/Models/Core/CORE_Char_Archer.fbx", "Mira", new Vector3(4.8f, 1.25f, -0.8f), 180f);
            var ren = SpawnPlayer("Assets/Models/Core/CORE_Char_KidAlt.fbx", "Ren", new Vector3(-0.6f, 0f, -0.2f), -70f);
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
            cam.transform.position = new Vector3(0.5f, 3.6f, -11f);
            cam.transform.LookAt(new Vector3(0f, 1.1f, 3f));
            cam.fieldOfView = 46f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.10f, 0.12f);
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun) { sun.color = new Color(0.75f, 0.62f, 0.5f); sun.intensity = 1.7f;
                sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f); }
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.06f, 0.11f, 0.13f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.55f);
            PointLight(root, new Vector3(-5.5f, 2.3f, -0.5f), new Color(1f, 0.66f, 0.38f), 26f);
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
            _grass = Mat("Opening_Grass", new Color(0.24f, 0.36f, 0.20f));
            _dirt = Mat("Opening_Dirt", new Color(0.30f, 0.24f, 0.17f));
            _wood = Mat("Opening_Wood", new Color(0.42f, 0.30f, 0.19f));
            _iron = Mat("Opening_Iron", new Color(0.30f, 0.24f, 0.18f));
            _stone = Mat("Opening_Stone", new Color(0.34f, 0.36f, 0.38f));
            _dark = Mat("Opening_Dark", new Color(0.07f, 0.10f, 0.10f));
            _slide = Mat("Opening_Slide", new Color(0.55f, 0.22f, 0.16f));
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
