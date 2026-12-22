using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 5: Room1 left backdrop layers, Opening hero
    /// kids replace chibi everywhere, cartoon bench/lantern tone-down,
    /// proof-camera foreground clip fix, snapshot every room + opening.</summary>
    public static class SliceIter5
    {
        private static Material HeroEnvMat(string name, Color tint)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                $"Assets/Materials/HeroEnv_{name}.mat");
            if (mat != null)
            {
                mat.SetColor("_BaseColor", tint);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static GameObject Place(string model, string name, Vector3 pos,
            float rotY, float height, Material mat)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/HeroEnv/HERO_{model}.fbx");
            if (prefab == null) { Debug.LogWarning("[Iter5] missing " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            if (mat) foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    go.transform.localScale *= height / b.size.y;
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(
                        pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
                }
            }
            return go;
        }

        private static void PointLight(string name, Vector3 pos, Color c,
            float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c;
            l.intensity = intensity; l.range = range;
        }

        public static void Run()
        {
            // ---- Ch1 Act1: Room1 left backdrop layers ----
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            // Tone white-blown hero prison/gallery stone down to bone grey.
            var prisonMat = HeroEnvMat("Prison", new Color(0.52f, 0.5f, 0.47f));
            HeroEnvMat("Gallery", new Color(0.62f, 0.6f, 0.57f));
            HeroEnvMat("Playground", new Color(0.8f, 0.78f, 0.75f));

            // Third prison cell fills the west (left) void + gallery tower
            // silhouette far-left background layer.
            Place("Prison", "Iter5_Prison_Room1c", new Vector3(-11.5f, 0f, 3.3f), 195f, 3.6f, prisonMat);
            Place("Gallery", "Iter5_Gallery_Room1", new Vector3(-15.5f, 0f, 4.2f), 170f, 5.2f,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HeroEnv_Gallery.mat"));

            // Practicals so left layers read: warm lantern left, teal rim.
            PointLight("Iter5_Room1Warm", new Vector3(-10.5f, 2.2f, 0.5f),
                new Color(1f, 0.62f, 0.34f), 30f, 13f);
            PointLight("Iter5_Room1Teal", new Vector3(-6f, 2.6f, 3.5f),
                new Color(0.35f, 0.65f, 0.7f), 18f, 12f);

            // Proof-camera clip fix: big south-foreground props in Room1 sat
            // between camera and play space as black shapes. Disable any
            // renderer south of the rail (z<-1.8) in Room1 that is not floor.
            int fg = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds; string n = r.gameObject.name;
                if (b.center.x > -16f && b.center.x < 16f && b.center.z < -1.8f &&
                    b.size.y > 0.45f && !n.Contains("Floor") && !n.Contains("SouthWall"))
                {
                    Debug.Log($"[Iter5] fg off {n} c={b.center} s={b.size}");
                    r.enabled = false; fg++;
                }
            }
            Debug.Log("[Iter5] foreground disabled=" + fg);

            var camGo = GameObject.Find("Main Camera");
            if (camGo)
            {
                var cam = camGo.GetComponent<Camera>();
                if (cam) cam.nearClipPlane = 0.08f;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            CaptureRooms();

            // ---- Opening: hero kids replace chibi everywhere ----
            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var (objName, n) in new[] { ("Mira", "Mira"), ("Ren", "Ren") })
            {
                var go = GameObject.Find(objName);
                if (go == null) { Debug.LogWarning("[Iter5] no " + objName); continue; }
                // Remove any previous hero instance, disable chibi renderers.
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t.name == "HeroModel") Object.DestroyImmediate(t.gameObject);
                RuntimeAnimatorController ctrl = null;
                foreach (var a in go.GetComponentsInChildren<Animator>(true))
                    if (a.runtimeAnimatorController != null) ctrl = a.runtimeAnimatorController;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/Models/CharactersHero/HERO_{n}.fbx");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, go.transform);
                inst.name = "HeroModel";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                float ps = go.transform.lossyScale.y;
                inst.transform.localScale = Vector3.one * (0.42f / Mathf.Max(0.001f, ps));
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/HERO_{n}.mat");
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                { r.enabled = true; if (mat) r.sharedMaterial = mat; }
                var anim = inst.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                    anim.applyRootMotion = false;
                    Debug.Log($"[Iter5] {n} hero human={anim.isHuman} valid={anim.avatar != null && anim.avatar.isValid} parentScale={ps}");
                }
            }
            // Cartoon benches/lanterns: dark weathered wood, dim lanterns.
            var benchMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            benchMat.SetColor("_BaseColor", new Color(0.23f, 0.16f, 0.11f));
            benchMat.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(benchMat, "Assets/Materials/Iter5_BenchDark.mat");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("bench")) r.sharedMaterial = benchMat;
                if (n.Contains("lantern") && r.bounds.center.x > -12f && r.bounds.center.x < 12f)
                {
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    m.SetColor("_BaseColor", new Color(0.3f, 0.24f, 0.18f));
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", new Color(0.22f, 0.12f, 0.04f));
                    r.sharedMaterial = m;
                    if (r.bounds.size.y > 0.9f) r.transform.localScale *= 0.6f;
                }
            }
            PointLight("Iter5_ParkWarm", new Vector3(-3f, 2.4f, -1.5f),
                new Color(1f, 0.66f, 0.4f), 24f, 13f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            CaptureOpening();
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter5] ALL DONE");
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
                "Assets_Raw/Core/_previews/slice_ch1_v5"));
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
                    new Vector3(cx - 2.6f, 2.4f, -6.4f),
                    new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
        }

        private static void CaptureOpening()
        {
            string dir = Dir();
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) return;
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null) c.enabled = false;
            Shot(cam, dir, "Opening_Park.png",
                new Vector3(-5f, 2.1f, -6.4f), new Vector3(0.4f, 0.9f, 1.8f));
            Shot(cam, dir, "Opening_Prison.png",
                new Vector3(24.5f, 2.0f, -4.6f), new Vector3(28f, 1.1f, 2.6f));
        }
    }
}
