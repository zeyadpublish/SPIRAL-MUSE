using System.Collections.Generic;
using System.IO;
using Spiral.CameraRig;
using Spiral.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Vertical slice rebuild (Zeyad: only UI good). Opening rebuilt
    /// from real Sketchfab assets; Ch1 Act1 restyled in place: HQ Sketchfab
    /// dressing every room, PBR stone/bone/wood, no green flood sheets, no
    /// T-pose doll (HQ doll patrols), foreground occlusion pillars, capped
    /// warm practicals, deep-teal fog, closer low diorama camera.</summary>
    public static class SliceBuilder
    {
        private static Material _stone, _stoneDark, _bone, _wood, _metal;

        public static void BuildAll()
        {
            OpeningBuilder.Build();
            RestyleCh1();
            CaptureCh1();
            Debug.Log("[Slice] BUILD ALL DONE");
            EditorApplication.Exit(0);
        }

        private static Material Pbr(string name, string set, Color tint, float tiling, float smooth)
        {
            Directory.CreateDirectory("Assets/Materials/Slice");
            string path = $"Assets/Materials/Slice/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Quality/{set}_albedo.png");
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Quality/{set}_normal.png");
            var r = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Quality/{set}_rough.png");
            if (a) m.SetTexture("_BaseMap", a);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            if (r) m.SetTexture("_MetallicGlossMap", r);
            m.mainTextureScale = new Vector2(tiling, tiling);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", set == "metal" ? 0.65f : 0f);
            m.SetFloat("_Smoothness", smooth);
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

        private static GameObject PlaceHQ(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, float maxW = 7f, bool collide = true)
        {
            string path = "Assets/Models/HQ/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Slice] missing " + path); return null; }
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
            if (collide)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh; mc.convex = false;
                }
            return go;
        }

        private static GameObject PlaceKK(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height, Material mat)
        {
            string path = "Assets/Models/Itch/Ch1/" + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Slice] missing " + path); return null; }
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
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh; mc.convex = false;
            }
            return go;
        }

        private static GameObject PlaceMixamo(Transform parent, string model, string name,
            Vector3 pos, float rotY, float height)
        {
            string path = (model.StartsWith("CORE_") ? "Assets/Models/Core/" : "Assets/Models/Mixamo/") + model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Slice] missing " + path); return null; }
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
            var anim = go.GetComponentInChildren<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animations/ArcherMixamo.controller");
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            return go;
        }

        private static string AncestorName(Transform t)
        {
            var names = new List<string>();
            while (t != null) { names.Add(t.name); t = t.parent; }
            return string.Join("/", names);
        }

        public static void RestyleCh1()
        {
            _stone = Pbr("Slice_Stone", "stone", new Color(0.62f, 0.66f, 0.68f), 2.5f, 0.32f);
            _stoneDark = Pbr("Slice_StoneDark", "stone", new Color(0.45f, 0.49f, 0.53f), 5f, 0.3f);
            _bone = Pbr("Slice_Bone", "bone", new Color(0.85f, 0.82f, 0.74f), 1.5f, 0.2f);
            _wood = Pbr("Slice_Wood", "wood", new Color(0.62f, 0.5f, 0.4f), 1.5f, 0.25f);
            _metal = Pbr("Slice_Metal", "metal", new Color(0.55f, 0.58f, 0.6f), 1.5f, 0.55f);

            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            // Remove green flood sheets + T-pose doll + old slice dressing
            var kill = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "FloodWater" || t.name == "GiantDoll_Silhouette" ||
                    t.name.StartsWith("Slice_") || t.name.StartsWith("HQSwap_") || t.name == "DeadTree")
                    kill.Add(t.gameObject);
            foreach (var go in kill) if (go) Object.DestroyImmediate(go);

            // PBR re-skin by role
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string a = AncestorName(r.transform);
                if (a.Contains("Archer") || a.Contains("Tinkerer")) continue;
                if (a.Contains("Floor")) r.sharedMaterial = _stoneDark;
                else if (a.Contains("NorthWall") || a.Contains("SouthWall") ||
                         a.Contains("Arch") || a.Contains("Pillar") || a.Contains("Crypt") ||
                         a.Contains("Shrine") || a.Contains("Block") || a.Contains("Stairs"))
                    r.sharedMaterial = _stone;
                else if (a.Contains("Coffin") || a.Contains("Grave") || a.Contains("Bone") ||
                         a.Contains("Ribcage") || a.Contains("Skull"))
                    r.sharedMaterial = _bone;
                else if (a.Contains("Bench") || a.Contains("Box") || a.Contains("Barrel") ||
                         a.Contains("Debris"))
                    r.sharedMaterial = _wood;
                else if (a.Contains("Fence") || a.Contains("Gate") || a.Contains("Chain"))
                    r.sharedMaterial = _metal;
            }

            var root = GameObject.Find("Ch1_Act1_Necropolis");
            var slice = new GameObject("Slice_Dressing");
            if (root) slice.transform.SetParent(root.transform);

            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                var room = new GameObject($"Slice_Room{i + 1}");
                room.transform.SetParent(slice.transform);
                var lg = new GameObject("Slice_Light");
                lg.transform.SetParent(room.transform);
                lg.transform.position = new Vector3(cx, 2.7f, 0.6f);
                var pl = lg.AddComponent<Light>();
                pl.type = LightType.Point; pl.color = new Color(1f, 0.68f, 0.42f);
                pl.intensity = 15f; pl.range = 13f; pl.shadows = LightShadows.None;
                var lg2 = new GameObject("Slice_LightTeal");
                lg2.transform.SetParent(room.transform);
                lg2.transform.position = new Vector3(cx - 7f, 2.4f, -1.5f);
                var pl2 = lg2.AddComponent<Light>();
                pl2.type = LightType.Point; pl2.color = new Color(0.45f, 0.7f, 0.8f);
                pl2.intensity = 8f; pl2.range = 11f; pl2.shadows = LightShadows.None;
                PlaceHQ(room.transform, "HQ_Lantern", "Slice_Lantern",
                    new Vector3(cx - 4.6f, 0f, 2.9f), 20f, 0.85f);
                PlaceKK(room.transform, "KK_candle_triple", "Slice_Candles",
                    new Vector3(cx + 4.8f, 0f, -2.7f), 35f, 0.6f, _bone);
                switch (i)
                {
                    case 0:
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_Angel", new Vector3(cx - 7.5f, 0, 3f), 165f, 2.6f);
                        PlaceHQ(room.transform, "HQ_CratesBarrels", "Slice_Crates", new Vector3(cx + 7.6f, 0, 2.8f), -30f, 1.7f);
                        PlaceHQ(room.transform, "HQ_Coffin", "Slice_Coffin", new Vector3(cx + 2.5f, 0, 3.35f), 178f, 0.95f);
                        break;
                    case 1:
                        PlaceHQ(room.transform, "HQ_Coffin", "Slice_CoffinA", new Vector3(cx - 5f, 0, 3.3f), 172f, 0.95f);
                        PlaceHQ(room.transform, "HQ_Coffin", "Slice_CoffinB", new Vector3(cx + 1f, 0, 3.3f), 188f, 0.95f);
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_Angel", new Vector3(cx + 8f, 0, 3f), 195f, 2.6f);
                        break;
                    case 2:
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_AngelA", new Vector3(cx - 3.4f, 0, 3.2f), 175f, 2.5f);
                        PlaceHQ(room.transform, "HQ_Coffin", "Slice_CoffinCase", new Vector3(cx + 3.4f, 0, 3.35f), 180f, 0.95f);
                        PlaceHQ(room.transform, "HQ_Lantern", "Slice_LanternCase", new Vector3(cx, 0, -3.3f), 8f, 0.9f);
                        break;
                    case 3:
                        PlaceHQ(room.transform, "HQ_CratesBarrels", "Slice_Crates", new Vector3(cx - 6.5f, 0, 2.9f), 15f, 1.8f);
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_Angel", new Vector3(cx + 8.2f, 0, 3f), 185f, 2.6f);
                        break;
                    case 4:
                        PlaceHQ(room.transform, "HQ_CratesBarrels", "Slice_CratesA", new Vector3(cx - 7f, 0, -2.9f), -15f, 1.7f);
                        PlaceHQ(room.transform, "HQ_CratesBarrels", "Slice_CratesB", new Vector3(cx + 7.8f, 0, 2.9f), 40f, 1.7f);
                        break;
                    case 5:
                        var doll = PlaceMixamo(room.transform, "CORE_Char_PlushAlt", "Slice_GiantDoll",
                            new Vector3(cx, 0, 3.05f), 180f, 3.1f);
                        if (doll != null)
                        {
                            var patrol = doll.AddComponent<DollPatrol>();
                            patrol.pointA = new Vector3(cx - 8f, 0, 3.05f);
                            patrol.pointB = new Vector3(cx + 8f, 0, 3.05f);
                        }
                        PlaceHQ(room.transform, "HQ_Beetle", "Slice_Beetle", new Vector3(cx - 6f, 0, -2.6f), 65f, 0.55f);
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_Angel", new Vector3(cx + 8.6f, 0, 3.2f), 190f, 2.5f);
                        break;
                    case 6:
                        PlaceHQ(room.transform, "HQ_CratesBarrels", "Slice_Crates", new Vector3(cx + 8f, 0, -2.9f), 25f, 1.7f);
                        PlaceHQ(room.transform, "HQ_Lantern", "Slice_Lantern2", new Vector3(cx - 8f, 0, 2.9f), 0f, 0.85f);
                        break;
                    case 7:
                        PlaceHQ(room.transform, "HQ_Mirror", "Slice_Mirror", new Vector3(cx + 6.8f, 0, 3.3f), 180f, 2.9f);
                        PlaceHQ(room.transform, "HQ_Angel", "Slice_Angel", new Vector3(cx - 7.8f, 0, 3f), 170f, 2.6f);
                        break;
                }
            }

            // Mood: capped warm practicals, deep teal fog, dim ambient
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Point)
                {
                    l.intensity = Mathf.Min(l.intensity, 16f);
                    l.range = 12f;
                    l.shadows = LightShadows.None;
                }
                else if (l.type == LightType.Directional)
                {
                    l.color = new Color(0.55f, 0.68f, 0.74f);
                    l.intensity = 0.75f;
                }
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.06f, 0.075f);
            RenderSettings.fogDensity = 0.013f;
            RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.49f);

            // Closer low diorama camera
            var camGo = GameObject.Find("Main Camera");
            if (camGo != null)
            {
                var dio = camGo.GetComponent<SplineDioramaCamera>();
                if (dio != null)
                {
                    dio.baseDistance = 5.7f; dio.minDistance = 4.7f; dio.maxDistance = 7.6f;
                    dio.offsetDirection = new Vector3(0f, 0.34f, -1f);
                    dio.interiorMaxAbsZ = 3.75f; dio.interiorMaxY = 2.9f;
                    dio.lookHeight = 0.5f;
                }
                var cam = camGo.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.fieldOfView = 40f;
                    cam.backgroundColor = new Color(0.02f, 0.045f, 0.055f);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice] Ch1 restyle DONE");
        }

        public static void CaptureCh1()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var dio = camGo.GetComponent<SplineDioramaCamera>();
            if (dio != null) dio.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                camGo.transform.position = new Vector3(cx - 2.2f, 2.15f, -3.85f);
                camGo.transform.LookAt(new Vector3(cx + 0.8f, 0.85f, 1.8f));
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Slice_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
            if (dio != null) dio.enabled = true;
            Debug.Log("[Slice] captured 8 rooms -> " + dir);
        }
    }
}
