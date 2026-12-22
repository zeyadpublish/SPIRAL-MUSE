using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter6c: kill stray emission white blobs (speckled coffin),
    /// stronger Room1 foreground light, re-capture Room1/Room3.</summary>
    public static class SliceIter6c
    {
        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            int fixedN = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("candle") || n.Contains("lamp") || n.Contains("light") ||
                    n.Contains("mirror") || n.Contains("handprint")) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_EmissionColor")) continue;
                var e = m.GetColor("_EmissionColor");
                if (e.r + e.g + e.b > 0.55f && r.bounds.size.y > 0.15f)
                {
                    var clone = new Material(m);
                    clone.SetColor("_EmissionColor", e * 0.12f);
                    if (clone.HasProperty("_BaseColor"))
                    {
                        var c = clone.GetColor("_BaseColor");
                        clone.SetColor("_BaseColor", new Color(
                            Mathf.Min(c.r, 0.55f), Mathf.Min(c.g, 0.52f), Mathf.Min(c.b, 0.48f)));
                    }
                    r.sharedMaterial = clone; fixedN++;
                    Debug.Log($"[Iter6c] emission {r.gameObject.name} mat={m.name} e={e} c={r.bounds.center} s={r.bounds.size}");
                }
            }
            Debug.Log("[Iter6c] emission fixed=" + fixedN);
            var lg = GameObject.Find("Iter6_Room1FgLight");
            if (lg)
            {
                lg.transform.position = new Vector3(-4f, 2.3f, -4.8f);
                var li = lg.GetComponent<Light>();
                li.intensity = 42f; li.range = 17f;
            }
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, "Assets/Scenes/Ch1_Act1.unity");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v6"));
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            Shot(cam, dir, "Slice_Room1.png", new Vector3(-2.6f, 2.4f, -6.4f), new Vector3(0.8f, 0.85f, 1.8f));
            Shot(cam, dir, "Slice_Room3.png", new Vector3(53.4f, 2.4f, -6.4f), new Vector3(56.8f, 0.85f, 1.8f));
            Shot(cam, dir, "GameplayCam_Room3.png", new Vector3(54f, 1.9f, -3.9f), new Vector3(56.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room1.png", new Vector3(-2f, 1.9f, -3.9f), new Vector3(0.5f, 0.7f, 0.5f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter6c] ALL DONE");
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
    }
}
