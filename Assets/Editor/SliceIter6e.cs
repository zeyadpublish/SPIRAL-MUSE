using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter6e
    {
        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string name = r.gameObject.name;
                var m = r.sharedMaterial;
                if (m == null) continue;
                if (name.Contains("Lantern"))
                {
                    var clone = new Material(m);
                    clone.EnableKeyword("_EMISSION");
                    clone.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.4f));
                    r.sharedMaterial = clone; n++; continue;
                }
                if (!m.HasProperty("_BaseColor")) continue;
                var col = m.GetColor("_BaseColor");
                bool bright = col.r > 0.74f && col.g > 0.74f && col.b > 0.74f;
                if (bright && r.bounds.size.y > 0.2f &&
                    !name.Contains("Mirror") && !name.Contains("Candle") &&
                    !name.Contains("Handprint") && !name.Contains("Floor") &&
                    !name.Contains("Wall"))
                {
                    var clone = new Material(m);
                    clone.SetColor("_BaseColor", new Color(0.42f, 0.39f, 0.35f));
                    r.sharedMaterial = clone; n++;
                    Debug.Log($"[Iter6e] toned {name} mat={m.name} col={col} c={r.bounds.center}");
                }
            }
            Debug.Log("[Iter6e] adjusted=" + n);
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
            Debug.Log("[Iter6e] ALL DONE");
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
