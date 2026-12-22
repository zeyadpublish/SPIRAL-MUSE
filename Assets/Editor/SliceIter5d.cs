using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter5d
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
                    Debug.Log($"[Iter5d] big flat {r.gameObject.name} c={b.center} s={b.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")} en={r.enabled}");
                    if (r.gameObject.name=="FloorN"||r.gameObject.name=="FloorS") r.enabled=false; else if (floorMat) { r.sharedMaterial=floorMat; r.enabled=true; }
                }
            }
            var old=GameObject.Find("Iter5_Room1SouthFill"); if(old) Object.DestroyImmediate(old);
            var lg=new GameObject("Iter5_Room1SouthFill"); lg.transform.position=new Vector3(-4f,2.6f,-3.2f);
            var li=lg.AddComponent<Light>(); li.type=LightType.Point; li.color=new Color(1f,0.7f,0.45f); li.intensity=26f; li.range=14f;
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
                { r.enabled = false; Debug.Log($"[Iter5d] park fg off {r.gameObject.name} c={b.center} s={b.size}"); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter5d] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
