using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter10: Acts2-4 density dressing (HQ props north wall +
    /// low south foreground), prison/gallery tone, white lambert/Chain tone,
    /// Case_Glass smoky (teal frames), 700m FloorS normalize, giant south
    /// DressS mound shrink, giant bone props to north, Act4 debris thin,
    /// snapshot all rooms Acts1-4 to slice_ch1_v10.</summary>
    public static class SliceIter10
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act1", 28f }, { "Ch1_Act2", 30f },
                { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        // HQ prop pool: model, height
        private static readonly (string, float)[] NorthProps = {
            ("HQ_Coffin", 1.9f), ("HQ_SkullCabinet", 2.1f), ("HQ_Angel", 2.3f),
            ("HQ_CratesBarrels", 1.2f), ("HQ_Lantern", 0.9f), ("HQ_Mirror", 2.0f),
            ("HQ_Coffin", 1.6f), ("HQ_SkullCabinet", 1.8f) };
        private static readonly (string, float)[] SouthProps = {
            ("HQ_CratesBarrels", 0.75f), ("HQ_Lantern", 0.65f), ("HQ_Coffin", 0.9f) };

        public static void Run()
        {
            ToneHeroMaterials();
            foreach (var act in new[] { "Ch1_Act1", "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                float sp = Spacing[act];
                NormalizeFloors(act);
                ShrinkSouthDressing(act);
                MoveGiantBones(act);
                if (act == "Ch1_Act4") ThinDebris(act);
                if (act != "Ch1_Act1") DensityDressing(act, sp);
                ToneWhiteMaterials(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, sp);
                Debug.Log($"[Iter10] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter10] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void ToneHeroMaterials()
        {
            var tones = new Dictionary<string, Color> {
                { "HeroEnv_Prison", new Color(0.50f, 0.48f, 0.45f) },
                { "HeroEnv_Gallery", new Color(0.54f, 0.52f, 0.49f) } };
            foreach (var kv in tones)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{kv.Key}.mat");
                if (m == null) continue;
                m.SetColor("_BaseColor", kv.Value);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                EditorUtility.SetDirty(m);
                Debug.Log($"[Iter10] toned {kv.Key} -> {kv.Value}");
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

        private static void NormalizeFloors(string act)
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.name != "FloorS" && r.gameObject.name != "FloorN") continue;
                var b = r.bounds;
                if (b.size.x < 100f) continue;
                var t = r.transform;
                t.localScale = new Vector3(t.localScale.x * 30f / b.size.x,
                    t.localScale.y, t.localScale.z * 9f / Mathf.Max(0.01f, b.size.z));
                n++;
            }
            Debug.Log($"[Iter10] {act} normalized {n} giant floors");
        }

        private static void ShrinkSouthDressing(string act)
        {
            int n = 0;
            var roots = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("DressS")) roots.Add(t.gameObject);
            foreach (var go in roots)
            {
                var b = BoundsOf(go);
                if (b.center.z > -3.6f || b.size.x < 2.2f) continue;
                go.transform.localScale *= 0.5f;
                var b2 = BoundsOf(go);
                go.transform.position += new Vector3(0f, -b2.min.y, -4.05f - b2.center.z);
                n++;
            }
            Debug.Log($"[Iter10] {act} shrank {n} south DressS mounds");
        }

        private static void MoveGiantBones(string act)
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.Contains("Bone")) continue;
                var b = BoundsOf(t.gameObject);
                if (b.size.x < 2f || b.center.z > 1f) continue;
                t.localScale *= 0.6f;
                var b2 = BoundsOf(t.gameObject);
                t.position += new Vector3(0f, -b2.min.y, 2.7f - b2.center.z);
                n++;
            }
            Debug.Log($"[Iter10] {act} moved {n} giant bones north");
        }

        private static void ThinDebris(string act)
        {
            int n = 0, i = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!(nm.Contains("Debris") || nm.Contains("Rubble") ||
                      nm.Contains("Shatter") || nm.Contains("Crumble"))) continue;
                if ((i++ % 2) == 0 && r.enabled) { r.enabled = false; n++; }
            }
            Debug.Log($"[Iter10] {act} thinned {n} debris renderers");
        }

        private static GameObject PlaceHQ(string model, string name, Vector3 pos, float rotY, float height)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/HQ/{model}.fbx");
            if (prefab == null) { Debug.LogWarning($"[Iter10] missing {model}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var b = BoundsOf(go);
            if (b.size.y > 0.01f)
            {
                go.transform.localScale *= height / b.size.y;
                b = BoundsOf(go);
                go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            }
            // Fitted invisible collider wrapper
            b = BoundsOf(go);
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(b.center);
            var ls = go.transform.lossyScale;
            col.size = new Vector3(b.size.x / Mathf.Max(0.001f, ls.x),
                b.size.y / Mathf.Max(0.001f, ls.y), b.size.z / Mathf.Max(0.001f, ls.z));
            return go;
        }

        private static void DensityDressing(string act, float sp)
        {
            int actIdx = act.EndsWith("2") ? 2 : act.EndsWith("3") ? 3 : 4;
            int placed = 0;
            for (int room = 0; room < 8; room++)
            {
                float cx = room * sp;
                // Two north-wall hero props per room, deterministic variety
                for (int k = 0; k < 2; k++)
                {
                    var (model, h) = NorthProps[(room * 2 + k + actIdx * 3) % NorthProps.Length];
                    float x = cx + (k == 0 ? -6.5f : 5.5f) + ((room + k) % 3 - 1) * 1.3f;
                    float rot = ((room * 37 + k * 53 + actIdx * 11) % 40) - 20f;
                    if (PlaceHQ(model, $"Iter10_{act}_R{room + 1}N{k}", new Vector3(x, 0f, 3.25f), rot, h) != null)
                        placed++;
                }
                // One low south-foreground prop (FG layer, below sightline)
                var (sm, sh) = SouthProps[(room + actIdx) % SouthProps.Length];
                float sx = cx + ((room % 2 == 0) ? -4.5f : 6.5f);
                if (PlaceHQ(sm, $"Iter10_{act}_R{room + 1}S", new Vector3(sx, 0f, -3.35f),
                        (room * 61) % 50 - 25f, sh) != null)
                    placed++;
            }
            Debug.Log($"[Iter10] {act} density placed={placed}");
        }

        private static void ToneWhiteMaterials(string act)
        {
            var seen = new HashSet<Material>();
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_BaseColor")) continue;
                    if (m.name == "Case_Glass")
                    {
                        m.SetColor("_BaseColor", new Color(0.32f, 0.44f, 0.46f, 0.18f));
                        EditorUtility.SetDirty(m); n++; continue;
                    }
                    bool hasMap = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                    Color c = m.GetColor("_BaseColor");
                    if (!hasMap && c.r > 0.85f && c.g > 0.85f && c.b > 0.85f)
                    {
                        float v = m.name == "Chain" ? 0.38f : 0.52f;
                        m.SetColor("_BaseColor", new Color(v, v * 0.97f, v * 0.92f, c.a));
                        EditorUtility.SetDirty(m); n++;
                        Debug.Log($"[Iter10] {act} toned white {m.name} -> {v}");
                    }
                }
            }
            Debug.Log($"[Iter10] {act} toned {n} materials");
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
            var tink = GameObject.Find("Tinkerer");
            Vector3 s = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{tag}_Spawn.png",
                s + new Vector3(-1.7f, 1.35f, -3.7f),
                s + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
