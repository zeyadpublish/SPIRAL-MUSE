using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 7: low diorama camera at spawn/mirror
    /// (offset y 0.34->0.20, interiorMaxY 2.05, lookHeight 0.62; code pitch
    /// cap midpoint+1.45), green prop at mirror removed, mirror silver
    /// reflective material (not white oval), Ch1_Act2 arrival lighting,
    /// snapshots v7.</summary>
    public static class SliceIter7
    {
        private static readonly string[] Acts = {
            "Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4",
            "Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4",
            "Ch3_Act1","Ch3_Act2","Testbed" };

        public static void Run()
        {
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                if (!File.Exists(path)) continue;
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
                {
                    cam.offsetDirection = new Vector3(0f, 0.20f, -1f);
                    cam.interiorMaxAbsZ = 3.9f;
                    cam.interiorMaxY = 2.05f;
                    cam.lookHeight = 0.62f;
                    var c = cam.GetComponent<Camera>();
                    if (c) { c.nearClipPlane = 0.08f; c.fieldOfView = 44f; }
                    Debug.Log($"[Iter7] {act} low cam base={cam.baseDistance}");
                }
                if (act == "Ch1_Act1") FixCh1();
                if (act == "Ch1_Act2") FixAct2Arrival();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                if (act == "Ch1_Act1") CaptureRooms();
                if (act == "Ch1_Act2") CaptureAct2();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter7] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static Material MakeMat(string path, Color col, float metallic,
            float smooth, Color emission)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void FixCh1()
        {
            // Silver reflective mirror glass + aged silver frame.
            var glass = MakeMat("Assets/Materials/Iter7_MirrorSilver.mat",
                new Color(0.36f, 0.43f, 0.47f), 0.85f, 0.92f,
                new Color(0.04f, 0.10f, 0.12f));
            var frame = MakeMat("Assets/Materials/Iter7_MirrorFrame.mat",
                new Color(0.34f, 0.29f, 0.21f), 0.65f, 0.55f, Color.black);

            int glassN = 0, frameN = 0, greenOff = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                var b = r.bounds;
                // Green saturated small prop (cylinder/books at mirror):
                // disable renderer, log identity. Skip foliage-named.
                var m = r.sharedMaterial;
                if (m != null && m.HasProperty("_BaseColor") &&
                    b.size.magnitude < 1.2f &&
                    !n.Contains("leaf") && !n.Contains("tree") &&
                    !n.Contains("plant") && !n.Contains("vine") &&
                    !n.Contains("moss"))
                {
                    var col = m.GetColor("_BaseColor");
                    bool hasTex = m.HasProperty("_BaseMap") &&
                        m.GetTexture("_BaseMap") != null;
                    if (!hasTex && col.g > 0.35f && col.g > col.r + 0.18f &&
                        col.g > col.b + 0.10f)
                    {
                        Debug.Log($"[Iter7] green prop OFF {r.gameObject.name} c={b.center} s={b.size} col={col}");
                        r.enabled = false; greenOff++;
                        continue;
                    }
                }
                // Mirror: thin tall oval = glass; ornate rest = frame.
                bool isMirror = n.Contains("mirror") ||
                    (r.transform.parent != null &&
                     r.transform.parent.name.ToLowerInvariant().Contains("mirror"));
                if (!isMirror || b.size.y < 0.3f) continue;
                bool thin = b.size.z < 0.35f && b.size.y > 0.8f &&
                    b.size.x > 0.35f;
                Debug.Log($"[Iter7] mirror rend {r.gameObject.name} c={b.center} s={b.size} thin={thin}");
                r.sharedMaterial = thin ? glass : frame;
                if (thin) glassN++; else frameN++;
            }
            Debug.Log($"[Iter7] mirror glass={glassN} frame={frameN} greenOff={greenOff}");

            // Mirror practical: cool silver light so glass reads reflective.
            var old = GameObject.Find("Iter7_MirrorGlow");
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject("Iter7_MirrorGlow");
            lg.transform.position = new Vector3(201f, 1.6f, 0.5f);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(0.65f, 0.82f, 0.88f);
            li.intensity = 10f; li.range = 8f;
        }

        private static void FixAct2Arrival()
        {
            // Arrival lighting at spawn: warm practical + teal fill + next-room.
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Debug.Log($"[Iter7] Act2 spawn at {sp}");
            AddLight("Iter7_Act2Warm", sp + new Vector3(1.5f, 1.8f, -1.5f),
                new Color(1f, 0.68f, 0.42f), 26f, 13f);
            AddLight("Iter7_Act2Teal", sp + new Vector3(-2f, 1.6f, 2f),
                new Color(0.5f, 0.75f, 0.8f), 16f, 12f);
            AddLight("Iter7_Act2Next", sp + new Vector3(10f, 1.8f, -1f),
                new Color(1f, 0.72f, 0.45f), 22f, 13f);
            AddLight("Iter7_Act2Next2", sp + new Vector3(20f, 1.8f, 0f),
                new Color(0.55f, 0.78f, 0.82f), 16f, 12f);
        }

        private static void AddLight(string name, Vector3 pos, Color col,
            float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject(name);
            lg.transform.position = pos;
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range;
        }

        private static void Shot(Camera cam, string dir, string file,
            Vector3 pos, Vector3 look)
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

        private static string Dir()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v7"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static Camera PrepCam()
        {
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera"))
                    c.enabled = false;
            cam.fieldOfView = 44f;
            return cam;
        }

        private static void CaptureRooms()
        {
            string dir = Dir();
            var cam = PrepCam();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Shot(cam, dir, $"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.6f, 2.0f, -6.4f),
                    new Vector3(cx + 0.8f, 0.8f, 1.8f));
            }
            // Gameplay framing proof: low diorama at spawn + mirror.
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Debug.Log($"[Iter7] Ch1 spawn {sp}");
            Shot(cam, dir, "GameplayCam_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
            Shot(cam, dir, "GameplayCam_Room3.png",
                new Vector3(54f, 1.55f, -3.7f), new Vector3(56.5f, 0.65f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room6.png",
                new Vector3(138f, 1.55f, -3.7f), new Vector3(140.5f, 0.65f, 0.5f));
            Shot(cam, dir, "GameplayCam_Mirror.png",
                new Vector3(197.5f, 1.5f, -3.7f), new Vector3(200.5f, 0.85f, 1.2f));
        }

        private static void CaptureAct2()
        {
            string dir = Dir();
            var cam = PrepCam();
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, "GameplayCam_Act2Arrival.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.9f, 0.6f, 0.9f));
            Shot(cam, dir, "Act2_Room2.png",
                sp + new Vector3(24f, 2.0f, -6.4f),
                sp + new Vector3(28f, 0.8f, 1.8f));
        }
    }
}
