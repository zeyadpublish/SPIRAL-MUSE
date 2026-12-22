using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Iter8d: transparent-clone materials still render magenta
    /// from outside-room cameras. Restore ALL original materials and
    /// delete clones; CameraOcclusionFade hides occluding slabs while
    /// they block the kids (no magenta, no sorting artifacts).
    /// Re-capture v8 snapshots.</summary>
    public static class SliceIter8d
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
                int restored = 0, missing = 0;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null || !m.name.StartsWith("Iter8_Fade_"))
                            continue;
                        string origName = m.name.Substring("Iter8_Fade_".Length);
                        Material orig = null;
                        foreach (var guid in AssetDatabase.FindAssets(origName + " t:Material"))
                        {
                            var p = AssetDatabase.GUIDToAssetPath(guid);
                            var cand = AssetDatabase.LoadAssetAtPath<Material>(p);
                            if (cand != null && cand.name == origName &&
                                !p.Contains("Iter8_Fade_")) { orig = cand; break; }
                        }
                        if (orig != null) { mats[i] = orig; changed = true; restored++; }
                        else { missing++; Debug.Log($"[Iter8d] {act} MISSING orig {origName} on {r.gameObject.name}"); }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
                Debug.Log($"[Iter8d] {act} restored={restored} missing={missing}");
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                if (act == "Ch1_Act1") CaptureRooms();
            }
            foreach (var guid in AssetDatabase.FindAssets("Iter8_Fade_ t:Material"))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter8d] ALL DONE");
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
