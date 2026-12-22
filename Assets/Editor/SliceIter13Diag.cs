using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter13Diag
    {
        public static void Run()
        {
            foreach (var act in new[] { "Ch3_Act1", "Ch3_Act2", "Ch2_Act1" })
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{act}.unity", OpenSceneMode.Single);
                foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                {
                    if (go.name.StartsWith("Room") || go.name == "Tinkerer" || go.name == "Archer")
                        Debug.Log($"[Diag13] {act} {go.name} pos={go.transform.position}");
                }
                int n = 0;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled) continue;
                    var b = r.bounds;
                    if (b.size.x >= 5f && b.center.z <= -1.5f && b.center.y < 2.2f && n < 25)
                    {
                        Debug.Log($"[Diag13] {act} southlarge {r.gameObject.name} size={b.size} center={b.center}");
                        n++;
                    }
                }
            }
            EditorApplication.Exit(0);
        }
    }
}
