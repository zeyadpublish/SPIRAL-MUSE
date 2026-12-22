using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter8Diag
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity",
                OpenSceneMode.Single);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.z > -2.5f) continue;
                if (b.center.x < 14f || b.center.x > 42f) continue;
                var mf = r.GetComponent<MeshFilter>();
                int sub = mf != null && mf.sharedMesh != null
                    ? mf.sharedMesh.subMeshCount : -1;
                var mats = r.sharedMaterials;
                string ms = "";
                foreach (var m in mats)
                    ms += (m == null ? "NULL" :
                        m.name + "[" + (m.shader != null ? m.shader.name : "?") + "]") + ";";
                Debug.Log($"[Diag] {r.gameObject.name} c={b.center} s={b.size} sub={sub} mats={mats.Length} {ms}");
            }
            EditorApplication.Exit(0);
        }
    }
}
