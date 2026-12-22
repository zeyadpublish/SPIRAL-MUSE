using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter12b: fix gate failures - Act4 washout/white cloth/red
    /// figure, Ch2 foreground slabs/white conveyor/blob.</summary>
    public static class SliceIter12b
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
                Debug.Log($"[Iter12b] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter12b] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static Material CloneTone(Material src, Color col)
        {
            string name = "Iter12_Tone_" + src.name.Replace("/", "_");
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(src) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Fix(string act)
        {
            bool ch1 = act.StartsWith("Ch1");
            // Act4 washout: dim iter12 lights
            if (ch1)
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.gameObject.name.StartsWith("Iter12_"))
                        l.intensity *= l.gameObject.name.Contains("FG") ? 0.35f : 0.55f;
                }
                var floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter12_FloorStone.mat");
                if (floor) { floor.SetColor("_BaseColor", new Color(0.50f, 0.51f, 0.52f)); EditorUtility.SetDirty(floor); }
            }
            var cache = new Dictionary<Material, Material>();
            int toned = 0, shrunk = 0;
            var log = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                string nm = r.gameObject.name;
                // foreground slabs: large south dressing blocking camera lane
                if (nm.StartsWith("DressS") && b.size.y > 1.4f && b.center.z < -2.2f)
                {
                    r.transform.localScale *= 0.55f;
                    shrunk++;
                    continue;
                }
                if (nm.Contains("Chalk") || nm.Contains("Handprint") ||
                    nm.Contains("Lantern") || nm.Contains("Candle") ||
                    nm.Contains("Archer") || nm.Contains("Tinkerer") ||
                    nm.Contains("Iter12_Floor") || nm.Contains("Mirror")) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    if (m.name.StartsWith("Iter12_") || m.name.Contains("HeroEnv") ||
                        m.name.Contains("Iter7") || m.name.Contains("Iter6")) continue;
                    Color c = m.GetColor("_BaseColor");
                    bool white = c.r > 0.88f && c.g > 0.88f && c.b > 0.88f;
                    bool red = c.r > c.g + 0.30f && c.r > c.b + 0.30f && c.r > 0.45f;
                    bool green = c.g > c.r + 0.25f && c.g > c.b + 0.25f;
                    if (!white && !red && !green) continue;
                    if (!cache.TryGetValue(m, out var clone))
                    {
                        clone = CloneTone(m, red ? new Color(0.42f, 0.30f, 0.27f)
                                                 : new Color(0.52f, 0.50f, 0.47f));
                        cache[m] = clone;
                        if (log.Count < 20) log.Add($"{nm}:{m.name}={c}");
                    }
                    mats[i] = clone; changed = true; toned++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            Debug.Log($"[Iter12b] {act} toned slots={toned} south slabs shrunk={shrunk} sample={string.Join(",", log)}");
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
        }
    }
}
