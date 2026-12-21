using System.Collections.Generic;
using System.IO;
using Spiral.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    public static class SliceIter2Fix
    {
        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static void FlipUpright(GameObject go, Vector3 floorCenter)
        {
            // FBX axis flip: rotate 180 about X around bounds center, then re-floor
            var b = BoundsOf(go);
            go.transform.RotateAround(b.center, Vector3.right, 180f);
            b = BoundsOf(go);
            go.transform.position += new Vector3(
                floorCenter.x - b.center.x, floorCenter.y - b.min.y, floorCenter.z - b.center.z);
            Debug.Log($"[Slice2Fix] flipped {go.name} size={BoundsOf(go).size} center={BoundsOf(go).center}");
        }

        private static void Snapshot(string rel, Vector3 pos, Vector3 look)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/slice_ch1_v2"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null) { camGo = new GameObject("Main Camera"); camGo.AddComponent<Camera>(); }
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.position = pos;
            camGo.transform.LookAt(look);
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, rel), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
        }

        public static void Run()
        {
            // --- Ch1: flip doll, diagnose+clear Room1 occluder, recapture all
            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var doll = GameObject.Find("Slice2_GiantDoll");
            if (doll != null) FlipUpright(doll, new Vector3(140f, 0, 3.0f));

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -16f && b.center.x < 16f && b.size.magnitude > 3.5f)
                    Debug.Log($"[Slice2Fix] Room1 big {r.gameObject.name} center={b.center} size={b.size}");
            }
            // Move any tall foreground (z<-1.8) occluder in Room1 lane to back wall
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.center.x > -14f && b.center.x < 14f && b.center.z < -1.8f &&
                    b.size.y > 1.6f && b.size.x > 2.5f)
                {
                    Debug.Log($"[Slice2Fix] occluder {r.gameObject.name} center={b.center} size={b.size} -> back");
                    r.transform.position += new Vector3(0, 0, 5.2f);
                }
            }
            // Extra Room1 practicals (it was 84% near-black)
            var room1 = GameObject.Find("Slice_Room1");
            if (room1 != null && GameObject.Find("Slice2_Room1Boost") == null)
            {
                var bg = new GameObject("Slice2_Room1Boost");
                bg.transform.SetParent(room1.transform);
                bg.transform.position = new Vector3(-2f, 3.4f, -1f);
                var bl = bg.AddComponent<Light>();
                bl.type = LightType.Point; bl.color = new Color(1f, 0.78f, 0.55f);
                bl.intensity = 34f; bl.range = 19f; bl.shadows = LightShadows.None;
                var bg2 = new GameObject("Slice2_Room1Boost2");
                bg2.transform.SetParent(room1.transform);
                bg2.transform.position = new Vector3(7f, 3f, 0.5f);
                var bl2 = bg2.AddComponent<Light>();
                bl2.type = LightType.Point; bl2.color = new Color(0.65f, 0.8f, 0.88f);
                bl2.intensity = 22f; bl2.range = 17f; bl2.shadows = LightShadows.None;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch1_Act1.unity");
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Snapshot($"Slice_Room{i + 1}.png",
                    new Vector3(cx - 2.2f, 2.15f, -3.85f),
                    new Vector3(cx + 0.8f, 0.85f, 1.8f));
            }

            // --- Opening prison: floor it, pull camera back
            EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var cell = GameObject.Find("Slice2_PrisonCell");
            Vector3 cellCenter = new Vector3(34.5f, 0, 6.9f);
            if (cell != null)
            {
                var b = BoundsOf(cell);
                cell.transform.position += new Vector3(0, -b.min.y, 0);
                cellCenter = BoundsOf(cell).center;
                Debug.Log($"[Slice2Fix] prison floored center={cellCenter} size={BoundsOf(cell).size}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Opening.unity");
            Snapshot("Slice2_Prison.png",
                cellCenter + new Vector3(-4.5f, 1.6f, -7.5f),
                cellCenter + new Vector3(0, -0.4f, 0));

            // --- Ch3 carousel: find real room6 x from markers, move+flip
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            float room6x = 140f;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.Contains("Room6") || t.name.Contains("Carousel"))
                    Debug.Log($"[Slice2Fix] Ch3 {t.name} pos={t.position}");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if ((t.name.Contains("Room6") || t.name.Contains("Carousel")) &&
                    t.name != "Slice2_Carousel" && Mathf.Abs(t.position.x) > 20f)
                { room6x = t.position.x; break; }
            var car = GameObject.Find("Slice2_Carousel");
            if (car != null) FlipUpright(car, new Vector3(room6x, 0, 3.2f));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Ch3_Act1.unity");
            Snapshot("Slice2_Carousel.png",
                new Vector3(room6x - 3.4f, 2.4f, -5.2f),
                new Vector3(room6x + 0.5f, 1.2f, 3.2f));
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice2Fix] ALL DONE room6x=" + room6x);
            EditorApplication.Exit(0);
        }
    }
}
