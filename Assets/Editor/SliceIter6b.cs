using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter6b: angels to z=3.3 (were z=7 behind wall), tone
    /// near-white textured props (speckled coffin), Room1 foreground light,
    /// re-capture v6 snapshots.</summary>
    public static class SliceIter6b
    {
        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Slice_Angel")) continue;
                if (t.parent != null && t.parent.name.StartsWith("Slice_Angel")) continue;
                var b = BoundsOf(t.gameObject);
                t.position += new Vector3(0f, -b.min.y, 3.3f - b.center.z);
                var bf = BoundsOf(t.gameObject);
                Debug.Log($"[Iter6b] angel {t.name} c={bf.center} s={bf.size}");
            }
            int toned = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("mirror") || n.Contains("candle") || n.Contains("lamp") ||
                    n.Contains("light") || n.Contains("glass") || n.Contains("angel") ||
                    n.Contains("floor") || n.Contains("wall")) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor")) continue;
                var col = m.GetColor("_BaseColor");
                if (col.r > 0.88f && col.g > 0.88f && col.b > 0.88f && r.bounds.size.y > 0.2f)
                {
                    var clone = new Material(m);
                    clone.SetColor("_BaseColor", new Color(0.48f, 0.45f, 0.41f));
                    r.sharedMaterial = clone; toned++;
                    Debug.Log($"[Iter6b] toned {r.gameObject.name} mat={m.name} c={r.bounds.center} s={r.bounds.size}");
                }
            }
            Debug.Log("[Iter6b] toned=" + toned);
            var old = GameObject.Find("Iter6_Room1FgLight"); if (old) Object.DestroyImmediate(old);
            var lg = new GameObject("Iter6_Room1FgLight");
            lg.transform.position = new Vector3(-4f, 1.6f, -4.6f);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = new Color(1f, 0.7f, 0.45f);
            li.intensity = 18f; li.range = 12f;
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, "Assets/Scenes/Ch1_Act1.unity");
            Capture();
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter6b] ALL DONE");
            EditorApplication.Exit(0);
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

        private static void Capture()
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
            Shot(cam, dir, "GameplayCam_Room1.png",
                new Vector3(-2f, 1.9f, -3.9f), new Vector3(0.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room3.png",
                new Vector3(54f, 1.9f, -3.9f), new Vector3(56.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room6.png",
                new Vector3(138f, 1.9f, -3.9f), new Vector3(140.5f, 0.7f, 0.5f));
        }
    }
}
