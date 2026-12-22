using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;
using Spiral.Enemies;

namespace Spiral.Editor
{
    /// <summary>Iter9b: correct per-act room spacing (Act2 30m, Act3 52m,
    /// Act4 64m) for lights/hero/zones/snapshots, hero material tone,
    /// red-emissive tone, ambient lift, standing rigged doll adoption
    /// (humanoid avatar + Mixamo walk) in Act1 Room6 / Act2+3 chase /
    /// Act4 boss, snapshot every room.</summary>
    public static class SliceIter9b
    {
        private static readonly Dictionary<string, float> Spacing =
            new Dictionary<string, float> {
                { "Ch1_Act1", 28f }, { "Ch1_Act2", 30f },
                { "Ch1_Act3", 52f }, { "Ch1_Act4", 64f } };

        public static void Run()
        {
            ToneHeroMaterials();
            foreach (var act in new[] { "Ch1_Act1", "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" })
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                float sp = Spacing[act];
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.22f, 0.27f, 0.29f);
                if (act != "Ch1_Act1")
                {
                    RoomLights(act, sp);
                    HeroPlacement(act, sp);
                    PullbackZones(act, sp);
                    ToneRedEmissive(act);
                }
                AdoptRiggedDoll(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act, sp);
                Debug.Log($"[Iter9b] {act} DONE spacing={sp}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter9b] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void ToneHeroMaterials()
        {
            foreach (var name in new[] { "HeroEnv_Prison", "HeroEnv_Gallery", "HeroEnv_Playground" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{name}.mat");
                if (m == null) continue;
                m.SetColor("_BaseColor", new Color(0.72f, 0.70f, 0.67f));
                EditorUtility.SetDirty(m);
                Debug.Log($"[Iter9b] toned {name}");
            }
        }

        private static void AddLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject(name);
            lg.transform.position = pos;
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range;
        }

        private static void RoomLights(string act, float sp)
        {
            for (int i = 0; i < 8; i++)
            {
                float cx = i * sp;
                AddLight($"Iter9_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f),
                    new Color(1f, 0.70f, 0.44f), 26f, 17f);
                AddLight($"Iter9_{act}_R{i + 1}Teal", new Vector3(cx + 8f, 1.9f, 2.8f),
                    new Color(0.52f, 0.78f, 0.82f), 14f, 15f);
                AddLight($"Iter9_{act}_R{i + 1}Fill", new Vector3(cx + sp * 0.35f, 2.4f, -3.4f),
                    new Color(1f, 0.76f, 0.52f), 18f, 18f);
            }
        }

        private static GameObject Place(string model, string name, Vector3 pos, float rotY, float height)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/HeroEnv/HERO_{model}.fbx");
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/HeroEnv_{model}.mat");
            var rends = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends) if (mat) r.sharedMaterial = mat;
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    go.transform.localScale *= height / b.size.y;
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
                }
            }
            Debug.Log($"[Iter9b] placed {name} {go.transform.position}");
            return go;
        }

        private static void HeroPlacement(string act, float sp)
        {
            float R(int i) => (i - 1) * sp;
            if (act == "Ch1_Act2")
            {
                Place("Prison", "Iter9_Prison_Room1", new Vector3(R(1) - 2f, 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Room5", new Vector3(R(5), 0f, 2.6f), 180f, 4.4f);
                Place("Prison", "Iter9_Prison_Room8", new Vector3(R(8) - 6f, 0f, 3.4f), 180f, 3.8f);
            }
            else if (act == "Ch1_Act3")
            {
                Place("Gallery", "Iter9_Gallery_Room1", new Vector3(R(1), 0f, 2.6f), 180f, 4.4f);
                Place("Prison", "Iter9_Prison_Room6", new Vector3(R(6), 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Room8", new Vector3(R(8), 0f, 2.6f), 180f, 4.4f);
            }
            else if (act == "Ch1_Act4")
            {
                Place("Prison", "Iter9_Prison_Room1", new Vector3(R(1) - 2f, 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Boss", new Vector3(R(7), 0f, 2.8f), 180f, 5.2f);
                Place("Prison", "Iter9_Prison_Room8", new Vector3(R(8) - 6f, 0f, 3.4f), 180f, 3.8f);
                Place("Prison", "Iter9_Prison_Room8b", new Vector3(R(8) + 6f, 0f, 3.2f), 165f, 3.4f);
            }
        }

        private static void Zone(string name, float cx, float extra)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1.2f, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 4f, 9f);
            go.AddComponent<CameraPullbackZone>().extraDistance = extra;
        }

        private static void PullbackZones(string act, float sp)
        {
            Zone($"Iter9_PullEntry_{act}", 0f, 2.5f);
            Zone($"Iter9_PullMirror_{act}", 7f * sp, 2f);
            if (act == "Ch1_Act2") Zone("Iter9_PullChase_Act2", 5f * sp, 3.5f);
            if (act == "Ch1_Act3") Zone("Iter9_PullChase_Act3", 5f * sp, 3.5f);
            if (act == "Ch1_Act4") Zone("Iter9_PullBoss_Act4", 6f * sp, 4f);
        }

        private static void ToneRedEmissive(string act)
        {
            var seen = new HashSet<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || !m.HasProperty("_EmissionColor")) continue;
                    Color e = m.GetColor("_EmissionColor");
                    if (e.r > 0.8f && e.r > e.g * 2.5f && e.r > e.b * 2.5f)
                    {
                        Debug.Log($"[Iter9b] {act} red emissive {m.name} {e} on {r.gameObject.name} c={r.bounds.center}");
                        m.SetColor("_EmissionColor", new Color(0.35f, 0.05f, 0.04f));
                        EditorUtility.SetDirty(m);
                    }
                    if (m.HasProperty("_BaseColor"))
                    {
                        Color c = m.GetColor("_BaseColor");
                        if (c.r > 0.85f && c.r > c.g * 2.2f && c.r > c.b * 2.2f &&
                            !(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null))
                        {
                            Debug.Log($"[Iter9b] {act} red base {m.name} {c} on {r.gameObject.name}");
                            m.SetColor("_BaseColor", new Color(0.45f, 0.16f, 0.13f, c.a));
                            EditorUtility.SetDirty(m);
                        }
                    }
                }
            }
        }

        private static void AdoptRiggedDoll(string act)
        {
            // Find doll visual roots: DollPatrol carrier (Act1) or named giants.
            var carriers = new List<GameObject>();
            foreach (var p in Object.FindObjectsByType<DollPatrol>(FindObjectsSortMode.None))
                carriers.Add(p.gameObject);
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if ((go.name == "GiantDoll_Chase" || go.name == "GiantDoll_Boss") &&
                    !carriers.Contains(go))
                    carriers.Add(go);
            Debug.Log($"[Iter9b] {act} doll carriers={carriers.Count}");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Slice2/SL_HorrorDollRigged.fbx");
            Avatar avatar = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Models/Slice2/SL_HorrorDollRigged.fbx"))
                if (a is Avatar av) avatar = av;
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animations/Iter9_DollWalk.controller");
            if (prefab == null || avatar == null || ctrl == null)
            { Debug.LogWarning("[Iter9b] doll rig assets missing"); return; }

            foreach (var carrier in carriers)
            {
                var old = carrier.transform.Find("Iter9_RiggedDoll");
                if (old) Object.DestroyImmediate(old.gameObject);
                // Hide static visual renderers (not the new rigged child).
                foreach (var r in carrier.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "Iter9_RiggedDoll";
                go.transform.SetParent(carrier.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                // Normalize to ~3.0m world height regardless of carrier scale.
                var rends = go.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    if (b.size.y > 0.01f)
                    {
                        float f = 3.0f / b.size.y;
                        go.transform.localScale *= f;
                        b = rends[0].bounds;
                        foreach (var r in rends) b.Encapsulate(r.bounds);
                        go.transform.position += new Vector3(
                            carrier.transform.position.x - b.center.x,
                            carrier.transform.position.y - b.min.y,
                            carrier.transform.position.z - b.center.z);
                    }
                }
                var anim = go.GetComponent<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                anim.avatar = avatar;
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.Rebind();
                for (int i = 0; i < 30; i++) anim.Update(0.05f);
                var b2 = rends.Length > 0 ? rends[0].bounds : new Bounds();
                foreach (var r in rends) b2.Encapsulate(r.bounds);
                Debug.Log($"[Iter9b] {act} rigged doll on {carrier.name} posed bounds c={b2.center} s={b2.size}");
            }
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
                "..", "Assets_Raw/Core/_previews/slice_ch1_v9"));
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
