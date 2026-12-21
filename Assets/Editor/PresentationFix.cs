using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Camera/Lighting/Collider presentation fix (Zeyad: dark,
    /// top-down, HQ out of frame, statue concave collider gap).
    /// Lower closer diorama camera, stronger warm practicals + rim,
    /// exposure up, HQ props pulled into frame, invisible box backstop
    /// colliders around every HQSwap root.</summary>
    public static class PresentationFix
    {
        private static readonly string[] Scenes =
        {
            "Testbed","Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4",
            "Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4",
            "Ch3_Act1","Ch3_Act2","MainMenu"
        };

        public static void Run()
        {
            // Exposure: lift mood profile post-exposure.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(
                "Assets/Settings/SpiralMoodProfile.asset");
            if (profile != null && profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca.postExposure.overrideState = true;
                ca.postExposure.value = 0.85f;
                ca.contrast.overrideState = true; ca.contrast.value = 8f;
                EditorUtility.SetDirty(profile);
                Debug.Log("[PresFix] exposure 0.85 contrast 8");
            }

            foreach (var sc in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(
                    $"Assets/Scenes/{sc}.unity", OpenSceneMode.Single);
                int cams = 0, lights = 0, hq = 0, backs = 0;

                foreach (var dio in Object.FindObjectsByType<SplineDioramaCamera>(
                             FindObjectsSortMode.None))
                {
                    dio.offsetDirection = new Vector3(0f, 0.34f, -1f);
                    dio.baseDistance = 6.4f;
                    dio.minDistance = 4.8f;
                    dio.maxDistance = 10f;
                    dio.lookHeight = 0.55f;
                    dio.interiorMaxAbsZ = 4.4f;
                    dio.interiorMaxY = 2.6f;
                    var cam = dio.GetComponent<Camera>();
                    if (cam != null) cam.fieldOfView = 40f;
                    EditorUtility.SetDirty(dio); cams++;
                }

                foreach (var li in Object.FindObjectsByType<Light>(
                             FindObjectsSortMode.None))
                {
                    if (li.type == LightType.Point || li.type == LightType.Spot)
                    {
                        // Warm practicals stronger; cap to avoid blowout.
                        if (li.intensity < 20f) li.intensity = Mathf.Min(li.intensity * 1.9f + 2f, 42f);
                        li.range = Mathf.Min(li.range * 1.3f, 14f);
                        if (li.color.r >= li.color.b)
                            li.color = new Color(1f, 0.74f, 0.46f);
                        EditorUtility.SetDirty(li); lights++;
                    }
                    else if (li.type == LightType.Directional)
                    {
                        li.intensity = Mathf.Max(li.intensity, 0.55f);
                        li.color = new Color(0.75f, 0.85f, 1f); // cool rim/moon
                        EditorUtility.SetDirty(li); lights++;
                    }
                }

                // Ambient/fog: readable, not washed.
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.42f);
                RenderSettings.ambientIntensity = 1.15f;
                if (RenderSettings.fog)
                    RenderSettings.fogDensity = Mathf.Min(
                        RenderSettings.fogDensity, 0.016f);

                // HQ props into frame + box backstops.
                foreach (var go in Object.FindObjectsByType<GameObject>(
                             FindObjectsSortMode.None))
                {
                    if (go == null || go.transform.parent != null ||
                        !go.name.StartsWith("HQSwap_")) continue;
                    hq++;
                    var p = go.transform.position;
                    bool backdrop = go.name.Contains("Ferris") ||
                                    go.name.Contains("Lighthouse");
                    if (backdrop)
                    {
                        if (p.z > 6.5f) p.z = 6.5f; // visible backdrop
                    }
                    else if (p.z > 2.15f) p.z = 2.15f; // north props in frame
                    go.transform.position = p;

                    // Rim/practical: strengthen HQ light, add cool rim.
                    var hl = go.transform.Find("HQLight");
                    if (hl != null)
                    {
                        hl.position = p + new Vector3(0f, 2.0f, -1.4f);
                        var li = hl.GetComponent<Light>();
                        if (li != null)
                        {
                            li.intensity = 30f; li.range = 9f;
                            li.color = new Color(1f, 0.72f, 0.42f);
                        }
                    }
                    if (go.transform.Find("HQRim") == null)
                    {
                        var rim = new GameObject("HQRim");
                        rim.transform.SetParent(go.transform, false);
                        rim.transform.position = p + new Vector3(1.6f, 2.4f, 1.2f);
                        var rl = rim.AddComponent<Light>();
                        rl.type = LightType.Point;
                        rl.color = new Color(0.55f, 0.75f, 1f);
                        rl.intensity = 10f; rl.range = 6f;
                        rl.shadows = LightShadows.None;
                    }

                    // Invisible box backstop around lower body of HQ mesh:
                    // closes concave gaps (statue centre pass-through).
                    Physics.SyncTransforms();
                    var rends = go.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length == 0) continue;
                    var b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    var old = go.transform.Find("HQBackstop");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    var oldRoot = GameObject.Find("HQBackstop_" + go.name);
                    if (oldRoot != null) Object.DestroyImmediate(oldRoot);
                    Physics.SyncTransforms();
                    // Scene-root backstop: prefab-child colliders were
                    // ignored in Play Mode; root static box is reliable.
                    var back = new GameObject("HQBackstop_" + go.name);
                    float h = Mathf.Clamp(b.size.y * 0.9f, 1.5f, 3.2f);
                    back.transform.position = new Vector3(
                        b.center.x, b.min.y + h * 0.5f, b.center.z);
                    back.transform.rotation = Quaternion.identity;
                    var box = back.AddComponent<BoxCollider>();
                    // World-sized box despite parent scale: compensate.
                    box.size = new Vector3(
                        Mathf.Clamp(b.size.x * 0.85f, 0.4f, 4f), h,
                        Mathf.Clamp(b.size.z * 0.85f, 0.4f, 3f));
                    backs++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[PresFix] {sc} cams={cams} lights={lights} hq={hq} backstops={backs}");
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Assets_Raw/Core/_previews/presentation_fix_log.txt",
                "Presentation fix done " + System.DateTime.Now);
            Debug.Log("[PresFix] ALL DONE");
            EditorApplication.Exit(0);
        }
    }
}
