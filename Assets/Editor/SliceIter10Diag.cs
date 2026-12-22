using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter10Diag
    {
        public static void Run()
        {
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{act}.unity", OpenSceneMode.Single);
                Debug.Log($"[Diag10] ==== {act} ====");
                var mats = new Dictionary<string, int>();
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled) continue;
                    var b = r.bounds;
                    string path = Path(r.transform);
                    // Large foreground occluders (bone props / mound)
                    if (b.center.z < -1.2f && (b.size.x > 1.6f || b.size.y > 1.6f) && b.size.y < 6f)
                        Debug.Log($"[Diag10] FG {path} c={b.center} s={b.size} mat={MatName(r)}");
                    // Hero prison/gallery materials
                    if (path.Contains("Iter9_") && (path.Contains("Prison") || path.Contains("Gallery")))
                    {
                        foreach (var m in r.sharedMaterials)
                            if (m != null && !mats.ContainsKey(m.name))
                            {
                                mats[m.name] = 1;
                                Debug.Log($"[Diag10] HERO {path} mat={m.name} base={Col(m, "_BaseColor")} emis={Col(m, "_EmissionColor")} map={(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "none")}");
                            }
                    }
                    // Teal-ish materials (Act4 door frames)
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.HasProperty("_BaseColor")) continue;
                        Color c = m.GetColor("_BaseColor");
                        if (c.g > 0.45f && c.b > 0.45f && c.r < c.g * 0.75f && b.size.y > 0.8f)
                        {
                            string k = "teal:" + m.name;
                            if (!mats.ContainsKey(k)) { mats[k] = 1; Debug.Log($"[Diag10] TEAL {path} c={b.center} s={b.size} mat={m.name} col={c} map={(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null)}"); }
                        }
                        if (c.r > 0.85f && c.g > 0.85f && c.b > 0.85f && b.size.y > 0.7f &&
                            !(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null))
                        {
                            string k = "white:" + m.name;
                            if (!mats.ContainsKey(k)) { mats[k] = 1; Debug.Log($"[Diag10] WHITE {path} c={b.center} s={b.size} mat={m.name} col={c}"); }
                        }
                    }
                }
                // Act3 Room2 mound zone detail (cx=52)
                if (act == "Ch1_Act3")
                    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        if (!r.enabled) continue;
                        var b = r.bounds;
                        if (Mathf.Abs(b.center.x - 52f) < 14f && b.center.z < -0.5f && b.size.magnitude > 1.2f)
                            Debug.Log($"[Diag10] A3R2 {Path(r.transform)} c={b.center} s={b.size} mat={MatName(r)}");
                    }
                // Debris count Act4
                if (act == "Ch1_Act4")
                {
                    int debris = 0;
                    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                        if (r.enabled && r.bounds.size.magnitude < 0.9f && r.bounds.center.y < 0.5f) debris++;
                    Debug.Log($"[Diag10] Act4 small floor renderers={debris}");
                }
            }
            Debug.Log("[Diag10] ALL DONE");
            EditorApplication.Exit(0);
        }
        private static string Path(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
        private static string MatName(Renderer r) =>
            r.sharedMaterial != null ? r.sharedMaterial.name : "null";
        private static string Col(Material m, string p) =>
            m.HasProperty(p) ? m.GetColor(p).ToString() : "n/a";
    }
}
