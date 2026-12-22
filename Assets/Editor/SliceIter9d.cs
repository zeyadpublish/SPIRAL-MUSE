using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter9d: rigged doll deformation failed frame gate
    /// (horizontal, giant head, sitting-pose weights) - remove rigged
    /// child everywhere, restore static doll visuals, final snapshots.</summary>
    public static class SliceIter9d
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act1", 28f }, { "Ch1_Act2", 30f },
                { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        public static void Run()
        {
            foreach (var act in new[] { "Ch1_Act1", "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int removed = 0;
                foreach (var go in new List<GameObject>(
                    Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)))
                {
                    if (go == null || go.name != "Iter9_RiggedDoll") continue;
                    var parent = go.transform.parent;
                    Object.DestroyImmediate(go);
                    if (parent != null)
                        foreach (var r in parent.GetComponentsInChildren<Renderer>(true))
                            r.enabled = true;
                    removed++;
                }
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, Spacing[act]);
                Debug.Log($"[Iter9d] {act} rigged removed={removed}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter9d] ALL DONE");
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

        private static void CaptureRooms(string act, float sp)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v9"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            string tag = act.Replace("Ch1_", "");
            for (int i = 0; i < 8; i++)
            {
                float cx = i * sp;
                Shot(cam, dir, $"{tag}_Room{i + 1}.png",
                    new Vector3(cx - 2.6f, 2.0f, -6.4f),
                    new Vector3(cx + 0.8f, 0.8f, 1.8f));
            }
            var tink = GameObject.Find("Tinkerer");
            Vector3 s = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{tag}_Spawn.png",
                s + new Vector3(-1.7f, 1.35f, -3.7f),
                s + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
