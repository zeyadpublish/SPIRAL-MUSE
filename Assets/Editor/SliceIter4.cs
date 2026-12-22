using System.IO;
using Spiral.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Ch1 slice iteration 4: CGTrader hero env placement (playground
    /// Opening, prison Opening+Room1, gallery Room3), Room1 backdrop/walls fix,
    /// doll grounded, snapshot every room + opening for frame gate.</summary>
    public static class SliceIter4
    {
        private static Material HeroMat(string name)
        {
            string path = $"Assets/Materials/HeroEnv_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Textures/HeroEnv/HERO_{name}.png");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject Place(string model, string name, Vector3 pos,
            float rotY, float height, string matName)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/HeroEnv/HERO_{model}.fbx");
            if (prefab == null) { Debug.LogWarning("[Iter4] missing " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var mat = HeroMat(matName);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                Debug.Log($"[Iter4] {name} raw bounds c={b.center} s={b.size}");
                if (b.size.y > 0.01f)
                {
                    go.transform.localScale *= height / b.size.y;
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(
                        pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    Debug.Log($"[Iter4] {name} placed bounds c={b.center} s={b.size}");
                }
            }
            return go;
        }

        public static void Run()
        {
            // ---- Ch1 Act1 ----
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            // Room1: kill the giant dark mound/backdrop meshes (huge, low, non-wall).
            int killed = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds; string n = r.gameObject.name;
                if (b.center.x > -18f && b.center.x < 18f && b.size.x > 6f &&
                    b.size.y > 1.2f && !n.Contains("Wall") && !n.Contains("Floor") &&
                    !n.Contains("Iter4"))
                { r.enabled = false; killed++; Debug.Log($"[Iter4] mound off {n} c={b.center} s={b.size}"); }
            }
            Debug.Log("[Iter4] mounds disabled=" + killed);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -18f && b.center.x < 18f && b.size.x > 1.2f && b.size.y > 0.8f)
                    Debug.Log($"[Iter4Diag1] {r.gameObject.name} c={b.center} s={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")} en={r.enabled}");
            }

            // Walls: large-scale stone (was bathroom-tile look at scale 6).
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Slice/Slice_StoneDark.mat");
            if (wallMat != null)
            {
                wallMat.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.78f));
                wallMat.SetTextureScale("_BaseMap", new Vector2(1.6f, 1.6f));
                EditorUtility.SetDirty(wallMat);
            }
            if (wallMat != null)
            {
                wallMat.EnableKeyword("_EMISSION");
                wallMat.SetColor("_EmissionColor", new Color(0.30f, 0.31f, 0.34f));
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    string n = r.gameObject.name;
                    if (n.Contains("NorthWall") || n.Contains("SouthWall"))
                    {
                        r.sharedMaterial = wallMat;
                        // South wall behind camera was shadowing whole rooms.
                        r.shadowCastingMode =
                            UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    // Duplicate overlapping floor planes cause stripe z-fighting.
                    if (n == "FloorN" || n == "FloorS") r.enabled = false;
                }
            }
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Slice/Slice_Stone.mat");
            if (floorMat != null)
            {
                floorMat.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
                EditorUtility.SetDirty(floorMat);
            }

            // Hero gallery tower = Room3 glass-case gallery centerpiece (x=56).
            Place("Gallery", "Iter4_Gallery_Room3", new Vector3(56f, 0f, 2.6f), 180f, 4.4f, "Gallery");
            // Hero gothic prison cell = Room1 north backdrop (readable, lit).
            Place("Prison", "Iter4_Prison_Room1", new Vector3(-2f, 0f, 3.4f), 180f, 3.8f, "Prison");
            Place("Prison", "Iter4_Prison_Room1b", new Vector3(7f, 0f, 3.2f), 165f, 3.4f, "Prison");

            // Weight plate trigger was too small under coffin scale: enlarge.
            var plateGo = GameObject.Find("Iter3_WeightPlate");
            if (plateGo != null)
            {
                var box = plateGo.GetComponent<BoxCollider>();
                if (box != null)
                {
                    box.isTrigger = true;
                    box.size = new Vector3(8f, 20f, 8f);
                    box.center = new Vector3(0f, 5f, 0f);
                    Debug.Log($"[Iter4] plate trigger world size approx {Vector3.Scale(box.size, plateGo.transform.lossyScale)} scale={plateGo.transform.lossyScale}");
                }
            }

            // Doll grounded: shift patrol + transform so bounds min.y = 0.02.
            foreach (var patrol in Object.FindObjectsByType<DollPatrol>(FindObjectsSortMode.None))
            {
                var rends = patrol.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) continue;
                var b = rends[0].bounds;
                foreach (var r in rends) if (r.enabled) b.Encapsulate(r.bounds);
                float dy = 0.02f - b.min.y;
                patrol.transform.position += Vector3.up * dy;
                patrol.pointA += Vector3.up * dy;
                patrol.pointB += Vector3.up * dy;
                Debug.Log($"[Iter4] doll grounded dy={dy} minY was {b.min.y} patrol {patrol.pointA}->{patrol.pointB}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            CaptureRooms();

            // ---- Opening ----
            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                var rends = root.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) continue;
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                Debug.Log($"[Iter4Diag] root {root.name} pos={root.transform.position} c={b.center} s={b.size}");
            }
            // Park playground hero (foreground, park near origin) + prison hero.
            // Hero playground replaces the old colorful one at park center.
            var oldPg = GameObject.Find("Playground");
            if (oldPg != null)
                foreach (var r in oldPg.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            Place("Playground", "Iter4_Playground_Opening", new Vector3(0.4f, 0f, 0.6f), 180f, 3.2f, "Playground");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.name.Contains("Lamp")) continue;
                if (r.bounds.size.y > 1.1f) r.transform.localScale *= 0.42f;
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(0.4f, 0.32f, 0.24f));
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.35f, 0.2f, 0.08f));
                r.sharedMaterial = m;
            }
            Place("Prison", "Iter4_Prison_Opening", new Vector3(28f, 0f, 3f), 180f, 3.8f, "Prison");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -9f && b.center.x < 9f && b.center.z > -5f &&
                    b.center.z < 7f && b.size.y > 0.8f)
                    Debug.Log($"[Iter4DiagPark] {r.gameObject.name} parent={(r.transform.parent ? r.transform.parent.name : "-")} c={b.center} s={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")}");
            }
            // Giant white lanterns foreground: shrink + warm-dark material.
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.name.Contains("Lantern")) continue;
                Debug.Log($"[Iter4Diag] lantern {r.gameObject.name} c={r.bounds.center} s={r.bounds.size}");
                if (r.bounds.size.y > 1.2f)
                {
                    r.transform.localScale *= 0.45f;
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    m.SetColor("_BaseColor", new Color(0.45f, 0.36f, 0.28f));
                    r.sharedMaterial = m;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            CaptureOpening();
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter4] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void Shot(Camera cam, string dir, string file,
            Vector3 pos, Vector3 look)
        {
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        private static string Dir()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v4"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void CaptureRooms()
        {
            string dir = Dir();
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Shot(cam, dir, $"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.2f, 2.6f, -5.4f),
                    new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
        }

        private static void CaptureOpening()
        {
            string dir = Dir();
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) { Debug.LogWarning("[Iter4] no Opening camera"); return; }
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null) c.enabled = false;
            Shot(cam, dir, "Opening_Park.png",
                new Vector3(-6f, 2.4f, -7f), new Vector3(0f, 1f, 2f));
            Shot(cam, dir, "Opening_Wide.png",
                new Vector3(0f, 6f, -18f), new Vector3(0f, 1f, 4f));
        }
    }
}
