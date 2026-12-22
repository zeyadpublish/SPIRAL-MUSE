using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter6d: restore wall/lantern materials wrongly dimmed in 6c,
    /// identify+ tone speckled white coffin in Room3, re-capture.</summary>
    public static class SliceIter6d
    {
        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            Material wallMat = null, lanternMat = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.EndsWith("Slice_StoneDark.mat")) wallMat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (p.EndsWith("/Lantern.mat")) lanternMat = AssetDatabase.LoadAssetAtPath<Material>(p);
            }
            Debug.Log($"[Iter6d] wallMat={wallMat} lanternMat={lanternMat}");
            int restored = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if ((r.gameObject.name.Contains("NorthWall") || r.gameObject.name.Contains("SouthWall")) && wallMat)
                { r.sharedMaterial = wallMat; restored++; }
                else if (r.gameObject.name.Contains("Lantern") && lanternMat)
                { r.sharedMaterial = lanternMat; restored++; }
                // Diagnostic: Room3 white speckled object zone
                var b = r.bounds;
                if (b.center.x > 55f && b.center.x < 62f && b.center.y < 1.3f &&
                    b.center.z > -1f && b.center.z < 3.6f && b.size.y > 0.2f)
                {
                    var m = r.sharedMaterial;
                    var col = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.magenta;
                    Debug.Log($"[Iter6d] room3zone {r.gameObject.name} mat={(m ? m.name : "null")} col={col} c={b.center} s={b.size} en={r.enabled}");
                    string n = r.gameObject.name.ToLowerInvariant();
                    if (n.Contains("coffin") || n.Contains("case") && n.Contains("lid") || n.Contains("sarcoph"))
                    {
                        var clone = new Material(m);
                        clone.SetColor("_BaseColor", new Color(0.4f, 0.37f, 0.33f));
                        r.sharedMaterial = clone;
                        Debug.Log("[Iter6d] toned coffin " + r.gameObject.name);
                    }
                }
            }
            Debug.Log("[Iter6d] restored=" + restored);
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
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Shot(cam, dir, $"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.6f, 2.4f, -6.4f), new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
            Shot(cam, dir, "GameplayCam_Room1.png", new Vector3(-2f, 1.9f, -3.9f), new Vector3(0.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room3.png", new Vector3(54f, 1.9f, -3.9f), new Vector3(56.5f, 0.7f, 0.5f));
            Shot(cam, dir, "GameplayCam_Room6.png", new Vector3(138f, 1.9f, -3.9f), new Vector3(140.5f, 0.7f, 0.5f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter6d] ALL DONE");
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
