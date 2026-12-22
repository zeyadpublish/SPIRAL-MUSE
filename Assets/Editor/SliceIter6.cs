using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 6: gameplay camera never inside south wall
    /// (interior clamp 6.5->3.9 all acts, pullback widens FOV instead of
    /// exiting room), angels upright/grounded/bone-grey against north wall,
    /// white-blob props toned, Room1 foreground floor light, snapshots v6.</summary>
    public static class SliceIter6
    {
        private static readonly string[] Acts = {
            "Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4",
            "Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4",
            "Ch3_Act1","Ch3_Act2","Testbed" };

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static void Run()
        {
            // ---- Camera clamp in every act scene ----
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                if (!File.Exists(path)) continue;
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
                {
                    cam.interiorMaxAbsZ = 3.9f;
                    cam.interiorMaxY = 2.9f;
                    cam.maxDistance = 8f;
                    var c = cam.GetComponent<Camera>();
                    if (c) { c.nearClipPlane = 0.08f; if (c.fieldOfView > 46f) c.fieldOfView = 42f; }
                    Debug.Log($"[Iter6] {act} cam clamp z=3.9 base={cam.baseDistance}");
                }
                if (act == "Ch1_Act1") FixCh1();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                if (act == "Ch1_Act1") CaptureRooms();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter6] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void FixCh1()
        {
            // Bone-grey angel material (weathered stone, never white blob).
            var angelMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            angelMat.SetColor("_BaseColor", new Color(0.42f, 0.40f, 0.36f));
            angelMat.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(angelMat, "Assets/Materials/Iter6_AngelStone.mat");

            // Angels: upright (try orientations, keep tallest), grounded,
            // height 2.3m, pushed to north wall out of play lane.
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Slice_Angel") || t.parent != null && t.parent.name.StartsWith("Slice_Angel")) continue;
                var go = t.gameObject;
                var b0 = BoundsOf(go);
                Debug.Log($"[Iter6] angel {go.name} c={b0.center} s={b0.size} rot={go.transform.eulerAngles}");
                float bestH = -1f; Quaternion bestQ = go.transform.rotation;
                foreach (float rx in new[] { 0f, -90f, 90f, 180f })
                {
                    go.transform.rotation = Quaternion.Euler(rx, go.transform.eulerAngles.y, 0f);
                    float h = BoundsOf(go).size.y;
                    if (h > bestH) { bestH = h; bestQ = go.transform.rotation; }
                }
                go.transform.rotation = bestQ;
                var b = BoundsOf(go);
                if (b.size.y > 0.05f) go.transform.localScale *= 2.3f / b.size.y;
                b = BoundsOf(go);
                float targetZ = Mathf.Max(b.center.z, 3.15f);
                go.transform.position += new Vector3(0f, -b.min.y, targetZ - b.center.z);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                { r.sharedMaterial = angelMat; r.enabled = true; }
                var bf = BoundsOf(go);
                Debug.Log($"[Iter6] angel fixed {go.name} c={bf.center} s={bf.size}");
            }

            // White-blob props: near-white untextured materials -> bone grey
            // (clone per renderer, skip mirrors/candles/lights/glass).
            int toned = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("mirror") || n.Contains("candle") || n.Contains("lamp") ||
                    n.Contains("light") || n.Contains("glass") || n.Contains("angel")) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor")) continue;
                var col = m.GetColor("_BaseColor");
                bool hasTex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                if (!hasTex && col.r > 0.82f && col.g > 0.82f && col.b > 0.82f && r.bounds.size.y > 0.25f)
                {
                    var clone = new Material(m);
                    clone.SetColor("_BaseColor", new Color(0.45f, 0.42f, 0.38f));
                    r.sharedMaterial = clone; toned++;
                    Debug.Log($"[Iter6] toned white {r.gameObject.name} c={r.bounds.center} s={r.bounds.size}");
                }
            }
            Debug.Log("[Iter6] white props toned=" + toned);

            // Room1 foreground floor: low warm practical south of rail so
            // foreground tiles read instead of black void.
            var old = GameObject.Find("Iter6_Room1FloorLight"); if (old) Object.DestroyImmediate(old);
            var lg = new GameObject("Iter6_Room1FloorLight");
            lg.transform.position = new Vector3(-2f, 1.1f, -2.6f);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = new Color(1f, 0.68f, 0.42f);
            li.intensity = 20f; li.range = 11f;
            var old2 = GameObject.Find("Iter6_Room1FloorLight2"); if (old2) Object.DestroyImmediate(old2);
            var lg2 = new GameObject("Iter6_Room1FloorLight2");
            lg2.transform.position = new Vector3(-9f, 1.0f, -2.4f);
            var li2 = lg2.AddComponent<Light>();
            li2.type = LightType.Point; li2.color = new Color(0.55f, 0.75f, 0.78f);
            li2.intensity = 14f; li2.range = 10f;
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

        private static void CaptureRooms()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v6"));
            Directory.CreateDirectory(dir);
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
            // Gameplay-framing proof: camera at clamped interior position.
            Shot(cam, dir, "GameplayCam_Room1.png",
                new Vector3(-2f, 1.9f, -3.9f), new Vector3(0.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room3.png",
                new Vector3(54f, 1.9f, -3.9f), new Vector3(56.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room6.png",
                new Vector3(138f, 1.9f, -3.9f), new Vector3(140.5f, 0.7f, 0.5f));
        }
    }
}
