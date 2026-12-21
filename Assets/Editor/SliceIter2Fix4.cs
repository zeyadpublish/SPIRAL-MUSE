using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter2Fix4
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -16f && b.center.x < 16f && b.size.x > 2f && b.size.y > 1f)
                    Debug.Log($"[Slice2Fix4] {r.gameObject.name} center={b.center} size={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")}");
            }
            int off = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                string n = r.gameObject.name;
                if ((n.StartsWith("Dress_") || n.StartsWith("Cloth")) &&
                    b.center.x > -16f && b.center.x < 16f && b.size.x > 3f)
                { r.enabled = false; off++; }
            }
            Debug.Log("[Slice2Fix4] disabled dress/cloth=" + off);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v2"));
            var camGo = GameObject.Find("Main Camera");
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.position = new Vector3(-2.2f, 2.15f, -3.85f);
            camGo.transform.LookAt(new Vector3(0.8f, 0.85f, 1.8f));
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, "Slice_Room1.png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice2Fix4] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
