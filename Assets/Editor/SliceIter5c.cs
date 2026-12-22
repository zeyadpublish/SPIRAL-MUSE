using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter5c
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_Stone.mat");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -20f && b.center.x < 20f && b.size.x > 8f && b.size.y < 1.2f)
                {
                    Debug.Log($"[Iter5c] big flat {r.gameObject.name} c={b.center} s={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")} en={r.enabled}");
                    if (floorMat) { r.sharedMaterial = floorMat; r.enabled = true; }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");

            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                var b = r.bounds;
                if ((n.Contains("lantern") || n.Contains("bench")) &&
                    b.center.x > -8f && b.center.x < 2f && b.center.z < 0.2f)
                { r.enabled = false; Debug.Log($"[Iter5c] park fg off {r.gameObject.name} c={b.center} s={b.size}"); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter5c] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
