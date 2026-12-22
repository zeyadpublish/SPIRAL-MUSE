using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter11b: restore shared textured materials over-toned in
    /// 11 (Q_*, chalk, character), tone Act2 arch objects specifically,
    /// stronger Act3/4 FG fills, Act4 diag + debris/slab by bounds,
    /// re-snapshot Acts2-4.</summary>
    public static class SliceIter11b
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act2", 30f }, { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        private static readonly Dictionary<string, Color> Restore =
            new Dictionary<string, Color> {
                { "Q_stone", Color.white }, { "Q_wood", Color.white },
                { "Q_bone", Color.white }, { "Q_metal", Color.white },
                { "Q12002-1all-3", new Color(.8f,.8f,.8f) },
                { "Chalk_Handprint", new Color(1.6f,1.6f,1.45f,.98f) },
                { "white", new Color(.98f,.98f,.98f) },
                { "parasiteZombie_diffuse", Color.white },
                { "Arrow", Color.white }, { "Handle", Color.white },
                { "Crate", new Color(.8f,.8f,.8f) },
                { "Barrel", new Color(.8f,.8f,.8f) },
                { "Cloth", new Color(.8f,.8f,.8f) },
                { "Cloth2", new Color(.8f,.8f,.8f) },
                { "PSX_Dungeon_Teal", new Color(.96f,.94f,.88f) },
                { "Chain", new Color(.906f,.906f,.906f) },
                { "geo1_PBR", Color.white },
                { "material", Color.white },
            };

        public static void Run()
        {
            RestoreMaterials();
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                float sp = Spacing[act];
                if (act == "Ch1_Act2") ToneArchObjects(act);
                if (act != "Ch1_Act2") StrongerFills(act);
                if (act == "Ch1_Act4") Act4Cleanup(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, sp);
                Debug.Log($"[Iter11b] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter11b] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void RestoreMaterials()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null || !Restore.TryGetValue(m.name, out var c)) continue;
                if (!m.HasProperty("_BaseColor")) continue;
                // only restore ones iter11 actually darkened (~0.42)
                Color cur = m.GetColor("_BaseColor");
                if (cur.r > 0.5f) continue;
                m.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(m); n++;
                Debug.Log($"[Iter11b] restored {m.name} {p} -> {c}");
            }
            Debug.Log($"[Iter11b] restored {n} materials");
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        private static void ToneArchObjects(string act)
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                // Room2 area, log candidates; tone arch-named + cream house
                if (b.center.x > 18f && b.center.x < 44f && b.size.y > 0.8f)
                {
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.HasProperty("_BaseColor"))
                            Debug.Log($"[Iter11b] R2 cand {r.gameObject.name} mat={m.name} base={m.GetColor("_BaseColor")} size={b.size} c={b.center}");
                }
                string nm = r.gameObject.name.ToLowerInvariant();
                if (!(nm.Contains("arch") || nm.Contains("house") || nm.Contains("cottage")))
                    continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var clone = new Material(mats[i]);
                    clone.name = mats[i].name + "_Iter11Stone";
                    if (clone.HasProperty("_BaseColor"))
                        clone.SetColor("_BaseColor", new Color(0.38f, 0.36f, 0.33f));
                    if (clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", 0.12f);
                    mats[i] = clone; n++;
                }
                r.sharedMaterials = mats;
            }
            Debug.Log($"[Iter11b] {act} arch slots toned {n}");
        }

        private static void StrongerFills(string act)
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!l.gameObject.name.StartsWith("Iter11_FG")) continue;
                l.intensity = 17f; l.range = 14f; n++;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.31f, 0.36f, 0.38f);
            Debug.Log($"[Iter11b] {act} FG fills ->17 x{n}, ambient up");
        }

        private static void Act4Cleanup(string act)
        {
            // Diag: large south-foreground renderers + small floor debris
            int moved = 0, thinned = 0, i = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                if (b.center.z < -1.8f && b.size.y > 1.5f && b.size.x > 0.9f &&
                    !r.gameObject.name.Contains("SouthWall") &&
                    !r.gameObject.name.StartsWith("Iter10"))
                {
                    Debug.Log($"[Iter11b] Act4 FG large {r.gameObject.name} size={b.size} c={b.center}");
                    // move its root north if it looks like a slab/door/arch
                    string nm = r.gameObject.name.ToLowerInvariant();
                    if (nm.Contains("door") || nm.Contains("arch") || nm.Contains("gate") ||
                        nm.Contains("slab") || nm.Contains("frame") || nm.Contains("portal"))
                    {
                        r.transform.position += new Vector3(0f, 0f, 3.55f - b.center.z);
                        moved++;
                    }
                }
                // small shattered debris on floor: thin 2 of 3
                if (b.size.x < 0.45f && b.size.y < 0.3f && b.center.y < 0.25f &&
                    b.center.z > -3.5f && b.center.z < 3.5f)
                {
                    string nm = r.gameObject.name.ToLowerInvariant();
                    if (nm.Contains("debris") || nm.Contains("rubble") || nm.Contains("shard") ||
                        nm.Contains("rock") || nm.Contains("stone") || nm.Contains("chunk") ||
                        nm.Contains("bone") || nm.Contains("skull"))
                    {
                        if ((i++ % 3) != 0) { r.enabled = false; thinned++; }
                    }
                }
            }
            Debug.Log($"[Iter11b] {act} moved slabs {moved}, thinned debris {thinned}");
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
                "..", "Assets_Raw/Core/_previews/slice_ch1_v11"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            string tag = act.Replace("Ch1_", "");
            for (int i2 = 0; i2 < 8; i2++)
            {
                float cx = i2 * sp;
                Shot(cam, dir, $"{tag}_Room{i2 + 1}.png",
                    new Vector3(cx - 2.6f, 2.0f, -6.4f),
                    new Vector3(cx + 0.8f, 0.8f, 1.8f));
            }
        }
    }
}
