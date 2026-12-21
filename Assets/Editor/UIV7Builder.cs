using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>UI v7 main menu forest (Zeyad ref + human touch):
    /// foggy asymmetric dead forest, spiral house far glowing,
    /// Reflection boss fog-shadow above roof, tiny child, menu left
    /// thin type + spiral selector. Imperfect hand-placed props,
    /// uneven fog, grain/vignette, varied chalk handprints.</summary>
    public static class UIV7Builder
    {
        [MenuItem("SPIRAL/UI V7 Forest Menu")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go == null || go.transform.parent != null) continue;
                if (go.name == "MainForest")
                    Object.DestroyImmediate(go);
            }
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            var corridor = GameObject.Find("Corridor X2");
            if (corridor != null) corridor.SetActive(false);

            var bark = Mat("UI7_BarkDark",
                "Assets/Textures/Quality/fabric_albedo.png",
                new Color(0.16f, 0.20f, 0.20f));
            var ground = Mat("UI7_ForestGround",
                "Assets/Textures/Quality/stone_albedo.png",
                new Color(0.11f, 0.15f, 0.14f));
            ground.SetFloat("_Smoothness", 0.45f);
            var dark = Mat("UI6_BossDark", null,
                new Color(0.030f, 0.045f, 0.055f));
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

            var root = new GameObject("MainForest");
            // uneven ground tiles, hand-placed jitter
            var rng = new System.Random(7);
            for (int ix = -4; ix <= 4; ix++)
            for (int iz = 0; iz < 8; iz++)
            {
                float jx = (float)(rng.NextDouble() - 0.5) * 0.22f;
                float jz = (float)(rng.NextDouble() - 0.5) * 0.22f;
                var t = Place(root.transform,
                    "Assets/Models/Itch/Ch1/PSX_Floor_Tiles.fbx",
                    $"ForestTile{ix}_{iz}",
                    new Vector3(ix * 2.15f + jx, -0.04f,
                        -1.4f + iz * 2.15f + jz),
                    rng.Next(0, 4) * 90f + rng.Next(-4, 5), 0.12f,
                    ground);
                if (t != null)
                {
                    var b = Bounds(t); var s = t.transform.localScale;
                    t.transform.localScale = new Vector3(
                        s.x * 2.25f / Mathf.Max(b.size.x, 0.01f), s.y,
                        s.z * 2.25f / Mathf.Max(b.size.z, 0.01f));
                    Recenter(t, new Vector3(ix * 2.15f + jx, -0.04f,
                        -1.4f + iz * 2.15f + jz));
                }
            }
            // asymmetric dead forest, foreground framing
            var trees = new[]
            {
                (-3.4f, 0.4f, 6.2f, 20f), (-2.7f, 2.6f, 5.4f, 130f),
                (-4.3f, 4.8f, 6.6f, 75f), (-2.2f, 6.4f, 5.0f, 210f),
                (-3.8f, 9.2f, 6.0f, 310f), (3.5f, 0.2f, 6.4f, 160f),
                (2.8f, 3.1f, 5.2f, 40f), (4.4f, 5.6f, 6.8f, 260f),
                (2.4f, 7.8f, 4.9f, 95f), (3.9f, 10.4f, 6.1f, 190f),
                (-1.6f, 11.5f, 5.6f, 15f), (2.0f, 12.6f, 5.9f, 230f),
            };
            foreach (var (tx, tz, th, tr) in trees)
                Place(root.transform,
                    "Assets/Models/Itch/Ch1/KK_tree_dead_large.fbx",
                    "ForestTree", new Vector3(tx, 0f, tz), tr, th, bark);
            // spiral house far, glowing, slightly off-center/tilted
            SpiralTowerKitbash(root.transform,
                new Vector3(0.85f, 0f, 15.5f), 6.6f, spiralMat);
            LightAt(root.transform, "HouseGlow",
                new Vector3(0.85f, 2.2f, 12.8f),
                new Color(1f, 0.62f, 0.28f), 42f, 14f);
            // Reflection boss fog-shadow above roof
            var fBoss = Place(root.transform,
                "Assets/Models/Mixamo/MIXAMO_Mutant.fbx",
                "ForestBoss", new Vector3(1.15f, 0f, 19f),
                184f, 9.5f, dark);
            if (fBoss != null)
                foreach (var tr in fBoss.GetComponentsInChildren<Transform>(true))
                {
                    string tn = tr.name.ToLowerInvariant();
                    if (tn.Contains("leftarm") && !tn.Contains("fore"))
                        tr.localRotation *= Quaternion.Euler(0f, 0f, 58f);
                    if (tn.Contains("rightarm") && !tn.Contains("fore"))
                        tr.localRotation *= Quaternion.Euler(0f, 0f, -58f);
                }
            Place(root.transform, "Assets/Models/HQ/HQ_Mirror.fbx",
                "ForestBossFace", new Vector3(0.95f, 6.6f, 17.9f),
                180f, 2.3f, null);
            foreach (float ex in new[] { 0.62f, 1.28f })
                Place(root.transform,
                    "Assets/Models/Itch/Ch1/KK_skull_candle.fbx",
                    "ForestBossEye", new Vector3(ex, 7.55f, 17.5f),
                    180f, 0.22f, amber);
            LightAt(root.transform, "ForestEyeGlow",
                new Vector3(0.95f, 7.6f, 16.8f),
                new Color(1f, 0.66f, 0.30f), 16f, 8f);
            // tiny child at forest entrance, imperfect handprints
            Place(root.transform,
                "Assets/Models/Core/CORE_Char_Archer.fbx", "ForestChild",
                new Vector3(0.12f, 0f, 5.4f), -6f, 0.75f, null);

            // menu left, thin type, order preserved
            if (ctrl != null)
            {
                ctrl.mainBackdrop = root;
                var items = new[] { ctrl.continueButton,
                    ctrl.newGameButton, ctrl.soloButton,
                    ctrl.coopButton, ctrl.settingsButton,
                    ctrl.quitButton };
                var rts = new RectTransform[items.Length];
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i] == null) continue;
                    var rt = items[i].GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(
                        -690f + (i % 2) * 7f, 128f - i * 72f);
                    rt.sizeDelta = new Vector2(420f, 56f);
                    rts[i] = rt;
                    var label = items[i].GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        label.alignment = TextAnchor.MiddleLeft;
                        label.fontSize = 27;
                        label.rectTransform.anchoredPosition =
                            new Vector2(28f, 0f);
                        label.rectTransform.sizeDelta =
                            new Vector2(390f, 50f);
                    }
                }
                // spiral selector glyph
                var panel = ctrl.mainPanel.transform;
                var old = panel.Find("SpiralSelector");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var selGo = new GameObject("SpiralSelector",
                    typeof(RectTransform), typeof(RawImage));
                selGo.transform.SetParent(panel, false);
                var srt = selGo.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(-905f, 128f);
                srt.sizeDelta = new Vector2(52f, 52f);
                var raw = selGo.GetComponent<RawImage>();
                raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Textures/UI/SpiralGlyph.png");
                raw.color = new Color(1f, 0.78f, 0.45f, 0.95f);
                raw.raycastTarget = false;
                var selFx = selGo.AddComponent<MenuSelectorFX>();
                selFx.glyph = srt; selFx.items = rts;
                // title top center, larger tracked
                if (ctrl.titleGroup != null)
                    foreach (var t in ctrl.titleGroup
                                 .GetComponentsInChildren<Text>(true))
                        if (t.gameObject.name == "Title")
                        {
                            t.fontSize = 92;
                            t.rectTransform.anchoredPosition =
                                new Vector2(60f, 418f);
                        }
                EditorUtility.SetDirty(ctrl);
            }
            // film grain / uneven fog overlay (existing fog layers
            // stay; boost one, mute the other)
            var fogA = GameObject.Find("FogA");
            if (fogA != null)
            {
                var ri = fogA.GetComponent<RawImage>();
                if (ri != null) ri.color =
                    new Color(0.34f, 0.52f, 0.52f, 0.075f);
            }
            RenderSettings.fogColor = new Color(0.012f, 0.050f, 0.058f);
            RenderSettings.fogDensity = 0.040f;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,
                "Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[UI7] forest menu built trees=12");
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
