using System.IO;
using Spiral.CameraRig;
using Spiral.Coop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Ch1 slice iteration 3: readable Room1 floor, pullback zones,
    /// early weight puzzle, capture all rooms for frame gate.</summary>
    public static class SliceIter3
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_Stone.mat");
            var stoneDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_StoneDark.mat");
            // Readable floor: lighter stone, finer tiling so slabs read at diorama distance.
            var tiles = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Slice_StoneTiles.png");
            if (stone != null)
            {
                stone.SetColor("_BaseColor", new Color(0.85f, 0.87f, 0.89f));
                if (tiles != null) stone.SetTexture("_BaseMap", tiles);
                stone.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
            }
            // Remove brown cloth/dress mounds + ground the doll.
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                if ((n.StartsWith("Dress_") || n.StartsWith("Cloth")) && r.bounds.size.x > 3f)
                    r.enabled = false;
                if (n.Contains("HorrorDoll") || n.Contains("GiantDoll"))
                {
                    var p = r.transform.position; p.y -= 0.35f; r.transform.position = p;
                }
            }
            if (stoneDark != null)
            {
                stoneDark.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.7f));
                stoneDark.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
            }
            int floors = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                var b = r.bounds;
                bool flatFloor = b.size.y < 0.6f && b.size.x > 4f && b.center.y < 0.4f;
                if ((n.Contains("Floor") || flatFloor) && stone != null &&
                    !n.Contains("Archer") && !n.Contains("Tinkerer"))
                { r.sharedMaterial = stone; floors++; }
            }
            // Floors were 700m planes: normalize each to room footprint.
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.name.Contains("Floor")) continue;
                var b = r.bounds;
                if (b.size.x > 40f)
                {
                    var s = r.transform.localScale;
                    r.transform.localScale = new Vector3(
                        s.x * 28f / b.size.x, s.y, s.z * 9f / Mathf.Max(0.01f, b.size.z));
                }
            }
            Debug.Log("[Iter3] floors reskinned=" + floors);

            // Room 1 readable light: warm practical + teal fill, no near-black wall.
            AddLight("Iter3_Room1Warm", new Vector3(0f, 2.6f, -0.5f), new Color(1f, 0.72f, 0.45f), 22f, 14f);
            AddLight("Iter3_Room1Teal", new Vector3(-7f, 2.2f, 1.5f), new Color(0.45f, 0.72f, 0.82f), 12f, 12f);
            AddLight("Iter3_Room1WallWash", new Vector3(-2f, 2.4f, 1.8f), new Color(0.9f, 0.75f, 0.55f), 26f, 16f);
            AddLight("Iter3_Room1WallWash2", new Vector3(6f, 2.4f, 1.8f), new Color(0.55f, 0.75f, 0.85f), 18f, 16f);
            LightmapSettings.lightmaps = new LightmapData[0];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.59f, 0.63f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) l.intensity = 1.1f;
                if (l.gameObject.name.Contains("LightTeal")) l.enabled = false;
            }
            RenderSettings.fogDensity = 0.011f;

            // Camera pullback zones: entry wide, doll reveal, mirror threshold.
            AddPullback("Iter3_Pullback_Entry", new Vector3(0f, 1f, 0f), new Vector3(16f, 4f, 8f), 2.5f);
            AddPullback("Iter3_Pullback_Doll", new Vector3(5 * 28f, 1f, 0f), new Vector3(20f, 5f, 9f), 4f);
            AddPullback("Iter3_Pullback_Mirror", new Vector3(7 * 28f + 4f, 1f, 0f), new Vector3(14f, 4f, 8f), 2f);
            var camGo = GameObject.Find("Main Camera");
            if (camGo != null)
            {
                var dio = camGo.GetComponent<SplineDioramaCamera>();
                if (dio != null) { dio.interiorMaxAbsZ = 6.5f; dio.maxDistance = 11f; }
            }

            // Early weight puzzle Room 2: coffin-lid plate, skull-cabinet gate sinks.
            var old = GameObject.Find("Iter3_WeightPlate");
            if (old) Object.DestroyImmediate(old);
            var oldGate = GameObject.Find("Iter3_WeightGate");
            if (oldGate) Object.DestroyImmediate(oldGate);
            var plate = PlaceModel("Assets/Models/HQ/HQ_Coffin.fbx", "Iter3_WeightPlate",
                new Vector3(28f, 0.02f, 0f), 90f, 0.55f);
            if (plate != null)
            {
                plate.transform.localScale = new Vector3(
                    plate.transform.localScale.x, plate.transform.localScale.y * 0.25f,
                    plate.transform.localScale.z);
                var box = plate.AddComponent<BoxCollider>();
                box.isTrigger = true; box.size = new Vector3(3f, 1.2f, 3f); box.center = Vector3.up * 0.5f;
                var gate = PlaceModel("Assets/Models/HQ/HQ_SkullCabinet.fbx", "Iter3_WeightGate",
                    new Vector3(28f + 9f, 0f, 0f), 180f, 2.2f);
                var wp = plate.AddComponent<WeightPlate>();
                wp.target = gate != null ? gate.transform : null;
                wp.targetOffset = new Vector3(0f, -2.4f, 0f);
                Debug.Log("[Iter3] weight plate + gate placed");
            }

            // Room1 west backdrop (was open fog void): gothic corridor + angel + lanterns.
            var oldBd = GameObject.Find("Iter3_Room1Backdrop");
            if (oldBd) Object.DestroyImmediate(oldBd);
            var oldAngel = GameObject.Find("Iter3_Room1Angel");
            if (oldAngel) Object.DestroyImmediate(oldAngel);
            PlaceModel("Assets/Models/HQ/HQ_Lantern.fbx", "Iter3_Room1Lantern",
                new Vector3(-3f, 0f, -2.8f), 20f, 0.9f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -16f && b.center.x < 16f && b.size.x > 2f && b.size.y > 1f)
                    Debug.Log($"[Iter3Diag] {r.gameObject.name} c={b.center} s={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")} en={r.enabled}");
                // Giant swirl mound covering Room1: disable huge low non-wall meshes there.
                if (b.center.x > -16f && b.center.x < 16f && b.size.x > 12f && b.size.y > 2f &&
                    !r.gameObject.name.Contains("Wall") && !r.gameObject.name.Contains("Floor"))
                    r.enabled = false;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            Capture();
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter3] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void AddLight(string name, Vector3 pos, Color c, float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity;
            l.range = range; l.shadows = LightShadows.None;
        }

        private static void AddPullback(string name, Vector3 pos, Vector3 size, float extra)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = size;
            go.AddComponent<CameraPullbackZone>().extraDistance = extra;
        }

        private static GameObject PlaceModel(string path, string name, Vector3 pos, float rotY, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[Iter3] missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    float s = height / b.size.y;
                    go.transform.localScale *= s;
                    var b2 = rends[0].bounds;
                    foreach (var r in rends) b2.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(0f, pos.y - b2.min.y, 0f);
                }
            }
            return go;
        }

        private static void Capture()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v3"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                camGo.transform.position = new Vector3(cx - 2.2f, 2.6f, -5.4f);
                camGo.transform.LookAt(new Vector3(cx + 0.8f, 0.85f, 1.8f));
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"Slice_Room{i + 1}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null;
        }
    }
}
