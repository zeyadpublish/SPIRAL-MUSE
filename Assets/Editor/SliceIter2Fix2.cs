using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter2Fix2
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
            int reverted = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.name != "SouthWall") continue;
                var b = r.bounds;
                if (b.center.x > -14f && b.center.x < 14f && b.center.z > -1.5f && b.center.z < 1.5f)
                { r.transform.position += new Vector3(0, 0, -5.2f); reverted++; }
            }
            Debug.Log("[Slice2Fix2] south walls reverted=" + reverted);
            // Room1 readable: stronger boosts + lighter floor tint
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.gameObject.name.StartsWith("Slice2_Room1Boost"))
                { l.intensity = 55f; l.range = 22f; }
            var floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_StoneDark.mat");
            if (floor != null) { floor.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f)); EditorUtility.SetDirty(floor); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            Snapshot("Slice_Room1.png", new Vector3(-2.2f, 2.15f, -3.85f), new Vector3(0.8f, 0.85f, 1.8f));
            Snapshot("Slice_Room2.png", new Vector3(25.8f, 2.15f, -3.85f), new Vector3(28.8f, 0.85f, 1.8f));

            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var car = GameObject.Find("Slice2_Carousel");
            float cx = 140f;
            if (car != null)
            {
                car.transform.position += new Vector3(0, 0.55f, 0);
                var rs = car.GetComponentsInChildren<Renderer>(true);
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                cx = b.center.x;
                Debug.Log("[Slice2Fix2] carousel raised center=" + b.center);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch3_Act1.unity");
            Snapshot("Slice2_Carousel.png",
                new Vector3(cx - 3.4f, 2.4f, -5.2f), new Vector3(cx + 0.5f, 1.2f, 3.2f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice2Fix2] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
