using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter11c: Act2 R2 cream arch (lambert9 pCylinder cluster)
    /// clone-toned stone; Act4 small floor shards thinned by bounds,
    /// south CaseBack dark slabs stone-toned; re-snapshot Act2+Act4.</summary>
    public static class SliceIter11d
    {
        public static void Run()
        {
            DoAct("Ch1_Act4", 64f, CaseBackOff);
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter11d] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void DoAct(string act, float sp, System.Action fn)
        {
            string path = $"Assets/Scenes/{act}.unity";
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            fn();
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, path);
            CaptureRooms(act, sp);
            Debug.Log($"[Iter11d] {act} DONE");
        }

        private static Material StoneClone(Material src)
        {
            var c = new Material(src);
            c.name = src.name + "_Iter11Stone";
            if (c.HasProperty("_BaseColor"))
                c.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.31f));
            if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", 0.12f);
            if (c.HasProperty("_EmissionColor")) c.SetColor("_EmissionColor", Color.black);
            return c;
        }

        private static void ToneArchCluster()
        {
            int n = 0;
            var cache = new Dictionary<Material, Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x < 20f || b.center.x > 42f) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!mats[i].name.StartsWith("lambert")) continue;
                    if (!cache.TryGetValue(mats[i], out var clone))
                    { clone = StoneClone(mats[i]); cache[mats[i]] = clone; }
                    mats[i] = clone; changed = true; n++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            Debug.Log($"[Iter11d] Act2 arch cluster slots toned {n}");
        }

        private static void Act4DebrisAndCases()
        {
            int thinned = 0, i = 0, cases = 0;
            var cache = new Dictionary<Material, Material>();
            var sample = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                string nm = r.gameObject.name;
                if (nm == "CaseBack" && b.center.z < -1.8f)
                {
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                    {
                        if (mats[k] == null) continue;
                        if (!cache.TryGetValue(mats[k], out var clone))
                        { clone = StoneClone(mats[k]); cache[mats[k]] = clone; }
                        mats[k] = clone;
                    }
                    r.sharedMaterials = mats; cases++;
                    continue;
                }
                bool gameplay = nm.Contains("Lever") || nm.Contains("Key") ||
                    nm.Contains("Secret") || nm.Contains("Handprint") ||
                    nm.Contains("Candle") || nm.Contains("Lantern") ||
                    nm.Contains("Mirror") || nm.Contains("Case") ||
                    nm.Contains("Iter10") || nm.Contains("Chalk");
                if (gameplay) continue;
                if (b.size.x < 0.42f && b.size.z < 0.42f && b.size.y < 0.22f &&
                    b.center.y < 0.22f && b.center.z > -3.6f && b.center.z < 3.6f)
                {
                    if (sample.Count < 15) sample.Add(nm);
                    if ((i++ % 3) != 0) { r.enabled = false; thinned++; }
                }
            }
            Debug.Log($"[Iter11d] Act4 thinned shards {thinned} sample={string.Join(",", sample)} casebacks toned {cases}");
        }

        private static void CaseBackOff()
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.name == "CaseBack" && r.bounds.center.z < -1.8f && r.enabled)
                { r.enabled = false; n++; }
            }
            Debug.Log($"[Iter11d] Act4 south CaseBack disabled {n}");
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
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            string tag = act.Replace("Ch1_", "");
            Shot(cam, dir, "_warmup.png", new Vector3(-2.6f, 2f, -6.4f), new Vector3(0.8f, 0.8f, 1.8f));
            Shot(cam, dir, "_warmup.png", new Vector3(-2.6f, 2f, -6.4f), new Vector3(0.8f, 0.8f, 1.8f));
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
