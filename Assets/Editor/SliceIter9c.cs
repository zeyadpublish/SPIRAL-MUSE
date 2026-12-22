using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter9c: restore Beetles wrongly replaced by rigged doll
    /// (DollPatrol also drives beetles), doll material+yaw variant test
    /// in Act1 Room6 only (no adoption until frame gate passes).</summary>
    public static class SliceIter9c
    {
        public static void Run()
        {
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int restored = 0;
                foreach (var go in new System.Collections.Generic.List<GameObject>(Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)))
                {
                    if (go == null || go.name != "Beetle") continue;
                    var rig = go.transform.Find("Iter9_RiggedDoll");
                    if (rig) Object.DestroyImmediate(rig.gameObject);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        r.enabled = true;
                    restored++;
                }
                // Spawn key light (spawn x=-11 was dark in Act3/4).
                var old = GameObject.Find($"Iter9_{act}_SpawnKey");
                if (old) Object.DestroyImmediate(old);
                var lg = new GameObject($"Iter9_{act}_SpawnKey");
                lg.transform.position = new Vector3(-11f, 2.4f, -3.2f);
                var li = lg.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(1f, 0.72f, 0.46f);
                li.intensity = 30f; li.range = 16f;
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Debug.Log($"[Iter9c] {act} beetles restored={restored}");
            }

            // Doll variant test in Act1 Room6 (not saved).
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            GameObject carrier = null;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name == "Slice2_DollPatrol") carrier = go;
            if (carrier == null) { Debug.LogWarning("[Iter9c] carrier missing"); EditorApplication.Exit(0); return; }
            Material dollMat = null;
            foreach (var r in carrier.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name == "Iter9_RiggedDoll" ||
                    r.transform.IsChildOf(carrier.transform.Find("Iter9_RiggedDoll"))) continue;
                if (r.sharedMaterial) { dollMat = r.sharedMaterial; break; }
            }
            Debug.Log($"[Iter9c] static doll material={(dollMat ? dollMat.name : "null")}");
            var rigged = carrier.transform.Find("Iter9_RiggedDoll");
            if (rigged != null && dollMat != null)
                foreach (var r in rigged.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = dollMat;

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v9"));
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;

            if (rigged != null)
            {
                var anim = rigged.GetComponent<Animator>();
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    rigged.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    if (anim) { anim.Rebind(); for (int i = 0; i < 30; i++) anim.Update(0.05f); }
                    Shot(cam, dir, $"DollYaw{(int)yaw}.png",
                        new Vector3(137.4f, 2.0f, -6.4f), new Vector3(140.8f, 0.8f, 1.8f));
                }
            }
            Debug.Log("[Iter9c] ALL DONE (Act1 test not saved)");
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
