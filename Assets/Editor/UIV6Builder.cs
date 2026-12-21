using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI v6 — Zeyad Spiral Plain ref supersedes doorways:
    /// cracked stone plain, colossal glowing spiral tower, Reflection
    /// boss looming in fog (cracked mirror oval face, glowing eyes,
    /// long arms), tiny child + chalk handprint trail, six gothic
    /// shrine markers draped, first lit amber + spiral glyph.
    /// Boss head/eyes track selection (ChapterSelectFX).</summary>
    public static class UIV6Builder
    {
        [MenuItem("SPIRAL/UI V6 Spiral Plain")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go == null || go.transform.parent != null) continue;
                if (go.name == "ChapterDoorways" ||
                    go.name == "ChapterPlain")
                    Object.DestroyImmediate(go);
            }
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            var corridor = GameObject.Find("Corridor X2");
            if (ctrl != null && corridor != null)
                ctrl.mainBackdrop = corridor;

            var stone = Mat("UI6_PlainStone",
                "Assets/Textures/Quality/stone_albedo.png",
                new Color(0.13f, 0.17f, 0.18f));
            stone.SetFloat("_Smoothness", 0.55f);
            var dark = Mat("UI6_BossDark", null,
                new Color(0.030f, 0.045f, 0.055f));
            var drape = Mat("UI5_Drape",
                "Assets/Textures/Quality/fabric_albedo.png",
                new Color(0.42f, 0.38f, 0.32f));
            var amber = Mat("UI6_AmberGlow", null,
                new Color(0.55f, 0.32f, 0.12f));
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor",
                new Color(1.8f, 0.95f, 0.35f));
            var spiralMat = Mat("UI6_SpiralTower",
                "Assets/Textures/Quality/stone_albedo.png",
                new Color(0.48f, 0.42f, 0.36f));
            spiralMat.EnableKeyword("_EMISSION");
            spiralMat.SetColor("_EmissionColor",
                new Color(0.55f, 0.28f, 0.08f));
            var chalk = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Ch1/Chalk_Handprint.mat");
            var archDark = Mat("UI5_ArchDark",
                "Assets/Textures/Ch1/halloweenbits_texture.png",
                new Color(0.34f, 0.36f, 0.38f));

            var root = new GameObject("ChapterPlain");

            // cracked stone plain: floor tile grid
            for (int ix = -4; ix <= 4; ix++)
            for (int iz = 0; iz < 9; iz++)
            {
                var t = Place(root.transform,
                    "Assets/Models/Itch/Ch1/PSX_Floor_Tiles.fbx",
                    $"PlainTile{ix}_{iz}",
                    new Vector3(ix * 2.1f, -0.02f, -1.2f + iz * 2.1f),
                    (ix + iz) % 2 * 90f, 0.12f, stone);
                if (t != null)
                {
                    var b = Bounds(t);
                    var s = t.transform.localScale;
                    t.transform.localScale = new Vector3(
                        s.x * 2.15f / Mathf.Max(b.size.x, 0.01f), s.y,
                        s.z * 2.15f / Mathf.Max(b.size.z, 0.01f));
                    Recenter(t, new Vector3(ix * 2.1f, -0.02f,
                        -1.2f + iz * 2.1f));
                }
            }

            // colossal glowing spiral tower, center background
            SpiralTowerKitbash(root.transform,
                new Vector3(0.55f, 0f, 11f), 4.6f, spiralMat);
            var towerGlow = LightAt(root.transform, "TowerGlow",
                new Vector3(0.55f, 1.6f, 8.8f),
                new Color(1f, 0.62f, 0.28f), 30f, 11f);

            // Reflection boss looming behind spiral
            var boss = Place(root.transform,
                "Assets/Models/Mixamo/MIXAMO_Mutant.fbx",
                "ReflectionBoss", new Vector3(0.05f, -0.4f, 15.5f),
                186f, 6.8f, dark);
            if (boss != null)
                foreach (var tr in boss.GetComponentsInChildren<Transform>(true))
                {
                    string tn = tr.name.ToLowerInvariant();
                    if (tn.Contains("leftarm") && !tn.Contains("fore"))
                        tr.localRotation *= Quaternion.Euler(0f, 0f, 58f);
                    if (tn.Contains("rightarm") && !tn.Contains("fore"))
                        tr.localRotation *= Quaternion.Euler(0f, 0f, -58f);
                    if (tn.Contains("spine") && tn.Contains("2"))
                        tr.localRotation *= Quaternion.Euler(14f, 0f, 0f);
                }
            // cracked mirror oval face + glowing eyes (head group)
            var head = new GameObject("BossHead");
            head.transform.SetParent(root.transform, false);
            head.transform.position = new Vector3(-0.2f, 4.7f, 12.7f);
            var face = Place(head.transform,
                "Assets/Models/HQ/HQ_Mirror.fbx", "BossMirrorFace",
                new Vector3(-0.2f, 3.95f, 12.7f), 180f, 1.45f, null);
            foreach (float ex in new[] { -0.38f, 0.08f })
            {
                var eye = Place(head.transform,
                    "Assets/Models/Itch/Ch1/KK_skull_candle.fbx",
                    "BossEye", new Vector3(ex - 0.05f, 4.55f, 12.35f),
                    180f, 0.16f, amber);
            }
            var eyeGlow = LightAt(head.transform, "BossEyeGlow",
                new Vector3(-0.2f, 4.6f, 11.9f),
                new Color(1f, 0.66f, 0.30f), 12f, 6f);
            // gaze spotlight from boss head to markers
            var gazeGo = new GameObject("BossGaze");
            gazeGo.transform.SetParent(root.transform, false);
            gazeGo.transform.position = new Vector3(-0.2f, 4.6f, 12.5f);
            var gaze = gazeGo.AddComponent<Light>();
            gaze.type = LightType.Spot;
            gaze.color = new Color(1f, 0.72f, 0.40f);
            gaze.intensity = 60f; gaze.range = 16f;
            gaze.spotAngle = 22f;

            // tiny child far center + chalk handprint trail
            Place(root.transform,
                "Assets/Models/Core/CORE_Char_Archer.fbx", "TinyChild",
                new Vector3(0.1f, 0f, 4.6f), 0f, 0.75f, null);

            // six gothic shrine markers, foreground row
            var fx = root.AddComponent<ChapterSelectFX>();
            fx.markers = new Transform[6];
            fx.markerLights = new Light[6];
            fx.bossHead = head.transform;
            fx.gazeSpot = gaze;
            for (int i = 0; i < 6; i++)
            {
                float x = -2.92f + i * 1.17f + (i % 2 == 0 ? 0.03f : -0.04f);
                var shrine = Place(root.transform,
                    "Assets/Models/Itch/Ch1/KK_arch.fbx",
                    $"ShrineMarker{i + 1}", new Vector3(x, 0f, 2.35f + (i % 3) * 0.07f),
                    (i - 2) * 3f, 0.98f + (i % 2) * 0.07f, archDark);
                // draped cloth in shrine opening (locked look)
                Place(root.transform,
                    "Assets/Models/Itch/Ch1/PSX_Door_01.fbx",
                    $"ShrineDrape{i + 1}", new Vector3(x, 0.05f, 2.16f),
                    0f, 0.62f, i == 0 ? amber : drape);
                fx.markers[i] = shrine != null ? shrine.transform : null;
                fx.markerLights[i] = LightAt(root.transform,
                    $"MarkerGlow{i + 1}", new Vector3(x, 0.7f, 1.6f),
                    new Color(1f, 0.66f, 0.32f),
                    i == 0 ? 9f : 0f, 3.2f);
                if (ctrl != null && i < ctrl.chapterButtons.Length &&
                    ctrl.chapterButtons[i] != null)
                {
                    var mfx = ctrl.chapterButtons[i]
                        .GetComponent<MarkerSelectFX>() ??
                        ctrl.chapterButtons[i].gameObject
                            .AddComponent<MarkerSelectFX>();
                    mfx.index = i;
                    // labels above markers, ref layout
                    float sx = -800f + i * 320f;
                    var brt = ctrl.chapterButtons[i]
                        .GetComponent<RectTransform>();
                    brt.anchoredPosition = new Vector2(sx, -250f);
                    brt.sizeDelta = new Vector2(310f, 520f);
                    var label = ctrl.chapterLabels[i];
                    if (label != null)
                    {
                        label.fontSize = 23;
                        label.rectTransform.sizeDelta =
                            new Vector2(308f, 110f);
                        label.rectTransform.anchoredPosition =
                            new Vector2(0f, 320f);
                    }
                }
            }
            // amber spiral selector glyph beside first marker
            var glyph = Place(root.transform,
                "Assets/Models/Itch/Ch1/KK_candle_triple.fbx",
                "SpiralGlyph", new Vector3(-2.38f, 0.32f, 2.1f),
                0f, 0.55f, amber);
            fx.glyph = glyph != null ? glyph.transform : null;
            LightAt(root.transform, "GlyphGlow",
                new Vector3(-2.38f, 0.7f, 1.7f),
                new Color(1f, 0.70f, 0.35f), 7f, 3f);

            // title top center (keep v5), deep teal fog
            RenderSettings.fogColor = new Color(0.010f, 0.045f, 0.055f);
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.ambientLight = new Color(0.020f, 0.050f, 0.060f);

            if (ctrl != null)
            {
                ctrl.chapterBackdrop = root;
                EditorUtility.SetDirty(ctrl);
            }
            root.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,
                "Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[UI6] spiral plain built markers=6 boss+tower");
        }


        private static void SpiralTowerKitbash(Transform parent,
            Vector3 pos, float height, Material mat)
        {
            int levels = 7;
            for (int i = 0; i < levels; i++)
            {
                float t = i / (float)(levels - 1);
                float lh = height / levels * 1.55f;
                Place(parent, "Assets/Models/Itch/Ch1/KK_arch.fbx",
                    "SpiralTowerLevel",
                    pos + new Vector3(Mathf.Sin(i * 1.7f) * 0.10f,
                        i * height / levels, Mathf.Cos(i * 1.3f) * 0.08f),
                    i * 27f + 6f, lh * (1f - t * 0.45f), mat);
            }
            Place(parent, "Assets/Models/Itch/Ch1/KK_pillar.fbx",
                "SpiralTowerCore", pos, 11f, height, mat);
            Place(parent, "Assets/Models/Itch/Ch1/KK_candle_triple.fbx",
                "SpiralTowerLight", pos + new Vector3(0f, height * 0.35f, -0.7f),
                0f, 0.5f, mat);
        }

        private static Light LightAt(Transform parent, string name,
            Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var li = go.AddComponent<Light>();
            li.type = LightType.Point; li.color = color;
            li.intensity = intensity; li.range = range;
            return li;
        }

        private static Material Mat(string name, string tex, Color tint)
        {
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(
                    "Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (tex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
                if (t != null) m.SetTexture("_BaseMap", t);
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.22f);
            m.SetFloat("_Surface", 0f); m.SetInt("_ZWrite", 1);
            m.renderQueue = -1;
            var mc = m.GetColor("_BaseColor"); mc.a = 1f;
            m.SetColor("_BaseColor", mc);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        private static void Recenter(GameObject go, Vector3 pos)
        {
            var b = Bounds(go);
            go.transform.position += new Vector3(
                pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }

        private static GameObject Place(Transform parent, string path,
            string name, Vector3 pos, float rotY, float height,
            Material mat)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            { Debug.LogError("[UI6] missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var b = Bounds(go);
            if (b.size.y > 0.01f)
                go.transform.localScale *= height / b.size.y;
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int mi = 0; mi < mats.Length; mi++) mats[mi] = mat;
                    r.sharedMaterials = mats;
                }
            Recenter(go, pos);
            return go;
        }
    }
}
