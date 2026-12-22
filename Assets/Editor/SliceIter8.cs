using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 8: spawn staging side-angle readable kids
    /// (side-by-side, facing +X profile, camera offset x -0.22 for a 3/4
    /// side diorama), foreground occlusion fade (CameraOcclusionFade +
    /// transparent-clone materials on large south slabs/arches so mirror
    /// approach is never half wall), Room1 foreground practicals,
    /// snapshots v8.</summary>
    public static class SliceIter8
    {
        private static readonly string[] Acts = {
            "Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4",
            "Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4",
            "Ch3_Act1","Ch3_Act2","Testbed" };

        public static void Run()
        {
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                if (!File.Exists(path)) continue;
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
                {
                    // Side-angle: camera west of the kids so spawn reads
                    // in profile, not cap-back-to-camera floor-heavy.
                    cam.offsetDirection = new Vector3(-0.22f, 0.20f, -1f);
                    cam.interiorMaxAbsZ = 3.9f;
                    cam.interiorMaxY = 2.05f;
                    cam.lookHeight = 0.58f;
                    if (cam.GetComponent<CameraOcclusionFade>() == null)
                        cam.gameObject.AddComponent<CameraOcclusionFade>();
                    Debug.Log($"[Iter8] {act} side cam + occlusion fade");
                }
                int faded = MakeOccludersFadeable();
                Debug.Log($"[Iter8] {act} fadeable occluders={faded}");
                if (act == "Ch1_Act1") { StageSpawn(); Room1Foreground(); }
                if (act == "Ch1_Act2") StageSpawn();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                if (act == "Ch1_Act1") CaptureRooms();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter8] ALL DONE");
            EditorApplication.Exit(0);
        }

        // Large foreground (south) renderers get transparent clones so
        // CameraOcclusionFade can alpha them via property block.
        private static int MakeOccludersFadeable()
        {
            var cache = new Dictionary<Material, Material>();
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                string nm = r.gameObject.name.ToLowerInvariant();
                if (nm.Contains("floor") || nm.Contains("ground")) continue;
                if (b.size.magnitude < 1.6f) continue;
                if (b.center.z > -2.0f) continue; // foreground only
                if (r.sharedMaterial == null) continue;
                if (!cache.TryGetValue(r.sharedMaterial, out var clone))
                {
                    clone = new Material(r.sharedMaterial);
                    clone.name = "Iter8_Fade_" + r.sharedMaterial.name;
                    clone.SetFloat("_Surface", 1f); // transparent
                    clone.SetFloat("_Blend", 0f);   // alpha blend
                    clone.SetFloat("_SrcBlend", 5f);  // SrcAlpha
                    clone.SetFloat("_DstBlend", 10f); // OneMinusSrcAlpha
                    clone.SetFloat("_ZWrite", 0f);
                    clone.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    clone.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    clone.renderQueue = 3000;
                    string p = $"Assets/Materials/{clone.name}.mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(p) != null)
                        AssetDatabase.DeleteAsset(p);
                    AssetDatabase.CreateAsset(clone, p);
                    cache[r.sharedMaterial] = clone;
                }
                r.sharedMaterial = clone;
                n++;
            }
            return n;
        }

        // Kids side-by-side in profile facing +X (direction of travel),
        // close enough to read as a pair, lit side from camera.
        private static void StageSpawn()
        {
            var tink = GameObject.Find("Tinkerer");
            var arch = GameObject.Find("Archer");
            if (tink == null || arch == null)
            {
                Debug.Log("[Iter8] spawn staging: kids not found");
                return;
            }
            Vector3 sp = tink.transform.position;
            Debug.Log($"[Iter8] spawn before tink={sp} arch={arch.transform.position}");
            tink.transform.position = new Vector3(sp.x, sp.y, 0.55f);
            tink.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            arch.transform.position = new Vector3(sp.x - 0.62f,
                arch.transform.position.y, 0.95f);
            arch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Debug.Log($"[Iter8] spawn staged tink={tink.transform.position} arch={arch.transform.position}");
        }

        private static void Room1Foreground()
        {
            AddLight("Iter8_Room1ForeWarm", new Vector3(-1f, 2.2f, -5.2f),
                new Color(1f, 0.70f, 0.44f), 34f, 17f);
            AddLight("Iter8_Room1ForeTeal", new Vector3(7f, 1.8f, -4.6f),
                new Color(0.52f, 0.78f, 0.82f), 20f, 15f);
            AddLight("Iter8_Room1SpawnKey", new Vector3(-3.4f, 1.7f, -2.6f),
                new Color(1f, 0.76f, 0.52f), 22f, 11f);
        }

        private static void AddLight(string name, Vector3 pos, Color col,
            float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject(name);
            lg.transform.position = pos;
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range;
        }

        private static void Shot(Camera cam, string dir, string file,
            Vector3 pos, Vector3 look)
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

        private static void CaptureRooms()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v8"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera"))
                    c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Shot(cam, dir, $"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.6f, 2.0f, -6.4f),
                    new Vector3(cx + 0.8f, 0.8f, 1.8f));
            }
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, "GameplayCam_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
            Shot(cam, dir, "GameplayCam_Room6.png",
                new Vector3(138f, 1.55f, -3.7f), new Vector3(140.5f, 0.65f, 0.5f));
            Shot(cam, dir, "GameplayCam_Mirror.png",
                new Vector3(197.5f, 1.5f, -3.7f), new Vector3(200.5f, 0.85f, 1.2f));
        }
    }
}
