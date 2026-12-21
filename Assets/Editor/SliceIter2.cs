using System.Collections.Generic;
using System.IO;
using Spiral.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 2: Room1 near-black + Room6 anime doll rejected.
    /// Readable mood lighting, white-blowout materials toned, giant doll =
    /// Horror Doll (Sketchfab, Lukas Bobor CC BY) scaled 3.1m patrolling,
    /// prison cell + carousel placed with real albedo materials.
    /// Snapshots every room to slice_ch1_v2 for frame gate.</summary>
    public static class SliceIter2
    {
        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static Material AlbedoMat(string name, string tex, Color tint, float smooth)
        {
            Directory.CreateDirectory("Assets/Materials/Slice");
            string path = $"Assets/Materials/Slice/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Slice2/{tex}.png");
            if (a) m.SetTexture("_BaseMap", a);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Slice2/{tex.Replace("_Image_0", "_Image_2")}.png");
            if (n && tex.EndsWith("_Image_0")) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Place(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, Material mat, float maxW = 9f)
        {
            string path = "Assets/Models/Slice2/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Slice2] missing " + path); return null; }
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one;
            var b = BoundsOf(go);
            float s = height / Mathf.Max(0.01f, b.size.y);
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
            Debug.Log($"[Slice2] placed {name} size={BoundsOf(go).size}");
            return go;
        }

        private static void ToneWhite(string contains, Color tint, float smooth)
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                Transform t = r.transform; bool hit = false;
                while (t != null) { if (t.name.Contains(contains)) { hit = true; break; } t = t.parent; }
                if (!hit) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var copy = new Material(mats[i]);
                    if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", tint);
                    if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", smooth);
                    if (copy.HasProperty("_Metallic")) copy.SetFloat("_Metallic", 0f);
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        public static void Run()
        {
            AssetDatabase.Refresh();
            FixCh1();
            Capture("Assets/Scenes/Ch1_Act1.unity", "slice_ch1_v2", 8, 28f);
            FixOpeningPrison();
            FixCh3Carousel();
            Debug.Log("[Slice2] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void FixCh1()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            // Remove anime doll + any previous iter2
            var kill = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Slice_GiantDoll" || t.name.StartsWith("Slice2_")) kill.Add(t.gameObject);
            foreach (var go in kill) if (go) Object.DestroyImmediate(go);

            var room6 = GameObject.Find("Slice_Room6");
            var dollMat = AlbedoMat("Slice2_HorrorDoll", "SL_HorrorDoll_Image_0",
                new Color(0.92f, 0.88f, 0.84f), 0.18f);
            float cx6 = 5 * 28f;
            var doll = Place(room6 ? room6.transform : null, "SL_HorrorDoll", "Slice2_GiantDoll",
                new Vector3(cx6, 0, 3.0f), 180f, 3.1f, dollMat, 2.2f);
            if (doll != null)
            {
                // Patrol root must sit at floor center: wrap so DollPatrol
                // position writes don't sink the offset mesh.
                var wrap = new GameObject("Slice2_DollPatrol");
                wrap.transform.SetParent(room6 ? room6.transform : null);
                wrap.transform.position = new Vector3(cx6, 0, 3.0f);
                doll.transform.SetParent(wrap.transform, true);
                var patrol = wrap.AddComponent<DollPatrol>();
                patrol.pointA = new Vector3(cx6 - 8f, 0, 3.0f);
                patrol.pointB = new Vector3(cx6 + 8f, 0, 3.0f);
                patrol.speed = 0.35f;
            }

            // Lighting balance: readable mood, no near-black, no blowout
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Point)
                {
                    bool warm = l.color.r > l.color.b;
                    l.intensity = warm ? 26f : 15f;
                    l.range = 17f;
                    l.shadows = LightShadows.None;
                }
                else if (l.type == LightType.Directional)
                {
                    l.color = new Color(0.62f, 0.74f, 0.8f);
                    l.intensity = 1.25f;
                }
            }
            // Camera-side soft fill per room so foreground never crushes black
            for (int i = 0; i < 8; i++)
            {
                var room = GameObject.Find($"Slice_Room{i + 1}");
                if (room == null) continue;
                var fg = new GameObject("Slice2_Fill");
                fg.transform.SetParent(room.transform);
                fg.transform.position = new Vector3(i * 28f - 3f, 3.1f, -3.2f);
                var fl = fg.AddComponent<Light>();
                fl.type = LightType.Point;
                fl.color = new Color(0.72f, 0.82f, 0.88f);
                fl.intensity = 13f; fl.range = 15f; fl.shadows = LightShadows.None;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.09f, 0.11f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.57f, 0.6f);

            // Lighten slice PBR tints (they multiplied textures too dark)
            foreach (var kv in new[] {
                ("Slice_Stone", new Color(0.88f, 0.9f, 0.92f)),
                ("Slice_StoneDark", new Color(0.72f, 0.76f, 0.8f)),
                ("Slice_Bone", new Color(0.72f, 0.69f, 0.62f)),
                ("Slice_Wood", new Color(0.85f, 0.74f, 0.62f)),
                ("Slice_Metal", new Color(0.7f, 0.73f, 0.75f)) })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Slice/{kv.Item1}.mat");
                if (m != null) { m.SetColor("_BaseColor", kv.Item2); EditorUtility.SetDirty(m); }
            }

            // White blowout: angel wings, mirror, candles, glass cases
            ToneWhite("Slice_Angel", new Color(0.58f, 0.6f, 0.62f), 0.12f);
            ToneWhite("Slice_Mirror", new Color(0.52f, 0.58f, 0.62f), 0.35f);
            ToneWhite("Slice_Candles", new Color(0.66f, 0.62f, 0.55f), 0.15f);
            ToneWhite("CaseGlass", new Color(0.35f, 0.48f, 0.5f, 0.55f), 0.4f);
            ToneWhite("GlassCase", new Color(0.55f, 0.6f, 0.6f), 0.25f);

            // Room1 foreground occluder: pull crates/angel back, clear camera lane
            var room1 = GameObject.Find("Slice_Room1");
            if (room1 != null)
                foreach (Transform ch in room1.transform)
                {
                    if (ch.name == "Slice_Crates") ch.position = new Vector3(9.5f, ch.position.y, 3.2f);
                    if (ch.name == "Slice_Angel") ch.position = new Vector3(-9.5f, ch.position.y, 3.3f);
                    if (ch.name == "Slice_Coffin") ch.position = new Vector3(3.5f, ch.position.y, 3.4f);
                }

            var camGo = GameObject.Find("Main Camera");
            if (camGo != null)
            {
                var cam = camGo.GetComponent<Camera>();
                if (cam != null) cam.backgroundColor = new Color(0.04f, 0.08f, 0.1f);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice2] Ch1 fixed");
        }

        private static void FixOpeningPrison()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var kill = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Slice2_")) kill.Add(t.gameObject);
            foreach (var go in kill) if (go) Object.DestroyImmediate(go);
            // Anchor at existing prison door if present, else origin offset
            Vector3 anchor = new Vector3(60f, 0, 0);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.Contains("PrisonDoor") || t.name.Contains("Prison"))
                { anchor = t.position; break; }
            var mat = AlbedoMat("Slice2_Prison", "SL_PrisonCell_Image_0",
                new Color(0.85f, 0.86f, 0.88f), 0.15f);
            var cell = Place(null, "SL_PrisonCell", "Slice2_PrisonCell",
                anchor + new Vector3(0, 0, 4.5f), 180f, 3.4f, mat, 8f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Point) { l.intensity = Mathf.Clamp(l.intensity, 10f, 26f); l.range = Mathf.Max(l.range, 14f); }
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.58f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            AssetDatabase.SaveAssets();
            SnapshotAt("slice_ch1_v2/Slice2_Prison.png",
                anchor + new Vector3(-3f, 2.2f, -4.5f), anchor + new Vector3(0, 1.2f, 4.5f));
            Debug.Log("[Slice2] prison placed anchor=" + anchor);
        }

        private static void FixCh3Carousel()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var kill = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Slice2_")) kill.Add(t.gameObject);
            foreach (var go in kill) if (go) Object.DestroyImmediate(go);
            Vector3 anchor = new Vector3(5 * 28f, 0, 3.2f); // Room6 carousel crowd
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Room6_Carousel_Crowd") { anchor = new Vector3(t.position.x, 0, 3.2f); break; }
            var mat = AlbedoMat("Slice2_Carousel", "SL_Carousel_Image_0",
                new Color(0.82f, 0.8f, 0.78f), 0.2f);
            Place(null, "SL_Carousel", "Slice2_Carousel", anchor, 180f, 3.6f, mat, 8f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Point) { l.intensity = Mathf.Clamp(l.intensity, 10f, 26f); l.range = Mathf.Max(l.range, 14f); }
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.58f);
            ToneWhite("Slice2_Carousel", new Color(0.82f, 0.8f, 0.78f), 0.2f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch3_Act1.unity");
            AssetDatabase.SaveAssets();
            SnapshotAt("slice_ch1_v2/Slice2_Carousel.png",
                anchor + new Vector3(-3.2f, 2.3f, -6.5f), anchor + new Vector3(0.5f, 1.3f, 0));
            Debug.Log("[Slice2] carousel placed anchor=" + anchor);
        }

        private static Camera SetupCam()
        {
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) { camGo = new GameObject("Main Camera"); camGo.AddComponent<Camera>(); }
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            return camGo.GetComponent<Camera>();
        }

        private static void SnapshotAt(string rel, Vector3 pos, Vector3 look)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews"));
            Directory.CreateDirectory(Path.Combine(dir, Path.GetDirectoryName(rel)));
            var cam = SetupCam();
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, rel), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
        }

        private static void Capture(string scenePath, string folder, int rooms, float spacing)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            for (int i = 0; i < rooms; i++)
            {
                float cx = i * spacing;
                SnapshotAt($"{folder}/Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.2f, 2.15f, -3.85f),
                    new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
            Debug.Log("[Slice2] captured " + rooms + " rooms -> " + folder);
        }
    }
}
