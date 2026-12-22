using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter5b after frame gate: continuous Room1 prison backdrop,
    /// floor readable, foreground clip props off, Opening foreground cartoon
    /// bench/lantern off, closer snapshots.</summary>
    public static class SliceIter5b
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var prisonMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HeroEnv_Prison.mat");
            Place("Prison", "Iter5_Prison_Room1d", new Vector3(-6.5f, 0f, 3.6f), 188f, 3.7f, prisonMat);
            Place("Prison", "Iter5_Prison_Room1e", new Vector3(2.8f, 0f, 3.7f), 172f, 3.9f, prisonMat);

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Slice/Slice_Stone.mat");
            if (floorMat != null)
            {
                floorMat.SetColor("_BaseColor", new Color(1.15f, 1.08f, 0.98f));
                floorMat.SetTextureScale("_BaseMap", new Vector2(7f, 7f));
                floorMat.EnableKeyword("_EMISSION");
                floorMat.SetColor("_EmissionColor", new Color(0.10f, 0.09f, 0.08f));
                EditorUtility.SetDirty(floorMat);
            }
            int fg = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds; string n = r.gameObject.name;
                if (b.center.x > -16f && b.center.x < 16f && b.center.z < -1.6f &&
                    b.size.y > 0.18f && !n.Contains("Floor"))
                { Debug.Log($"[Iter5b] fg off {n} c={b.center} s={b.size}"); r.enabled = false; fg++; }
            }
            Debug.Log("[Iter5b] fg disabled=" + fg);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            CaptureRooms();

            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int off = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                var b = r.bounds;
                if ((n.Contains("bench") || n.Contains("lantern")) &&
                    b.center.x > -12f && b.center.x < 12f && b.center.z < -1.2f)
                { r.enabled = false; off++; Debug.Log($"[Iter5b] park fg off {r.gameObject.name} c={b.center}"); }
            }
            Debug.Log("[Iter5b] park fg off=" + off);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            CaptureOpening();
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter5b] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void Place(string model, string name, Vector3 pos,
            float rotY, float height, Material mat)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/HeroEnv/HERO_{model}.fbx");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            if (mat) foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            go.transform.localScale *= height / Mathf.Max(0.01f, b.size.y);
            b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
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

        private static string Dir()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v5"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void CaptureRooms()
        {
            string dir = Dir();
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                if (i == 0)
                    Shot(cam, dir, "Slice_Room1.png",
                        new Vector3(-7.5f, 2.0f, -6.2f), new Vector3(-1f, 1.0f, 2.4f));
                else
                    Shot(cam, dir, $"Slice_Room{i + 1}.png",
                        new Vector3(cx - 2.6f, 2.4f, -6.4f),
                        new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }
        }

        private static void CaptureOpening()
        {
            string dir = Dir();
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) return;
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null) c.enabled = false;
            Shot(cam, dir, "Opening_Park.png",
                new Vector3(-3.4f, 1.7f, -4.6f), new Vector3(0.6f, 0.8f, 1.8f));
            Shot(cam, dir, "Opening_Prison.png",
                new Vector3(24.5f, 2.0f, -4.6f), new Vector3(28f, 1.1f, 2.6f));
        }
    }
}
