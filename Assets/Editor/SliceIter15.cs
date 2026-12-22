using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Spiral.Editor
{
    /// <summary>Iter15: Ch3 Act4 frame-gate fix — lighting lift (means
    /// 22-29 too dark), chalk handprint T-glow shrink/dim, clean floors,
    /// ferris tone, boss staging closer, saturated tone, capture +
    /// chapter audit Acts1-4.</summary>
    public static class SliceIter15
    {
        private const string Path4 = "Assets/Scenes/Ch3_Act4.unity";

        public static void Run()
        {
            var sc = EditorSceneManager.OpenScene(Path4, OpenSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.42f, 0.42f);
            RenderSettings.fogColor = new Color(0.13f, 0.07f, 0.09f);
            RenderSettings.fogDensity = 0.006f;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.color = new Color(0.90f, 0.74f, 0.66f); l.intensity = 1.15f; }

            for (int i = 0; i < 8; i++)
            {
                float cx = i * 56f;
                AddLight($"Iter15_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f), new Color(1f, 0.62f, 0.38f), 30f, 19f);
                AddLight($"Iter15_R{i + 1}Accent", new Vector3(cx + 8f, 1.9f, 2.8f), new Color(0.80f, 0.34f, 0.40f), 11f, 16f);
                AddLight($"Iter15_R{i + 1}FG", new Vector3(cx + 2f, 1.6f, -3.4f), new Color(1f, 0.80f, 0.58f), 18f, 15f);
            }

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter14_Floor_Ch3_Act3.mat");
            int floors = 0, hands = 0, toned = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                if (n.Contains("Floor") && floorMat != null) { r.sharedMaterial = floorMat; floors++; }
                if (n.Contains("ChalkHandprint"))
                {
                    r.transform.localScale *= 0.42f;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null)
                        {
                            var c = new Material(mats[i]);
                            c.SetColor("_BaseColor", new Color(0.55f, 0.53f, 0.48f, 0.55f));
                            mats[i] = c;
                        }
                    r.sharedMaterials = mats; hands++;
                }
                if (n.Contains("Ferris") || n.Contains("BossFerris"))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && mats[i].HasProperty("_BaseColor"))
                        {
                            var c = new Material(mats[i]);
                            c.SetColor("_BaseColor", new Color(0.30f, 0.24f, 0.26f));
                            mats[i] = c;
                        }
                    r.sharedMaterials = mats;
                }
                var sm = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < sm.Length; i++)
                {
                    var m = sm[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    Color c = m.GetColor("_BaseColor");
                    Color.RGBToHSV(c, out float h, out float sat, out float v);
                    if (sat > 0.55f && v > 0.35f)
                    {
                        var clone = new Material(m);
                        clone.SetColor("_BaseColor", Color.HSVToRGB(h, sat * 0.42f, v * 0.76f));
                        sm[i] = clone; changed = true; toned++;
                    }
                }
                if (changed) r.sharedMaterials = sm;
            }

            // Boss staging closer to capture/gameplay lane.
            var boss = GameObject.Find("Ringmaster_Boss");
            if (boss != null) boss.transform.position = new Vector3(6 * 56f + 7f, 0f, 2.4f);
            var dummy = GameObject.Find("Dummy_Boss");
            if (dummy != null) dummy.transform.position = new Vector3(6 * 56f + 3f, 0.9f, 3.0f);

            foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (go.name.StartsWith("Ringmaster"))
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] != null)
                            {
                                var c = new Material(mats[i]);
                                c.SetColor("_BaseColor", i % 2 == 0
                                    ? new Color(0.32f, 0.10f, 0.14f)
                                    : new Color(0.16f, 0.13f, 0.16f));
                                mats[i] = c;
                            }
                        r.sharedMaterials = mats;
                    }

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, Path4);
            Debug.Log($"[Iter15] floors={floors} hands={hands} toned={toned}");

            Ch3Act4Builder.CaptureRooms();

            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act1.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act2.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene("Assets/Scenes/Ch3_Act3.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(Path4, OpenSceneMode.Additive);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets_Raw/Core/_previews/ch3_cumulative_audit.txt")), report.ToTable());
            Debug.Log("[Iter15] CHAPTER AUDIT\n" + report.ToTable());
        }

        private static void AddLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = pos;
            var li = go.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range; li.shadows = LightShadows.None;
        }
    }
}
