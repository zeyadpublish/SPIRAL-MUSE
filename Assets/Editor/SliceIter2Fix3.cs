using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter2Fix3
    {
        private static void Snapshot(string rel, Vector3 pos, Vector3 look)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v2"));
            var camGo = GameObject.Find("Main Camera");
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.position = pos;
            camGo.transform.LookAt(look);
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, rel), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int moved = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                string n = r.gameObject.name;
                // Giant cloth sheets swallowing Room1 background
                if ((n.StartsWith("Cloth") || n.Contains("Cloth_")) &&
                    b.center.x > -16f && b.center.x < 16f && b.size.x > 3f)
                { r.transform.position += new Vector3(0, 0, 2.5f); r.transform.localScale *= 0.45f; moved++; }
                // Angel wing foreground white blob (all rooms): shrink+back
                Transform t = r.transform; bool angel = false;
                while (t != null) { if (t.name.Contains("Slice_Angel")) { angel = true; break; } t = t.parent; }
                if (angel && b.size.z > 5f)
                { r.transform.localScale *= 0.55f; moved++; }
            }
            Debug.Log("[Slice2Fix3] cloth/angel adjusted=" + moved);
            // Glass case frames: dark stone-teal, kill emission/white
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_Stone.mat");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                Transform t = r.transform; bool glass = false;
                while (t != null)
                {
                    if (t.name.Contains("GlassCase") || t.name.Contains("CaseGlass")) { glass = true; break; }
                    t = t.parent;
                }
                if (glass && stone != null) r.sharedMaterial = stone;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Snapshot($"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.2f, 2.15f, -3.85f),
                    new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice2Fix3] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
