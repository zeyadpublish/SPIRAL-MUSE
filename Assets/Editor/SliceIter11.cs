using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter11: Act2 prison highlights + white arch tone, Act3/4
    /// foreground fill lights, Act4 debris thin + dark door slabs moved
    /// north, standing doll candidate (Mixamo Zombiegirl rigged) test
    /// snapshot beside static doll (not adopted until frame gate),
    /// snapshot all rooms Acts1-4 to slice_ch1_v11.</summary>
    public static class SliceIter11
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act1", 28f }, { "Ch1_Act2", 30f },
                { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        public static void Run()
        {
            ToneHeroMaterials();
            foreach (var act in new[] { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4", "Ch1_Act1" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                float sp = Spacing[act];
                if (act == "Ch1_Act2") { ToneWhiteArch(act); DimPrisonLights(act); }
                if (act == "Ch1_Act3" || act == "Ch1_Act4") ForegroundFills(act, sp);
                if (act == "Ch1_Act4") { ThinDebrisMore(act); MoveDarkSlabs(act); }
                if (act != "Ch1_Act1")
                {
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc, path);
                }
                CaptureRooms(act, sp);
                if (act == "Ch1_Act1") DollCandidateShot(sp);
                Debug.Log($"[Iter11] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter11] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void ToneHeroMaterials()
        {
            var tones = new Dictionary<string, Color> {
                { "HeroEnv_Prison", new Color(0.20f, 0.19f, 0.18f) },
                { "HeroEnv_Gallery", new Color(0.34f, 0.32f, 0.30f) } };
            foreach (var kv in tones)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{kv.Key}.mat");
                if (m == null) continue;
                m.SetColor("_BaseColor", kv.Value);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(m);
                Debug.Log($"[Iter11] toned {kv.Key} -> {kv.Value} smooth .12");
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

        // White arch Act2 R2: tone near-white base colors even when textured
        // (iter10 skipped mapped materials), skip emissive lanterns/glass.
        private static void ToneWhiteArch(string act)
        {
            var seen = new HashSet<Material>();
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_BaseColor")) continue;
                    string ln = m.name.ToLowerInvariant();
                    if (ln.Contains("lantern") || ln.Contains("glass") ||
                        ln.Contains("mirror") || ln.Contains("candle") ||
                        ln.Contains("flame") || ln.Contains("eye")) continue;
                    Color c = m.GetColor("_BaseColor");
                    if (c.r > 0.78f && c.g > 0.78f && c.b > 0.78f)
                    {
                        m.SetColor("_BaseColor", new Color(0.42f, 0.40f, 0.37f, c.a));
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                        EditorUtility.SetDirty(m); n++;
                        Debug.Log($"[Iter11] {act} toned near-white {m.name} was {c} on {r.gameObject.name}");
                    }
                }
            }
            Debug.Log($"[Iter11] {act} toned {n} near-white materials");
        }

        // Dim point lights close to Act2 Room1 hero prison (x<15) so its
        // bright texture stops blowing out locally.
        private static void DimPrisonLights(string act)
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Point) continue;
                if (l.transform.position.x > 16f) continue;
                if (l.intensity > 14f) { l.intensity = 14f; n++; }
            }
            Debug.Log($"[Iter11] {act} dimmed {n} Room1 point lights to 14");
        }

        private static void ForegroundFills(string act, float sp)
        {
            int n = 0;
            for (int room = 0; room < 8; room++)
            {
                float cx = room * sp;
                string name = $"Iter11_FG_{act}_R{room + 1}";
                var old = GameObject.Find(name);
                if (old) Object.DestroyImmediate(old);
                var go = new GameObject(name);
                go.transform.position = new Vector3(cx, 1.7f, -3.1f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.82f, 0.62f);
                l.intensity = 9f;
                l.range = 11f;
                l.shadows = LightShadows.None;
                n++;
            }
            // Slight ambient lift so south foregrounds read
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.31f, 0.33f);
            Debug.Log($"[Iter11] {act} FG fills {n}, ambient lift");
        }

        private static void ThinDebrisMore(string act)
        {
            int n = 0, i = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!(nm.Contains("Debris") || nm.Contains("Rubble") ||
                      nm.Contains("Shatter") || nm.Contains("Crumble"))) continue;
                if (!r.enabled) continue;
                if ((i++ % 3) != 0) { r.enabled = false; n++; }
            }
            Debug.Log($"[Iter11] {act} thinned {n} more debris renderers");
        }

        // Big dark slabs in south foreground (door slabs) -> north wall.
        private static void MoveDarkSlabs(string act)
        {
            int n = 0;
            var roots = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string nm = t.name;
                if (nm.Contains("Door") || nm.Contains("Slab") || nm.Contains("Gate"))
                    roots.Add(t);
            }
            foreach (var t in roots)
            {
                var b = BoundsOf(t.gameObject);
                if (b.center.z > -1.8f || b.size.y < 1.6f || b.size.x < 0.8f) continue;
                t.position += new Vector3(0f, -b.min.y, 3.55f - b.center.z);
                n++;
                Debug.Log($"[Iter11] {act} moved dark slab {t.name} size={b.size} north");
            }
            Debug.Log($"[Iter11] {act} moved {n} dark slabs");
        }

        private static void DollCandidateShot(float sp)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Mixamo/MIXAMO_Zombiegirl_W_Kurniawan.fbx");
            if (prefab == null) { Debug.LogWarning("[Iter11] no Zombiegirl"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Iter11_DollCandidate";
            float cx = 5 * sp; // Room6
            go.transform.position = new Vector3(cx + 3.2f, 0f, 0.6f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var b = BoundsOf(go);
            if (b.size.y > 0.01f)
            {
                go.transform.localScale *= 3.0f / b.size.y;
                b = BoundsOf(go);
                go.transform.position += new Vector3(0f, -b.min.y, 0f);
            }
            var anim = go.GetComponentInChildren<Animator>();
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animations/Iter9_DollWalk.controller");
            if (anim != null && ctrl != null) anim.runtimeAnimatorController = ctrl;
            Debug.Log($"[Iter11] doll candidate bounds={BoundsOf(go).size} anim={anim != null}");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v11"));
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            Shot(cam, dir, "DollCandidate_Zombiegirl.png",
                new Vector3(cx + 1.2f, 1.9f, -6.2f),
                new Vector3(cx + 2.4f, 1.1f, 1.2f));
            Object.DestroyImmediate(go); // test only, not adopted/saved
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
