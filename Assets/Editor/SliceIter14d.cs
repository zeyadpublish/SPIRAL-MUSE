using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter14b frame-gate fixes: lights re-placed at true 56m
    /// centers (Acts1-2), flat SL carousel replaced with CAR carousel,
    /// Room6 crowd/ringmaster/dummies z restored, ferris re-placed fresh,
    /// capture hides south backdrop tents/walls.</summary>
    public static class SliceIter14d
    {
        private static readonly string[] Acts = { "Ch3_Act1", "Ch3_Act2", "Ch3_Act3" };
        private static Color C(float r, float g, float b) => new Color(r, g, b);
        private static readonly Dictionary<string, Color[]> Pal =
            new Dictionary<string, Color[]>
        {
            { "Ch3_Act1", new[]{ C(1f,.62f,.40f), C(.85f,.35f,.42f) } },
            { "Ch3_Act2", new[]{ C(1f,.72f,.45f), C(.45f,.75f,.85f) } },
            { "Ch3_Act3", new[]{ C(1f,.70f,.38f), C(.62f,.45f,.95f) } },
        };

        public static void Run()
        {
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var centers = Enumerable.Range(0, 8).Select(i => i * 56f).ToList();
                RestoreZ(act);
                ResetRoomParents(act);
                ReplaceFlatCarousel(act, centers);
                ReplaceFerris(act, centers);
                RoomLights(act, centers);
                CannonFix(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                Capture(act, centers);
                Debug.Log($"[Iter14d] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter14d] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void RestoreZ(string act)
        {
            int n = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("Room6_") || go.name.StartsWith("Room7_"))
                { var p = go.transform.position; go.transform.position = new Vector3(p.x, p.y, 0f); n++; }
                else if (go.name.Contains("Ringmaster") && go.transform.position.z > 5f)
                { var p = go.transform.position; go.transform.position = new Vector3(p.x, p.y, 2.6f); n++; }
                else if (go.name.Contains("CarouselDummy") && go.transform.position.z > 5f)
                { var p = go.transform.position; go.transform.position = new Vector3(p.x, p.y, 3.3f); n++; }
            }
            Debug.Log($"[Iter14d] {act} z restored={n}");
        }

        private static void ResetRoomParents(string act)
        {
            int n=0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (!go.name.StartsWith("Room")) continue;
                if (go.transform.position != Vector3.zero || go.transform.rotation != Quaternion.identity)
                {
                    Debug.Log($"[Iter14d] {act} reset {go.name} pos={go.transform.position} rot={go.transform.rotation.eulerAngles}");
                    go.transform.position = Vector3.zero;
                    go.transform.rotation = Quaternion.identity;
                    n++;
                }
            }
            Debug.Log($"[Iter14d] {act} room parents reset={n}");
        }

        private static Material Mat(string name, Color col)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Place(string assetPath, string name, Vector3 pos, float rotY, float height)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogWarning("[Iter14d] missing " + assetPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            var cols = new[]{ new Color(.32f,.16f,.18f), new Color(.16f,.28f,.30f),
                new Color(.45f,.40f,.34f), new Color(.42f,.32f,.18f) };
            for (int i = 0; i < rends.Length; i++)
                rends[i].sharedMaterial = Mat($"Iter14_Carn{i % 4}", cols[i % 4]);
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                float s = height / Mathf.Max(0.01f, b.size.y);
                float maxDim = Mathf.Max(b.size.x, b.size.z) * s;
                if (maxDim > 8f) s *= 8f / maxDim;
                go.transform.localScale *= s;
                b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            }
            return go;
        }

        private static void ReplaceFlatCarousel(string act, List<float> centers)
        {
            // SL_Carousel is a flat disc (bounds y~1.2): remove, place real CAR carousel.
            int removed = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).ToList())
            {
                if (go == null) continue;
                if (go.name.Contains("Slice2_Carousel") ||
                    (go.name.Contains("North6") && act != "Ch3_Act2"))
                { Object.DestroyImmediate(go); removed++; }
            }
            Place("Assets/Models/Itch/Ch3/CAR_carousel.fbx", $"Iter14_{act}_Carousel",
                new Vector3(centers[5] + 6f, 0f, 5.6f), 28f, 5.4f);
            Debug.Log($"[Iter14d] {act} flat carousel removed={removed}, CAR carousel placed R6");
        }

        private static void ReplaceFerris(string act, List<float> centers)
        {
            Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter13_{act}_FerrisEntry",
                new Vector3(centers[0] + 2f, 0f, 6.5f), 180f, 9f);
            Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter13_{act}_FerrisExit",
                new Vector3(centers[7] + 2f, 0f, 6.5f), 195f, 9f);
            if (act == "Ch3_Act3")
            {
                Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter14_{act}_FerrisEntry",
                    new Vector3(centers[0] + 2f, 0f, 6.5f), 180f, 9f);
                Place("Assets/Models/HQ/HQ_Ferris.fbx", $"Iter14_{act}_FerrisExit",
                    new Vector3(centers[7] + 2f, 0f, 6.5f), 195f, 9f);
            }
        }

        private static void CannonFix(string act)
        {
            int n=0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.name.Contains("Cannon") && go.GetComponentInChildren<Renderer>(true)!=null)
                {
                    go.transform.localScale *= 0.45f;
                    var p=go.transform.position;
                    go.transform.position=new Vector3(p.x,0f,3.4f);
                    n++;
                }
                if (go.name.StartsWith("Iter14_CarouselLight"))
                {
                    var li=go.GetComponent<Light>(); if(li) li.intensity=13f;
                }
            }
            Debug.Log($"[Iter14d] {act} cannons shrunk={n}");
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

        private static void RoomLights(string act, List<float> centers)
        {
            // Remove iter13 lights placed at wrong 60m centers.
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).ToList())
                if (go != null && go.name.StartsWith("Iter13_Ch3")) Object.DestroyImmediate(go);
            var p = Pal[act];
            for (int i = 0; i < 8; i++)
            {
                float cx = centers[i];
                AddLight($"Iter14_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f), p[0], 26f, 18f);
                AddLight($"Iter14_{act}_R{i + 1}Accent", new Vector3(cx + 8f, 1.9f, 2.8f), p[1], 15f, 16f);
                AddLight($"Iter14_{act}_R{i + 1}FG", new Vector3(cx + 2f, 1.6f, -3.4f),
                    new Color(1f, 0.78f, 0.55f), 15f, 14f);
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

        private static void Capture(string act, List<float> centers)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch3_v14"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            // Capture-only: hide south backdrop that blocks the snapshot cam
            // (gameplay uses CameraOcclusionFade). Scene already saved.
            int hidden = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if ((b.center.z < -4.2f && b.size.y > 2.2f) ||
                    r.gameObject.name.Contains("SouthWall") ||
                    r.gameObject.name.Contains("SouthTent"))
                { r.enabled = false; hidden++; }
            }
            Debug.Log($"[Iter14d] {act} capture-hidden south backdrop={hidden}");
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 1.7f, -6.8f),
                new Vector3(centers[0] + 0.8f, 0.9f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(centers[0] - 2.6f, 1.7f, -6.8f),
                new Vector3(centers[0] + 0.8f, 0.9f, 1.8f));
            for (int i = 0; i < 8; i++)
            {
                if (i == 5)
                    Shot(cam, dir, $"{act}_Room{i + 1}.png",
                        new Vector3(centers[i] - 9f, 2.3f, -7.6f),
                        new Vector3(centers[i] + 5f, 1.0f, 2.4f));
                else
                    Shot(cam, dir, $"{act}_Room{i + 1}.png",
                        new Vector3(centers[i] - 2.6f, 1.7f, -6.8f),
                        new Vector3(centers[i] + 0.8f, 0.9f, 1.8f));
            }
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{act}_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
