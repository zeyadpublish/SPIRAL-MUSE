using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter7c: green/yellow book at mirror base (log all small
    /// renderers there, disable saturated), mirror frame ALL material
    /// slots aged silver (white flowers were slot 1+).</summary>
    public static class SliceIter7d
    {
        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene(
                "Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var frame = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Iter7_MirrorFrame.mat");
            var mirrorC = new Vector3(202.8f, 1.36f, 3.33f);
            int off = 0, framed = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None))
            {
                var b = r.bounds;
                string n = r.gameObject.name;
                if (b.center.x > 199f && b.center.x < 205f &&
                    b.center.y < 0.7f && b.center.z > 0f &&
                    b.size.magnitude < 1.5f)
                {
                    string mats = "";
                    foreach (var m in r.sharedMaterials)
                        mats += (m ? m.name : "null") + ",";
                    Debug.Log($"[Iter7d] near-mirror {n} c={b.center} s={b.size} mats={mats} en={r.enabled}");
                }
                // Small prop at mirror base, not mirror frame pieces
                // (z~3.3, x~202.8) and not candles: disable.
                bool framePiece = Mathf.Abs(b.center.x - 202.8f) < 0.6f &&
                    b.center.z > 3.0f;
                if (n == "Dress_PSX_Candle_01" || n == "Dress_KK_candle_triple")
                {
                    var bone = AssetDatabase.LoadAssetAtPath<Material>(
                        "Assets/Materials/Slice/Slice_Bone.mat");
                    r.sharedMaterial = bone;
                    Debug.Log($"[Iter7d] candle wax {n}");
                    continue;
                }
                if (!framePiece && b.center.x > 200f && b.center.x < 204f &&
                    b.center.y < 0.5f && b.center.z > 1.0f &&
                    b.size.magnitude < 0.9f &&
                    !n.ToLowerInvariant().Contains("candle") &&
                    !n.ToLowerInvariant().Contains("floor"))
                {
                    Debug.Log($"[Iter7d] base prop OFF {n} c={b.center} s={b.size}");
                    r.enabled = false; off++; continue;
                }
                float d = Vector3.Distance(b.center, mirrorC);
                if (d < 1.7f && b.center.z > 2.8f &&
                    b.size.magnitude < 2.6f)
                {
                    var slots = r.sharedMaterials;
                    bool isGlass = false;
                    foreach (var m in slots)
                        if (m && m.name == "Iter7_MirrorSilver") isGlass = true;
                    if (!isGlass)
                    {
                        for (int i = 0; i < slots.Length; i++) slots[i] = frame;
                        r.sharedMaterials = slots; framed++;
                    }
                }
            }
            Debug.Log($"[Iter7d] off={off} framed={framed}");
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, "Assets/Scenes/Ch1_Act1.unity");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v7"));
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera"))
                    c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            Shot(cam, dir, "GameplayCam_Mirror.png",
                new Vector3(197.5f, 1.5f, -3.7f),
                new Vector3(200.5f, 0.85f, 1.2f));
            Shot(cam, dir, "Slice_Room8.png",
                new Vector3(193.4f, 2.0f, -6.4f),
                new Vector3(196.8f, 0.8f, 1.8f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter7d] ALL DONE");
            EditorApplication.Exit(0);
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
    }
}
