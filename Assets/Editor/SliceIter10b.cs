using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter10b: red cabinet desat, prison darker, lying-flat
    /// Iter10 angels stood up, mirror silver, DressS shrink more,
    /// Act4 small debris thin, re-snapshot Acts2-4.</summary>
    public static class SliceIter10b
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act2", 30f }, { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        public static void Run()
        {
            ToneHero();
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                DesatRed(act);
                FixIter10Props(act);
                ShrinkDressMore(act);
                if (act == "Ch1_Act4") ThinSmall(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, Spacing[act]);
                Debug.Log($"[Iter10b] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter10b] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void ToneHero()
        {
            var tones = new Dictionary<string, Color> {
                { "HeroEnv_Prison", new Color(0.32f, 0.31f, 0.29f) },
                { "HeroEnv_Gallery", new Color(0.42f, 0.40f, 0.38f) } };
            foreach (var kv in tones)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{kv.Key}.mat");
                if (m == null) continue;
                m.SetColor("_BaseColor", kv.Value);
                EditorUtility.SetDirty(m);
            }
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        private static void DesatRed(string act)
        {
            var seen = new HashSet<Material>();
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_BaseColor")) continue;
                    Color c = m.GetColor("_BaseColor");
                    if (c.r > 0.55f && c.r > c.g * 1.9f && c.r > c.b * 1.9f)
                    {
                        m.SetColor("_BaseColor", new Color(c.r * 0.42f, c.g + 0.10f, c.b + 0.09f, c.a));
                        EditorUtility.SetDirty(m); n++;
                        Debug.Log($"[Iter10b] {act} desat red {m.name} {c}");
                    }
                    if (m.HasProperty("_EmissionColor"))
                    {
                        Color e = m.GetColor("_EmissionColor");
                        if (e.r > 0.5f && e.r > e.g * 2f)
                        { m.SetColor("_EmissionColor", new Color(0.22f, 0.04f, 0.03f)); EditorUtility.SetDirty(m); }
                    }
                }
            Debug.Log($"[Iter10b] {act} desat {n}");
        }

        private static void FixIter10Props(string act)
        {
            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
            int stood = 0, silvered = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.parent != null || !t.name.StartsWith("Iter10_")) continue;
                var b = BoundsOf(t.gameObject);
                Debug.Log($"[Iter10b] {act} {t.name} bounds c={b.center} s={b.size}");
                // Lying-flat prop (angel FBX axis): stand it up
                if (b.size.y < 0.4f * Mathf.Max(b.size.x, b.size.z) && b.size.y > 0.05f)
                {
                    t.Rotate(-90f, 0f, 0f, Space.Self);
                    var b2 = BoundsOf(t.gameObject);
                    t.position += new Vector3(b.center.x - b2.center.x, -b2.min.y, b.center.z - b2.center.z);
                    stood++;
                }
                // White oval mirror glass -> silver
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.HasProperty("_BaseColor")) continue;
                        Color c = m.GetColor("_BaseColor");
                        bool hasMap = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                        if (silver != null && !hasMap && c.r > 0.8f && c.g > 0.8f && c.b > 0.8f)
                        {
                            var mats = r.sharedMaterials;
                            for (int i = 0; i < mats.Length; i++) if (mats[i] == m) mats[i] = silver;
                            r.sharedMaterials = mats;
                            silvered++;
                        }
                    }
            }
            Debug.Log($"[Iter10b] {act} stood={stood} silvered={silvered}");
        }

        private static void ShrinkDressMore(string act)
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("DressS")) continue;
                var b = BoundsOf(t.gameObject);
                if (b.center.z > -3.6f || b.size.x < 1.4f) continue;
                t.localScale *= 0.6f;
                var b2 = BoundsOf(t.gameObject);
                t.position += new Vector3(0f, -b2.min.y, -4.3f - b2.center.z);
                n++;
            }
            Debug.Log($"[Iter10b] {act} DressS shrink2 {n}");
        }

        private static void ThinSmall(string act)
        {
            int n = 0, i = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                if (b.size.magnitude > 0.55f || b.center.y > 0.35f) continue;
                string p = r.transform.name;
                var t = r.transform;
                bool keep = false;
                while (t != null) { if (t.name.StartsWith("Iter10_") || t.name.Contains("Tinkerer") || t.name.Contains("Archer")) keep = true; t = t.parent; }
                if (keep) continue;
                if ((i++ % 2) == 0) { r.enabled = false; n++; }
            }
            Debug.Log($"[Iter10b] {act} thinned small {n}");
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
                "..", "Assets_Raw/Core/_previews/slice_ch1_v10"));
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
        }
    }
}
