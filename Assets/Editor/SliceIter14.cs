using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Iter14: fix Ch3 Acts1-2 giant tilted/foreground props +
    /// carousel angle/placement; carnival quality pass on new Ch3 Act3
    /// Gauntlet; capture all 24 rooms (true 56m centers); cumulative
    /// auditor Acts1-3.</summary>
    public static class SliceIter14
    {
        private static readonly string[] Acts = { "Ch3_Act1", "Ch3_Act2", "Ch3_Act3" };
        private static Color C(float r, float g, float b) => new Color(r, g, b);
        // warm, accent, ambient, fog, floorTint per act
        private static readonly Dictionary<string, Color[]> Pal =
            new Dictionary<string, Color[]>
        {
            { "Ch3_Act1", new[]{ C(1f,.62f,.40f), C(.85f,.35f,.42f), C(.34f,.26f,.30f), C(.13f,.08f,.11f), C(.54f,.44f,.46f) } },
            { "Ch3_Act2", new[]{ C(1f,.72f,.45f), C(.45f,.75f,.85f), C(.28f,.30f,.36f), C(.09f,.11f,.15f), C(.46f,.48f,.54f) } },
            { "Ch3_Act3", new[]{ C(1f,.70f,.38f), C(.62f,.45f,.95f), C(.30f,.26f,.38f), C(.10f,.08f,.15f), C(.48f,.42f,.54f) } },
        };

        public static void Run()
        {
            MakeMaterials();
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var centers = Enumerable.Range(0, 8).Select(i => i * 56f).ToList();
                ApplyCamera(act);
                StageSpawn();
                FixTiltedGiants(act);
                FixCarousel(act);
                if (act == "Ch3_Act3")
                {
                    RoomLights(act, centers);
                    Floors(act);
                    ToneSaturated(act);
                    Density(act, centers);
                    PullbackZones(act, centers);
                    MirrorSilver();
                }
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Capture(act, centers);
                Debug.Log($"[Iter14] {act} DONE");
            }
            // Cumulative auditor Acts1-3 additive.
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act2.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act3.unity", OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch3_cumulative_audit.txt")), report.ToTable());
            Debug.Log("[Iter14] CUMULATIVE AUDIT Acts1-3\n" + report.ToTable());
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter14] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static Material Mat(string name, Color col, float smooth, Texture tex = null, Vector2? scale = null)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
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
            Mat("Iter14_Floor_Ch3_Act3", Pal["Ch3_Act3"][4], 0.18f, tiles, new Vector2(6f, 6f));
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
            var p = Pal[act];
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.fogColor = p[3];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = p[2];
            LightmapSettings.lightmaps = new LightmapData[0];
        }

        private static void StageSpawn()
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

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) if (r.enabled) b.Encapsulate(r.bounds);
            return b;
        }

        private static Transform PropRoot(Transform t)
        {
            // Walk up to the direct child of a Room*/act root.
            while (t.parent != null && !t.parent.name.StartsWith("Room") &&
                   !t.parent.name.Contains("Carnevale") && t.parent.parent != null)
                t = t.parent;
            return t;
        }

        /// <summary>Giant tilted props (cannon/strength/dressing scaled by
        /// height only, huge length) + south foreground blockers: shrink to
        /// sane size, ground, push to wall lanes.</summary>
        private static void FixTiltedGiants(string act)
        {
            string[] keep = { "Tent", "Ferris", "Coaster", "Arch", "Carousel", "Haunted",
                "Wall", "Floor", "MirrorMaze", "Maze", "BigTop", "Iter13", "Swing",
                "House", "Fence", "StringLights", "Sign", "Mirror", "Shard", "Handprint",
                "Audience", "Seated", "Ringmaster", "Archer", "Tinkerer", "Gate", "Winch" };
            var done = new HashSet<Transform>();
            int shrunk = 0, fg = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var root = PropRoot(r.transform);
                if (done.Contains(root)) continue;
                string nm = root.name;
                if (keep.Any(k => nm.Contains(k))) continue;
                var b = BoundsOf(root.gameObject);
                float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
                bool giant = maxDim > 5.5f && b.center.y > -1f;
                bool blocker = b.center.z < -2.7f && b.size.y > 1.9f && b.size.x > 1.7f;
                if (!giant && !blocker) continue;
                done.Add(root);
                float target = giant ? 3.2f : 2.2f;
                float s = target / Mathf.Max(0.01f, maxDim);
                if (s >= 1f) s = 0.55f;
                root.localScale *= s;
                var b2 = BoundsOf(root.gameObject);
                float z = root.position.z;
                if (Mathf.Abs(z) < 3.0f) z = (z < 0 ? -3.4f : 3.4f);
                root.position += new Vector3(0f, -b2.min.y, z - root.position.z);
                if (giant) shrunk++; else fg++;
                Debug.Log($"[Iter14] {act} fix {nm} maxDim={maxDim:0.0} scale={s:0.00} center={b.center}");
            }
            Debug.Log($"[Iter14] {act} giants shrunk={shrunk} fg blockers={fg}");
        }

        /// <summary>Carousel read as a floating disc: move to backdrop lane,
        /// angle it, warm light under the roof so poles/horses read.</summary>
        private static void FixCarousel(string act)
        {
            int n = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (!go.name.Contains("Carousel")) continue;
                if (go.GetComponentInChildren<Renderer>(true) == null) continue;
                var b = BoundsOf(go);
                if (b.size.y < 1f) continue;
                var pos = go.transform.position;
                go.transform.position = new Vector3(pos.x, pos.y - b.min.y, 5.6f);
                var e = go.transform.rotation.eulerAngles;
                go.transform.rotation = Quaternion.Euler(0f, 28f, 0f);
                string lname = $"Iter14_CarouselLight_{go.name}_{Mathf.RoundToInt(pos.x)}";
                var old = GameObject.Find(lname);
                if (old) Object.DestroyImmediate(old);
                var lg = new GameObject(lname);
                lg.transform.position = new Vector3(pos.x, 2.1f, 3.6f);
                var li = lg.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(1f, 0.66f, 0.40f);
                li.intensity = 30f; li.range = 15f;
                n++;
                Debug.Log($"[Iter14] {act} carousel {go.name} bounds={b.size} -> z5.6 yaw28");
            }
            Debug.Log($"[Iter14] {act} carousels fixed={n}");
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
            var p = Pal[act];
            for (int i = 0; i < centers.Count; i++)
            {
                float cx = centers[i];
                AddLight($"Iter14_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f), p[0], 26f, 18f);
                AddLight($"Iter14_{act}_R{i + 1}Accent", new Vector3(cx + 8f, 1.9f, 2.8f), p[1], 15f, 16f);
                AddLight($"Iter14_{act}_R{i + 1}FG", new Vector3(cx + 2f, 1.6f, -3.4f),
                    new Color(1f, 0.78f, 0.55f), 15f, 14f);
            }
        }

        private static void Floors(string act)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Iter14_Floor_{act}.mat");
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("Floor") && mat) { r.sharedMaterial = mat; n++; }
            Debug.Log($"[Iter14] {act} floors={n}");
        }

        private static void ToneSaturated(string act)
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.name.StartsWith("Iter")) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    Color c = m.GetColor("_BaseColor");
                    Color.RGBToHSV(c, out float h, out float sat, out float v);
                    if (sat > 0.5f && v > 0.3f)
                    {
                        var clone = new Material(m);
                        clone.SetColor("_BaseColor", Color.HSVToRGB(h, sat * 0.38f, v * 0.72f));
                        mats[i] = clone; changed = true; n++;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
            Debug.Log($"[Iter14] {act} saturated toned={n}");
        }

        private static GameObject Place(string assetPath, string name, Vector3 pos,
            float rotY, float height, Material mat)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogWarning("[Iter14] missing " + assetPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (mat != null) foreach (var r in rends) r.sharedMaterial = mat;
            else
            {
                var cols = new[]{ new Color(.30f,.18f,.34f), new Color(.16f,.28f,.30f),
                    new Color(.45f,.40f,.34f), new Color(.42f,.32f,.18f) };
                for (int i = 0; i < rends.Length; i++)
                    rends[i].sharedMaterial = Mat($"Iter14_Carn{i % 4}", cols[i % 4], 0.2f);
            }
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                // Scale by max dimension cap too: no giant tilted lengths.
                float s = height / Mathf.Max(0.01f, b.size.y);
                float maxDim = Mathf.Max(b.size.x, b.size.z) * s;
                if (maxDim > 6f) s *= 6f / maxDim;
                go.transform.localScale *= s;
                b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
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
            string C13 = "Assets/Models/Carnival13/";
            string[] north =
            {
                C13 + "evil_clown_statue.fbx", C13 + "ticket_booth.fbx",
                C13 + "big_top_tent.fbx", C13 + "mirror_maze_front.fbx",
                "Assets/Models/HQ/HQ_Mirror.fbx", "Assets/Models/Slice2/SL_Carousel.fbx",
                C13 + "haunted_house.fbx", C13 + "circus_wagon.fbx",
            };
            string[] south =
            {
                C13 + "popcorn_cart.fbx", C13 + "string_lights_pole.fbx",
                C13 + "cotton_candy_stand.fbx", C13 + "string_lights_pole.fbx",
                C13 + "popcorn_cart.fbx", C13 + "string_lights_pole.fbx",
                C13 + "cotton_candy_stand.fbx", C13 + "string_lights_pole.fbx",
            };
            var wagonMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter13_WagonWood.mat");
            for (int i = 0; i < 8; i++)
            {
                float cx = centers[i];
                bool wagon = north[i].Contains("circus_wagon");
                bool carousel = north[i].Contains("SL_Carousel");
                Place(north[i], $"Iter14_{act}_North{i + 1}",
                    new Vector3(cx - 4f, 0f, carousel ? 5.6f : 3.3f),
                    carousel ? 28f : 180f + (i % 3 - 1) * 12f,
                    carousel ? 4.6f : 3.0f, wagon ? wagonMat : null);
                Place(south[i], $"Iter14_{act}_South{i + 1}",
                    new Vector3(cx + 4.5f, 0f, -3.3f), 15f + i * 18f, 1.2f, null);
                Place(C13 + "string_lights_pole.fbx", $"Iter14_{act}_Pole{i + 1}",
                    new Vector3(cx + 7f, 0f, 3.2f), 170f, 2.6f, null);
            }
            Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter14_{act}_FerrisEntry",
                new Vector3(centers[0] + 2f, 0f, 6.5f), 180f, 9f, null);
            Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter14_{act}_FerrisExit",
                new Vector3(centers[7] + 2f, 0f, 6.5f), 195f, 9f, null);
            Debug.Log($"[Iter14] {act} density placed");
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
            Zone($"Iter14_PullEntry_{act}", centers[0], 2.5f);
            Zone($"Iter14_PullMirror_{act}", centers[7], 2f);
            Zone($"Iter14_PullReveal_{act}", centers[5], 3.5f);
        }

        private static void MirrorSilver()
        {
            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
            if (silver == null) return;
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!nm.Contains("Mirror") || nm.Contains("Threshold") || nm.Contains("Frame") ||
                    nm.Contains("Arch") || nm.Contains("Wall") || nm.Contains("Iter14") ||
                    nm.Contains("Shard") || nm.Contains("Maze")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = silver;
                r.sharedMaterials = mats;
                n++;
            }
            Debug.Log($"[Iter14] mirror silver={n}");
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
                "..", "Assets_Raw/Core/_previews/slice_ch3_v14"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) { Debug.LogWarning("[Iter14] no Main Camera " + act); return; }
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            // Lower side-on angle: carousel roofs read as roofs, not discs.
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 1.7f, -6.8f),
                new Vector3(centers[0] + 0.8f, 0.9f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 1.7f, -6.8f),
                new Vector3(centers[0] + 0.8f, 0.9f, 1.8f));
            for (int i = 0; i < 8; i++)
                Shot(cam, dir, $"{act}_Room{i + 1}.png",
                    new Vector3(centers[i] - 2.6f, 1.7f, -6.8f),
                    new Vector3(centers[i] + 0.8f, 0.9f, 1.8f));
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{act}_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
