using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter12c: Ch2 brightness recovery, south white cloth off,
    /// conveyor truss tone.</summary>
    public static class SliceIter12c
    {
        private static readonly string[] Acts =
            { "Ch1_Act4", "Ch2_Act1", "Ch2_Act2", "Ch2_Act3", "Ch2_Act4" };

        public static void Run()
        {
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Fix(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Capture(act);
                Debug.Log($"[Iter12c] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter12c] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void Fix(string act)
        {
            if (act.StartsWith("Ch2"))
            {
                RenderSettings.ambientLight = new Color(0.42f, 0.41f, 0.39f);
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.gameObject.name.StartsWith("Iter12_")) l.intensity *= 1.45f;
            }
            int clothOff = 0;
            var log = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                string nm = r.gameObject.name;
                bool south = b.center.z < -2.4f;
                if (!south || b.size.y < 0.5f) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    bool emissiveWhite = m.HasProperty("_EmissionColor") &&
                        m.GetColor("_EmissionColor").maxColorComponent > 0.35f;
                    bool clothName = nm.Contains("Cloth") || nm.Contains("Dress") ||
                                     m.name.Contains("Cloth") || m.name.Contains("cloth");
                    if (clothName && (emissiveWhite || m.name.Contains("Cloth")))
                    {
                        if (log.Count < 15) log.Add($"{nm}:{m.name} z={b.center.z:0.0} s={b.size}");
                        r.enabled = false; clothOff++;
                        break;
                    }
                }
            }
            Debug.Log($"[Iter12c] {act} south cloth off={clothOff} sample={string.Join(",", log)}");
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

        private static void Capture(string act)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", act.StartsWith("Ch2")
                    ? "Assets_Raw/Core/_previews/slice_ch2_v12"
                    : "Assets_Raw/Core/_previews/slice_ch1_v12"));
            var xs = new List<float>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name == "Chandelier") xs.Add(go.transform.position.x);
            xs.Sort();
            var centers = new List<float>();
            foreach (var x in xs)
                if (centers.Count == 0 || x - centers[centers.Count - 1] > 5f) centers.Add(x);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 2f, -6.4f),
                new Vector3(centers[0] + 0.8f, 0.8f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 2f, -6.4f),
                new Vector3(centers[0] + 0.8f, 0.8f, 1.8f));
            for (int i = 0; i < centers.Count && i < 8; i++)
                Shot(cam, dir, $"{act}_Room{i + 1}.png",
                    new Vector3(centers[i] - 2.6f, 2.0f, -6.4f),
                    new Vector3(centers[i] + 0.8f, 0.8f, 1.8f));
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{act}_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
