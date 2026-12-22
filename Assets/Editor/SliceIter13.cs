using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Iter13: Ch2 per-act identity (palette/fog/floor tint/
    /// signature props) + foreground slab rebuild; Ch3 Acts1-2 carnival
    /// quality (camera/lighting/density: carousel, ferris, circus wagon,
    /// big top, ticket booth, sign arch, clown statue, mirror maze).</summary>
    public static class SliceIter13
    {
        private static readonly string[] Acts =
            { "Ch2_Act1", "Ch2_Act2", "Ch2_Act3", "Ch2_Act4", "Ch3_Act1", "Ch3_Act2" };

        // act -> warm, accent, ambient, fog, floorTint
        private static readonly Dictionary<string, Color[]> Pal =
            new Dictionary<string, Color[]>
        {
            { "Ch2_Act1", new[]{ C(1f,.68f,.42f), C(.52f,.78f,.82f), C(.30f,.30f,.29f), C(.10f,.12f,.12f), C(.52f,.50f,.47f) } },
            { "Ch2_Act2", new[]{ C(.85f,.95f,.55f), C(.35f,.85f,.60f), C(.26f,.34f,.28f), C(.07f,.13f,.10f), C(.44f,.52f,.42f) } },
            { "Ch2_Act3", new[]{ C(1f,.52f,.34f), C(.95f,.62f,.30f), C(.34f,.27f,.24f), C(.14f,.09f,.07f), C(.56f,.44f,.38f) } },
            { "Ch2_Act4", new[]{ C(.75f,.85f,1f),  C(1f,.38f,.30f),  C(.25f,.29f,.38f), C(.08f,.10f,.16f), C(.42f,.46f,.56f) } },
            { "Ch3_Act1", new[]{ C(1f,.62f,.40f), C(.85f,.35f,.42f), C(.34f,.26f,.30f), C(.13f,.08f,.11f), C(.54f,.44f,.46f) } },
            { "Ch3_Act2", new[]{ C(1f,.72f,.45f), C(.45f,.75f,.85f), C(.28f,.30f,.36f), C(.09f,.11f,.15f), C(.46f,.48f,.54f) } },
        };
        private static Color C(float r, float g, float b) => new Color(r, g, b);

        public static void Run()
        {
            MakeMaterials();
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var centers = Centers(act);
                ApplyCamera(act);
                StageSpawn();
                if (act.StartsWith("Ch3")) { RoomLights(act, centers); Floors(act, centers); }
                else RecolorLights(act);
                SlabRebuild(act);
                if (act.StartsWith("Ch3")) ToneSaturated(act);
                Density(act, centers);
                PullbackZones(act, centers);
                MirrorSilver();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Capture(act, centers);
                Debug.Log($"[Iter13] {act} DONE centers={string.Join(",", centers.Select(c => c.ToString("0")))}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter13] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static List<float> Centers(string act)
        {
            if (act.StartsWith("Ch3"))
                return Enumerable.Range(0, 8).Select(i => i * 60f).ToList();
            var xs = new List<float>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name == "Chandelier")
                    xs.Add(go.transform.position.x);
            xs.Sort();
            var outp = new List<float>();
            foreach (var x in xs)
                if (outp.Count == 0 || x - outp[outp.Count - 1] > 5f) outp.Add(x);
            if (outp.Count != 8)
                Debug.LogWarning($"[Iter13] {act} centers={outp.Count}: {string.Join(",", outp)}");
            return outp;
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
            foreach (var kv in Pal)
                Mat($"Iter13_Floor_{kv.Key}", kv.Value[4], 0.18f, tiles, new Vector2(6f, 6f));
            Mat("Iter13_SlabStone", new Color(0.40f, 0.38f, 0.36f), 0.15f, tiles, new Vector2(3f, 3f));
            Mat("Iter13_WagonWood", new Color(0.42f, 0.30f, 0.24f), 0.2f);
            Mat("Iter13_CarnivalMuted", new Color(0.46f, 0.36f, 0.34f), 0.2f);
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
                AddLight($"Iter13_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f), p[0], 26f, 18f);
                AddLight($"Iter13_{act}_R{i + 1}Accent", new Vector3(cx + 8f, 1.9f, 2.8f), p[1], 15f, 16f);
                AddLight($"Iter13_{act}_R{i + 1}FG", new Vector3(cx + 2f, 1.6f, -3.4f),
                    new Color(1f, 0.78f, 0.55f), 15f, 14f);
            }
        }

        private static void RecolorLights(string act)
        {
            var p = Pal[act];
            int n = 0;
            foreach (var li in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                string nm = li.gameObject.name;
                if (!nm.StartsWith("Iter12_")) continue;
                li.color = nm.Contains("Teal") ? p[1] : p[0];
                n++;
            }
            var floor = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Iter13_Floor_{act}.mat");
            int f = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("Floor") && floor) { r.sharedMaterial = floor; f++; }
            Debug.Log($"[Iter13] {act} lights recolored={n} floors tinted={f}");
        }

        private static void Floors(string act, List<float> centers)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Iter13_Floor_{act}.mat");
            float spacing = centers.Count > 1 ? centers[1] - centers[0] : 28f;
            int n = 0, norm = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.name.Contains("Floor")) continue;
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
            Debug.Log($"[Iter13] {act} floors={n} normalized={norm} spacing={spacing:0.0}");
        }

        /// <summary>Foreground platform slabs: wide flat south blockers.
        /// Shrink height, push north, stone-tone so they read as low
        /// platforms instead of blank slabs eating the frame.</summary>
        private static void SlabRebuild(string act)
        {
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter13_SlabStone.mat");
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                string nm = r.gameObject.name;
                if (nm.Contains("Floor") || nm.Contains("Wall") || nm.Contains("Iter") ||
                    nm.Contains("Cart") || nm.Contains("Belt") || nm.Contains("Conveyor") ||
                    nm.Contains("Case") || nm.Contains("Mirror") || nm.Contains("SouthWall"))
                    continue;
                var b = r.bounds;
                bool slab = (b.size.x >= 7f && b.size.y <= 1.4f && b.size.y > 0.05f &&
                    b.center.z <= -2.6f && b.center.y < 1.6f) ||
                    (nm.StartsWith("DressS") && b.size.x >= 4f && b.center.z <= -3f);
                if (!slab) continue;
                var t = r.transform;
                var s = t.localScale;
                t.localScale = new Vector3(s.x, s.y * 0.45f, s.z);
                t.position += new Vector3(0f, -b.size.y * 0.27f, 0.9f);
                if (stone) r.sharedMaterial = stone;
                n++;
                Debug.Log($"[Iter13] {act} slab {nm} size={b.size} center={b.center}");
            }
            var south = Mat("Iter13_FloorSouth", new Color(0.30f, 0.29f, 0.28f), 0.12f,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Slice_StoneTiles.png"),
                new Vector2(6f, 6f));
            int sf = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name == "FloorM2" && r.bounds.center.z < -1f)
                { r.sharedMaterial = south; sf++; }
            Debug.Log($"[Iter13] {act} slabs rebuilt={n} south floors darkened={sf}");
        }

        private static GameObject Place(string assetPath, string name, Vector3 pos,
            float rotY, float height, Material mat)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogWarning("[Iter13] missing " + assetPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (mat != null) foreach (var r in rends) r.sharedMaterial = mat;
            else if (assetPath.Contains("Carnival13") || assetPath.Contains("SL_Carousel") ||
                     assetPath.Contains("HQ_Ferris"))
            {
                // Muted horror carnival palette, cycled per renderer so
                // props keep multi-tone read without garish toy colors.
                var cols = new[]{ new Color(.32f,.16f,.18f), new Color(.16f,.28f,.30f),
                    new Color(.45f,.40f,.34f), new Color(.42f,.32f,.18f) };
                for (int i = 0; i < rends.Length; i++)
                    rends[i].sharedMaterial = Mat($"Iter13_Carn{i % 4}", cols[i % 4], 0.2f);
            }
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
            if (centers.Count < 8) return;
            var kenney = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter12_KenneyDark.mat");
            if (act.StartsWith("Ch2"))
            {
                // Signature identity props per act, north-center large.
                string[][] sig =
                {
                    new[]{ "Assets/Models/HQ/HQ_Conveyor.fbx", "Assets/Models/Factory12/hopper-high-square.fbx" },
                    new[]{ "Assets/Models/Factory12/pipe-large-valve.fbx", "Assets/Models/Factory12/machine.fbx" },
                    new[]{ "Assets/Models/Factory12/scanner-high.fbx", "Assets/Models/Factory12/machine-fortified.fbx" },
                    new[]{ "Assets/Models/Factory12/machine-fortified.fbx", "Assets/Models/Factory12/hopper-high-square.fbx" },
                };
                int ai = act[act.Length - 1] - '1';
                for (int i = 0; i < 8; i++)
                {
                    string asset = sig[ai][i % 2];
                    Place(asset, $"Iter13_{act}_Sig{i + 1}",
                        new Vector3(centers[i] + 0.5f, 0f, 3.4f), 180f + (i % 3 - 1) * 10f,
                        3.1f, asset.Contains("Factory12") ? kenney : null);
                }
            }
            else
            {
                string C13 = "Assets/Models/Carnival13/";
                string[] north1 =
                {
                    C13 + "carnival_sign_arch.fbx", "Assets/Models/HQ/HQ_Mirror.fbx",
                    C13 + "evil_clown_statue.fbx", C13 + "ticket_booth.fbx",
                    C13 + "mirror_maze_front.fbx", "Assets/Models/Slice2/SL_Carousel.fbx",
                    C13 + "circus_wagon.fbx", C13 + "mirror_maze_front.fbx",
                };
                string[] north2 =
                {
                    C13 + "big_top_tent.fbx", C13 + "ring_toss_stall.fbx",
                    C13 + "duck_shooting_gallery.fbx", C13 + "strength_tester.fbx",
                    C13 + "fortune_teller_tent.fbx", C13 + "swing_chair_ride.fbx",
                    C13 + "haunted_house.fbx", C13 + "circus_wagon.fbx",
                };
                string[] south =
                {
                    C13 + "popcorn_cart.fbx", C13 + "string_lights_pole.fbx",
                    C13 + "cotton_candy_stand.fbx", C13 + "string_lights_pole.fbx",
                    C13 + "popcorn_cart.fbx", C13 + "string_lights_pole.fbx",
                    C13 + "cotton_candy_stand.fbx", C13 + "string_lights_pole.fbx",
                };
                var north = act.EndsWith("Act1") ? north1 : north2;
                var wagonMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter13_WagonWood.mat");
                for (int i = 0; i < 8; i++)
                {
                    float cx = centers[i];
                    bool wagon = north[i].Contains("circus_wagon");
                    Place(north[i], $"Iter13_{act}_North{i + 1}",
                        new Vector3(cx - 4f, 0f, 3.3f), 180f + (i % 3 - 1) * 12f,
                        i == 5 && act.EndsWith("Act1") ? 4.2f : 3.0f,
                        wagon ? wagonMat : null);
                    Place(south[i], $"Iter13_{act}_South{i + 1}",
                        new Vector3(cx + 4.5f, 0f, -3.3f), 15f + i * 18f, 1.2f, null);
                    Place(C13 + "string_lights_pole.fbx", $"Iter13_{act}_Pole{i + 1}",
                        new Vector3(cx + 7f, 0f, 3.2f), 170f, 2.6f, null);
                }
                // Ferris backdrop entry + mirror rooms, huge scale read.
                Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter13_{act}_FerrisEntry",
                    new Vector3(centers[0] + 2f, 0f, 6.5f), 180f, 9f, null);
                Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter13_{act}_FerrisExit",
                    new Vector3(centers[7] + 2f, 0f, 6.5f), 195f, 9f, null);
            }
            Debug.Log($"[Iter13] {act} density placed");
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
            Debug.Log($"[Iter13] {act} saturated toned={n}");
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
            Zone($"Iter13_PullEntry_{act}", centers[0], 2.5f);
            Zone($"Iter13_PullMirror_{act}", centers[centers.Count - 1], 2f);
            if (centers.Count > 6) Zone($"Iter13_PullReveal_{act}", centers[6], act.StartsWith("Ch3") ? 3.5f : 4f);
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
                    nm.Contains("Arch") || nm.Contains("Wall") || nm.Contains("Iter13")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = silver;
                r.sharedMaterials = mats;
                n++;
            }
            Debug.Log($"[Iter13] mirror silver={n}");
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
                    ? "Assets_Raw/Core/_previews/slice_ch2_v13"
                    : "Assets_Raw/Core/_previews/slice_ch3_v13"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) { Debug.LogWarning("[Iter13] no Main Camera " + act); return; }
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
