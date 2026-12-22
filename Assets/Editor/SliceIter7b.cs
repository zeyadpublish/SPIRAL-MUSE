using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter7b repair: 7 frame pass over-matched Room8 parent
    /// (walls/arches/chalk got frame material) - restore stone/bone.
    /// Ornate mirror frame pieces (small, near mirror) get aged silver.
    /// Green/yellow books at mirror base disabled. Re-snapshot Room8.</summary>
    public static class SliceIter7b
    {
        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene(
                "Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var stone = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Slice/Slice_StoneDark.mat");
            var bone = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Slice/Slice_Bone.mat");
            var frame = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Iter7_MirrorFrame.mat");
            var mirrorC = new Vector3(202.8f, 1.36f, 3.33f);
            int restored = 0, framed = 0, booksOff = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                var b = r.bounds;
                float dMirror = Vector3.Distance(b.center, mirrorC);
                // Books/small saturated props at mirror base.
                if (b.center.x > 200.5f && b.center.x < 204.5f &&
                    b.center.y < 0.45f && b.size.magnitude < 0.7f &&
                    b.center.z > 1.5f &&
                    !n.ToLowerInvariant().Contains("candle"))
                {
                    Debug.Log($"[Iter7b] mirror-base prop OFF {n} c={b.center} s={b.size}");
                    r.enabled = false; booksOff++; continue;
                }
                // Ornate frame pieces: small renderers hugging mirror oval.
                if (dMirror < 1.6f && b.size.magnitude < 1.1f &&
                    b.center.z > 2.8f && r.sharedMaterial != null &&
                    r.sharedMaterial.name != "Iter7_MirrorSilver")
                {
                    r.sharedMaterial = frame; framed++; continue;
                }
                // Restore over-matched room geometry.
                if (r.sharedMaterial != null &&
                    r.sharedMaterial.name == "Iter7_MirrorFrame" &&
                    !n.StartsWith("defaultMaterial"))
                {
                    r.sharedMaterial =
                        n.Contains("Chalk") ? bone : stone;
                    restored++;
                    Debug.Log($"[Iter7b] restored {n} c={b.center}");
                }
            }
            Debug.Log($"[Iter7b] restored={restored} framed={framed} booksOff={booksOff}");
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
            Shot(cam, dir, "Slice_Room8.png",
                new Vector3(193.4f, 2.0f, -6.4f),
                new Vector3(196.8f, 0.8f, 1.8f));
            Shot(cam, dir, "GameplayCam_Mirror.png",
                new Vector3(197.5f, 1.5f, -3.7f),
                new Vector3(200.5f, 0.85f, 1.2f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter7b] ALL DONE");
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
