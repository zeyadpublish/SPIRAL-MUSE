using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter10c: rescale stood-up giant Iter10 props (angel/crates),
    /// angel stone material, thin mirror props silver, lambert tone,
    /// re-snapshot Acts2-4.</summary>
    public static class SliceIter10c
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act2", 30f }, { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        public static void Run()
        {
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                FixProps(act);
                ToneLambert(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, Spacing[act]);
                Debug.Log($"[Iter10c] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter10c] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        private static void FixProps(string act)
        {
            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter6_AngelStone.mat");
            int scaled = 0, silvered = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.parent != null || !t.name.StartsWith("Iter10_")) continue;
                var b = BoundsOf(t.gameObject);
                if (b.size.y > 3.4f)
                {
                    float target = b.size.y > 6f ? 2.3f : 1.4f;
                    if (b.size.y > 6f && stone != null)
                        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                        {
                            var mats = r.sharedMaterials;
                            for (int i = 0; i < mats.Length; i++) mats[i] = stone;
                            r.sharedMaterials = mats;
                        }
                    t.localScale *= target / b.size.y;
                    var b2 = BoundsOf(t.gameObject);
                    t.position += new Vector3(b.center.x - b2.center.x, -b2.min.y, 3.25f - b2.center.z);
                    scaled++;
                    Debug.Log($"[Iter10c] {act} {t.name} scaled y {b.size.y:F1}->{target}");
                    b = BoundsOf(t.gameObject);
                }
                // Thin tall prop = ornate mirror: silver glass
                if (silver != null && b.size.z < 0.35f && b.size.y > 1.6f)
                {
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) mats[i] = silver;
                        r.sharedMaterials = mats;
                    }
                    silvered++;
                }
            }
            Debug.Log($"[Iter10c] {act} scaled={scaled} silvered={silvered}");
        }

        private static void ToneLambert(string act)
        {
            var seen = new HashSet<Material>();
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_BaseColor")) continue;
                    if (!m.name.StartsWith("lambert")) continue;
                    Color c = m.GetColor("_BaseColor");
                    if (c.r > 0.6f && c.g > 0.6f && c.b > 0.6f)
                    {
                        m.SetColor("_BaseColor", new Color(0.45f, 0.44f, 0.42f, c.a));
                        EditorUtility.SetDirty(m); n++;
                    }
                }
            Debug.Log($"[Iter10c] {act} lambert toned {n}");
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
