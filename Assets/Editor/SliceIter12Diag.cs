using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Iter12 diag: Ch2 baseline (room centers, camera, fog,
    /// material colors) + captures; Ch1_Act4 dressing inventory.</summary>
    public static class SliceIter12Diag
    {
        public static void Run()
        {
            foreach (var act in new[] { "Ch2_Act1", "Ch2_Act2", "Ch2_Act3", "Ch2_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Diag(act);
                Capture(act);
            }
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act4.unity", OpenSceneMode.Single);
            Act4Inventory();
            Capture("Ch1_Act4");
            Debug.Log("[Iter12Diag] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static List<float> RoomCenters()
        {
            var xs = new List<float>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name.StartsWith("Room") && go.name.Contains("Zone"))
                    xs.Add(go.transform.position.x);
            xs.Sort();
            return xs;
        }

        private static void Diag(string act)
        {
            var xs = RoomCenters();
            Debug.Log($"[Iter12Diag] {act} roomzone xs={string.Join(",", xs.Select(x => x.ToString("0.0")))}");
            foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
                Debug.Log($"[Iter12Diag] {act} cam offset={cam.offsetDirection} maxZ={cam.interiorMaxAbsZ} maxY={cam.interiorMaxY} look={cam.lookHeight} maxDist={cam.maxDistance} occlusion={(cam.GetComponent<CameraOcclusionFade>() != null)}");
            Debug.Log($"[Iter12Diag] {act} fog={RenderSettings.fog} density={RenderSettings.fogDensity} ambientMode={RenderSettings.ambientMode} ambient={RenderSettings.ambientLight}");
            var tink = GameObject.Find("Tinkerer"); var arch = GameObject.Find("Archer");
            Debug.Log($"[Iter12Diag] {act} tink={(tink ? tink.transform.position.ToString() : "null")} arch={(arch ? arch.transform.position.ToString() : "null")}");
            int lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            int rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            Debug.Log($"[Iter12Diag] {act} lights={lights} renderers={rends}");
            var names = new Dictionary<string, int>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                names[n] = names.TryGetValue(n, out var c) ? c + 1 : 1;
            }
            Debug.Log($"[Iter12Diag] {act} topnames=" + string.Join(" ", names.OrderByDescending(k => k.Value).Take(18).Select(k => $"{k.Key}x{k.Value}")));
            var seen = new HashSet<Material>(); int white = 0, green = 0, red = 0;
            var sample = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_BaseColor")) continue;
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) continue;
                    Color c = m.GetColor("_BaseColor");
                    if (c.r > 0.93f && c.g > 0.93f && c.b > 0.93f) { white++; if (sample.Count < 12) sample.Add("W:" + m.name); }
                    else if (c.g > c.r + 0.25f && c.g > c.b + 0.25f) { green++; sample.Add("G:" + m.name); }
                    else if (c.r > c.g + 0.35f && c.r > c.b + 0.35f) { red++; if (sample.Count < 16) sample.Add("R:" + m.name + c); }
                }
            Debug.Log($"[Iter12Diag] {act} untextured white={white} green={green} red={red} sample={string.Join(",", sample)}");
        }

        private static void Act4Inventory()
        {
            var groups = new Dictionary<string, (int n, float maxY, float minY, Vector3 sizeSum)>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                if (!n.Contains("Dress") && !n.Contains("Shard") && !n.Contains("Debris") && !n.Contains("Warren")) continue;
                var b = r.bounds;
                if (!groups.TryGetValue(n, out var g)) g = (0, -999f, 999f, Vector3.zero);
                g.n++; g.maxY = Mathf.Max(g.maxY, b.max.y); g.minY = Mathf.Min(g.minY, b.min.y); g.sizeSum += b.size;
                groups[n] = g;
            }
            foreach (var k in groups.OrderByDescending(k => k.Value.n))
                Debug.Log($"[Iter12Diag] Act4 dress {k.Key} n={k.Value.n} yRange={k.Value.minY:0.00}..{k.Value.maxY:0.00} avgSize={k.Value.sizeSum / k.Value.n}");
            // floor-level renderers in play lane that look like shards
            var small = new Dictionary<string, int>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                if (b.center.y < 0.35f && b.size.y < 0.5f && b.size.x < 2.5f && Mathf.Abs(b.center.z) < 3.6f)
                {
                    string n = r.gameObject.name;
                    small[n] = small.TryGetValue(n, out var c) ? c + 1 : 1;
                }
            }
            Debug.Log("[Iter12Diag] Act4 floorlane=" + string.Join(" ", small.OrderByDescending(k => k.Value).Take(20).Select(k => $"{k.Key}x{k.Value}")));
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
                "..", "Assets_Raw/Core/_previews/slice_ch2_v12base"));
            Directory.CreateDirectory(dir);
            var xs = RoomCenters();
            if (xs.Count == 0) xs = Enumerable.Range(0, 8).Select(i => i * 70f).ToList();
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            Shot(cam, dir, "_warmup.png", new Vector3(xs[0] - 2.6f, 2f, -6.4f), new Vector3(xs[0] + 0.8f, 0.8f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(xs[0] - 2.6f, 2f, -6.4f), new Vector3(xs[0] + 0.8f, 0.8f, 1.8f));
            for (int i = 0; i < xs.Count && i < 8; i++)
                Shot(cam, dir, $"{act}_Room{i + 1}.png",
                    new Vector3(xs[i] - 2.6f, 2.0f, -6.4f),
                    new Vector3(xs[i] + 0.8f, 0.8f, 1.8f));
        }
    }
}
