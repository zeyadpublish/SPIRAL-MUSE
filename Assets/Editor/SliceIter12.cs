using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Iter12: Ch1_Act4 shattered dressing rebuild (clean floor,
    /// shard thin, density) + Ch2 factory quality all acts (fog/ambient,
    /// per-room practicals, clean floors, HQ conveyor/crates/lantern +
    /// Kenney factory density dark-toned, spawn staging, pullback zones,
    /// mirror silver). Warehouse/Gothic/PostApoc CGTrader kits evaluated:
    /// Unreal uasset / personal-use / exterior building - not adopted.</summary>
    public static class SliceIter12
    {
        private static readonly string[] Acts =
            { "Ch1_Act4", "Ch2_Act1", "Ch2_Act2", "Ch2_Act3", "Ch2_Act4" };

        public static void Run()
        {
            MakeMaterials();
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var centers = Centers(act);
                ApplyCamera(act);
                StageSpawn(act);
                RoomLights(act, centers);
                Floors(act, centers);
                ShardThin(act);
                Density(act, centers);
                PullbackZones(act, centers);
                MirrorSilver(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Capture(act, centers);
                Debug.Log($"[Iter12] {act} DONE centers={string.Join(",", centers.Select(c => c.ToString("0")))}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter12] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static List<float> Centers(string act)
        {
            var xs = new List<float>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name == "Chandelier") xs.Add(go.transform.position.x);
            xs.Sort();
            // dedupe near-identical
            var outp = new List<float>();
            foreach (var x in xs)
                if (outp.Count == 0 || x - outp[outp.Count - 1] > 5f) outp.Add(x);
            if (outp.Count != 8)
                Debug.LogWarning($"[Iter12] {act} chandelier centers={outp.Count}: {string.Join(",", outp)}");
            return outp;
        }

        private static Material Mat(string name, Color col, float smooth, Texture tex = null, Vector2? scale = null)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (scale.HasValue) m.SetTextureScale("_BaseMap", scale.Value);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void MakeMaterials()
        {
            var tiles = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Slice_StoneTiles.png");
            Mat("Iter12_FloorFactory", new Color(0.52f, 0.50f, 0.47f), 0.18f, tiles, new Vector2(6f, 6f));
            Mat("Iter12_FloorStone", new Color(0.68f, 0.69f, 0.70f), 0.15f, tiles, new Vector2(6f, 6f));
            var cmap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Factory12/colormap.png");
            Mat("Iter12_KenneyDark", new Color(0.34f, 0.32f, 0.30f), 0.25f, cmap);
            Mat("Iter12_RustMetal", new Color(0.38f, 0.33f, 0.29f), 0.35f);
        }

        private static void ApplyCamera(string act)
        {
            foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
            {
                cam.offsetDirection = new Vector3(-0.22f, 0.20f, -1f);
                cam.interiorMaxAbsZ = 3.9f;
                cam.interiorMaxY = 2.05f;
                cam.lookHeight = 0.58f;
                if (cam.maxDistance < 11f) cam.maxDistance = 11f;
                if (cam.GetComponent<CameraOcclusionFade>() == null)
                    cam.gameObject.AddComponent<CameraOcclusionFade>();
            }
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = act.StartsWith("Ch2")
                ? new Color(0.30f, 0.30f, 0.29f)
                : new Color(0.31f, 0.36f, 0.38f);
            LightmapSettings.lightmaps = new LightmapData[0];
        }

        private static void StageSpawn(string act)
        {
            var tink = GameObject.Find("Tinkerer");
            var arch = GameObject.Find("Archer");
            if (tink == null || arch == null) return;
            Vector3 sp = tink.transform.position;
            tink.transform.position = new Vector3(sp.x, sp.y, 0.55f);
            tink.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            arch.transform.position = new Vector3(sp.x - 0.62f, arch.transform.position.y, 0.95f);
            arch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        }

        private static void AddLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject(name);
            lg.transform.position = pos;
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range;
        }

        private static void RoomLights(string act, List<float> centers)
        {
            for (int i = 0; i < centers.Count; i++)
            {
                float cx = centers[i];
                AddLight($"Iter12_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f),
                    new Color(1f, 0.68f, 0.42f), 26f, 18f);
                AddLight($"Iter12_{act}_R{i + 1}Teal", new Vector3(cx + 8f, 1.9f, 2.8f),
                    new Color(0.52f, 0.78f, 0.82f), 13f, 16f);
                AddLight($"Iter12_{act}_R{i + 1}FG", new Vector3(cx + 2f, 1.6f, -3.4f),
                    new Color(1f, 0.78f, 0.55f), 15f, 14f);
            }
        }

        private static void Floors(string act, List<float> centers)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                act.StartsWith("Ch2") ? "Assets/Materials/Iter12_FloorFactory.mat"
                                      : "Assets/Materials/Iter12_FloorStone.mat");
            float spacing = centers.Count > 1 ? centers[1] - centers[0] : 28f;
            int n = 0, norm = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!nm.Contains("Floor")) continue;
                var b = r.bounds;
                if (b.size.x > 40f)
                {
                    var s = r.transform.localScale;
                    r.transform.localScale = new Vector3(
                        s.x * spacing / b.size.x, s.y, s.z * 9f / Mathf.Max(0.01f, b.size.z));
                    norm++;
                }
                if (mat) { r.sharedMaterial = mat; n++; }
            }
            Debug.Log($"[Iter12] {act} floors reskinned={n} normalized={norm} spacing={spacing:0.0}");
        }

        private static void ShardThin(string act)
        {
            int thinned = 0, i = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                string nm = r.gameObject.name;
                bool gameplay = nm.Contains("Lever") || nm.Contains("Key") ||
                    nm.Contains("Secret") || nm.Contains("Handprint") ||
                    nm.Contains("Candle") || nm.Contains("Lantern") ||
                    nm.Contains("Mirror") || nm.Contains("Case") ||
                    nm.Contains("Chalk") || nm.Contains("Belt") ||
                    nm.Contains("Cart") || nm.Contains("Crate") ||
                    nm.Contains("Iter") || nm.Contains("Floor") ||
                    nm.Contains("Wall") || nm.Contains("Arch");
                if (gameplay) continue;
                var b = r.bounds;
                bool shard = b.size.y < 0.45f && b.center.y < 0.30f &&
                    b.size.x < 2.2f && b.size.z < 2.2f && Mathf.Abs(b.center.z) < 3.6f;
                if (shard && (i++ % 3) != 0) { r.enabled = false; thinned++; }
            }
            Debug.Log($"[Iter12] {act} shards thinned={thinned}");
        }

        private static GameObject Place(string assetPath, string name, Vector3 pos,
            float rotY, float height, Material mat)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogWarning("[Iter12] missing " + assetPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (mat != null) foreach (var r in rends) r.sharedMaterial = mat;
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    go.transform.localScale *= height / b.size.y;
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
                }
            }
            var col = go.AddComponent<BoxCollider>();
            var bb = rends.Length > 0 ? rends[0].bounds : new Bounds(pos, Vector3.one);
            foreach (var r in rends) bb.Encapsulate(r.bounds);
            col.center = go.transform.InverseTransformPoint(bb.center);
            col.size = Vector3.Scale(bb.size, new Vector3(
                1f / Mathf.Max(0.001f, go.transform.lossyScale.x),
                1f / Mathf.Max(0.001f, go.transform.lossyScale.y),
                1f / Mathf.Max(0.001f, go.transform.lossyScale.z)));
            return go;
        }

        private static void Density(string act, List<float> centers)
        {
            bool ch2 = act.StartsWith("Ch2");
            var kenney = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter12_KenneyDark.mat");
            string[] northCh2 =
            {
                "Assets/Models/HQ/HQ_Conveyor.fbx",
                "Assets/Models/Factory12/machine.fbx",
                "Assets/Models/HQ/HQ_CratesBarrels.fbx",
                "Assets/Models/Factory12/hopper-high-square.fbx",
                "Assets/Models/Factory12/machine-fortified.fbx",
                "Assets/Models/Factory12/scanner-high.fbx",
                "Assets/Models/HQ/HQ_Conveyor.fbx",
                "Assets/Models/Factory12/conveyor-long.fbx",
            };
            string[] northCh1 =
            {
                "Assets/Models/HQ/HQ_Coffin.fbx",
                "Assets/Models/HQ/HQ_SkullCabinet.fbx",
                "Assets/Models/HQ/HQ_Angel.fbx",
                "Assets/Models/HQ/HQ_CratesBarrels.fbx",
                "Assets/Models/HQ/HQ_Coffin.fbx",
                "Assets/Models/HQ/HQ_SkullCabinet.fbx",
                "Assets/Models/HQ/HQ_Angel.fbx",
                "Assets/Models/HQ/HQ_CratesBarrels.fbx",
            };
            for (int i = 0; i < centers.Count && i < 8; i++)
            {
                float cx = centers[i];
                string asset = ch2 ? northCh2[i] : northCh1[i];
                bool isKenney = asset.Contains("Factory12");
                Place(asset, $"Iter12_{act}_North{i + 1}",
                    new Vector3(cx - 5.5f, 0f, 3.1f), 180f + (i % 3 - 1) * 12f,
                    ch2 ? 2.6f : 2.3f, isKenney ? kenney : null);
                Place(ch2 ? "Assets/Models/Factory12/pipe-large-valve.fbx"
                          : "Assets/Models/HQ/HQ_Lantern.fbx",
                    $"Iter12_{act}_NorthB{i + 1}",
                    new Vector3(cx + 6.5f, 0f, 3.2f), 165f + (i % 2) * 25f,
                    ch2 ? 2.2f : 1.5f, ch2 ? kenney : null);
                Place(ch2 ? "Assets/Models/Factory12/cog-a.fbx"
                          : "Assets/Models/HQ/HQ_CratesBarrels.fbx",
                    $"Iter12_{act}_South{i + 1}",
                    new Vector3(cx + 3.5f, 0f, -3.3f), 20f + i * 15f,
                    1.1f, ch2 ? kenney : null);
            }
            Debug.Log($"[Iter12] {act} density placed");
        }

        private static void Zone(string name, float cx, float extra)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1.2f, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(18f, 4f, 9f);
            go.AddComponent<CameraPullbackZone>().extraDistance = extra;
        }

        private static void PullbackZones(string act, List<float> centers)
        {
            if (centers.Count == 0) return;
            Zone($"Iter12_PullEntry_{act}", centers[0], 2.5f);
            Zone($"Iter12_PullMirror_{act}", centers[centers.Count - 1], 2f);
            if (act.EndsWith("Act4") && centers.Count > 6)
                Zone($"Iter12_PullBoss_{act}", centers[6], 4f);
        }

        private static void MirrorSilver(string act)
        {
            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
            if (silver == null) return;
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!nm.Contains("Mirror") || nm.Contains("Threshold") || nm.Contains("Frame") ||
                    nm.Contains("Arch") || nm.Contains("Wall")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = silver;
                r.sharedMaterials = mats;
                n++;
            }
            Debug.Log($"[Iter12] {act} mirror silver={n}");
        }

        private static void Shot(Camera cam, string dir, string file, Vector3 pos, Vector3 look)
        {
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        private static void Capture(string act, List<float> centers)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", act.StartsWith("Ch2")
                    ? "Assets_Raw/Core/_previews/slice_ch2_v12"
                    : "Assets_Raw/Core/_previews/slice_ch1_v12"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            if (centers.Count == 0) return;
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 2f, -6.4f),
                new Vector3(centers[0] + 0.8f, 0.8f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 2f, -6.4f),
                new Vector3(centers[0] + 0.8f, 0.8f, 1.8f));
            for (int i = 0; i < centers.Count && i < 8; i++)
                Shot(cam, dir, $"{act}_Room{i + 1}.png",
                    new Vector3(centers[i] - 2.6f, 2.0f, -6.4f),
                    new Vector3(centers[i] + 0.8f, 0.8f, 1.8f));
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{act}_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
