using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI v5 — Zeyad: add something for the choose section,
    /// not mirrors. Chapter select backdrop = six tall draped
    /// doorway arches in fog (KayKit arch + draped door slab),
    /// unlocked doorway warm light + chalk handprint, locked dark,
    /// HQ angel statues flanking. Menu brick wall darkened.</summary>
    public static class UIV5Builder
    {
        [MenuItem("SPIRAL/UI V5 Doorways")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go == null || go.transform.parent != null) continue;
                string n = go.name;
                if (n == "ChapterDoorways" ||
                    n.StartsWith("ChapterDoorway") ||
                    n.StartsWith("MenuAngel"))
                    Object.DestroyImmediate(go);
            }

            var archDark = Mat("UI5_ArchDark",
                "Assets/Textures/Ch1/halloweenbits_texture.png",
                new Color(0.34f, 0.36f, 0.38f));
            var drape = Mat("UI5_Drape",
                "Assets/Textures/Quality/fabric_albedo.png",
                new Color(0.42f, 0.38f, 0.32f));
            var drapeN = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/Quality/fabric_normal.png");
            if (drapeN != null) { drape.SetTexture("_BumpMap", drapeN);
                drape.EnableKeyword("_NORMALMAP"); }
            var glowDoor = Mat("UI5_GlowDoor", null,
                new Color(0.55f, 0.32f, 0.12f));
            glowDoor.EnableKeyword("_EMISSION");
            glowDoor.SetColor("_EmissionColor",
                new Color(1.6f, 0.85f, 0.32f));
            var darkVoid = Mat("UI5_DarkVoid", null,
                new Color(0.015f, 0.03f, 0.035f));
            var doorWarm = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Ch1/KayKit_Teal.mat");
            var chalk = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Ch1/Chalk_Handprint.mat");

            var root = new GameObject("ChapterDoorways");
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();

            for (int i = 0; i < 6; i++)
            {
                float x = -2.05f + i * 0.82f;
                bool open = i == 0;
                var arch = Place(root.transform,
                    "Assets/Models/Itch/Ch1/KK_arch.fbx",
                    $"ChapterDoorway{i + 1}", new Vector3(x, 0f, 2.35f),
                    0f, 2.05f, archDark);
                // keep row readable: cap arch width to spacing
                var b = Bounds(arch);
                if (b.size.x > 0.78f)
                {
                    var s = arch.transform.localScale;
                    arch.transform.localScale = new Vector3(
                        s.x * 0.78f / b.size.x, s.y, s.z);
                    Recenter(arch, new Vector3(x, 0f, 2.35f));
                }
                // draped door slab inside the arch
                var door = Place(root.transform,
                    "Assets/Models/Itch/Ch1/PSX_Door_01.fbx",
                    $"DoorwayDoor{i + 1}", new Vector3(x, 0f, 2.42f),
                    0f, 1.72f, open ? glowDoor : (i == 5 ? darkVoid : drape));
                var db = Bounds(door);
                if (db.size.x > 0.58f)
                {
                    var s = door.transform.localScale;
                    door.transform.localScale = new Vector3(
                        s.x * 0.58f / db.size.x, s.y, s.z);
                    Recenter(door, new Vector3(x, 0f, 2.42f));
                }
                // sheet drape over locked doors: arch silhouette copy
                GameObject sheet = null;
                if (!open && i < 5)
                {
                    sheet = Place(root.transform,
                        "Assets/Models/Itch/Ch1/KK_arch.fbx",
                        $"DoorwayDrape{i + 1}",
                        new Vector3(x, 0f, 2.28f), 0f, 2.12f, drape);
                    var sb = Bounds(sheet);
                    if (sb.size.x > 0.82f)
                    {
                        var s = sheet.transform.localScale;
                        sheet.transform.localScale = new Vector3(
                            s.x * 0.82f / sb.size.x, s.y, s.z);
                        Recenter(sheet, new Vector3(x, 0f, 2.28f));
                    }
                }
                // chalk handprint on the unlocked door
                GameObject hand = null;
                if (chalk != null)
                {
                    hand = Place(root.transform,
                        "Assets/Models/Itch/Ch1/KK_plaque_candles.fbx",
                        $"DoorwayHandprint{i + 1}",
                        new Vector3(x + 0.52f, 0.72f, 2.30f),
                        0f, 0.42f, chalk);
                    hand.SetActive(open);
                }
                var lg = new GameObject($"DoorwayGlow{i + 1}");
                lg.transform.SetParent(root.transform, false);
                lg.transform.position = new Vector3(x, 1.05f, 1.75f);
                var li = lg.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(1f, 0.62f, 0.30f);
                li.range = 3.4f;
                li.intensity = open ? 15f : 0f;

                if (ctrl != null && ctrl.chapterButtons != null &&
                    i < ctrl.chapterButtons.Length &&
                    ctrl.chapterButtons[i] != null)
                {
                    var fx = ctrl.chapterButtons[i]
                        .GetComponent<DoorwayChapterFX>() ??
                        ctrl.chapterButtons[i].gameObject
                            .AddComponent<DoorwayChapterFX>();
                    fx.glow = li;
                    fx.drape = sheet;
                    fx.handprint = hand;
                    fx.unlocked = open;
                    EditorUtility.SetDirty(fx);
                }
            }

            // HQ angel statues flanking the row
            foreach (var (name, x, rot) in new[]
                     { ("MenuAngelL", -2.85f, 165f),
                       ("MenuAngelR", 2.85f, 195f) })
            {
                var angel = Place(root.transform,
                    "Assets/Models/HQ/HQ_Angel.fbx", name,
                    new Vector3(x, 0f, 1.55f), rot, 2.0f, null);
                if (angel == null) continue;
                var lg = new GameObject(name + "Glow");
                lg.transform.SetParent(root.transform, false);
                lg.transform.position = new Vector3(x, 1.4f, 1.5f);
                var li = lg.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(0.55f, 0.75f, 0.78f);
                li.range = 4f; li.intensity = 3.5f;
            }

            // light shafts from grates above (teal spots + dust)
            foreach (float sx in new[] { -1.8f, 1.8f })
            {
                var sg = new GameObject("GrateShaft");
                sg.transform.SetParent(root.transform, false);
                sg.transform.position = new Vector3(sx, 3.6f, 0.4f);
                sg.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
                var sl = sg.AddComponent<Light>();
                sl.type = LightType.Spot;
                sl.color = new Color(0.55f, 0.80f, 0.82f);
                sl.intensity = 26f; sl.range = 9f;
                sl.spotAngle = 34f;
            }
            // wet stone floor: glossy clone on low corridor renderers
            var wet = Mat("UI5_WetStone",
                "Assets/Textures/Quality/stone_albedo.png",
                new Color(0.36f, 0.40f, 0.42f));
            wet.SetFloat("_Smoothness", 0.88f);
            wet.SetFloat("_Metallic", 0.08f);
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
                if (r != null && r.bounds.max.y < 0.12f &&
                    r.bounds.size.x > 2f)
                    r.sharedMaterial = wet;

            // ref v2 layout: CHOOSE YOUR DESCENT top center,
            // roman + name above each doorway
            if (ctrl != null && ctrl.chapterPanel != null)
            {
                foreach (var t in ctrl.chapterPanel
                             .GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    if (t.gameObject.name == "SubTitle")
                    {
                        t.text = "CHOOSE YOUR DESCENT";
                        t.fontSize = 44;
                        t.rectTransform.anchoredPosition =
                            new Vector2(0f, 408f);
                        t.rectTransform.sizeDelta = new Vector2(1200f, 60f);
                        t.color = new Color(0.93f, 0.89f, 0.80f, 0.95f);
                    }
                for (int i = 0; i < 6; i++)
                {
                    float sx = -615f + i * 246f;
                    var btn = ctrl.chapterButtons[i];
                    if (btn == null) continue;
                    var brt = btn.GetComponent<RectTransform>();
                    brt.anchoredPosition = new Vector2(sx, -60f);
                    brt.sizeDelta = new Vector2(240f, 620f);
                    var label = ctrl.chapterLabels[i];
                    if (label != null)
                    {
                        label.fontSize = 21;
                        label.alignment = TextAnchor.MiddleCenter;
                        label.rectTransform.sizeDelta =
                            new Vector2(238f, 110f);
                        label.rectTransform.anchoredPosition =
                            new Vector2(0f, 330f);
                    }
                }
            }
            if (ctrl != null)
            {
                ctrl.chapterBackdrop = root;
                EditorUtility.SetDirty(ctrl);
            }
            root.SetActive(false); // shown only on chapter select

            // darken the menu brick wall a touch
            var warm = GameObject.Find("LanternGlow");
            if (warm != null)
            {
                var li = warm.GetComponent<Light>();
                if (li != null) { li.intensity = 5.5f; li.range = 10f; }
            }
            var fill = GameObject.Find("TealFill");
            if (fill != null)
            {
                var li = fill.GetComponent<Light>();
                if (li != null) li.intensity = 0.10f;
            }
            RenderSettings.ambientLight = new Color(0.010f, 0.028f, 0.036f);
            RenderSettings.fogDensity = 0.034f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,
                "Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[UI5] doorways=6 angels=2 backdrop wired, " +
                      "wall darkened");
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
            m.SetFloat("_Smoothness", 0.18f);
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
            { Debug.LogError("[UI5] missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var b = Bounds(go);
            if (b.size.y > 0.01f)
                go.transform.localScale *= height / b.size.y;
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mat;
            Recenter(go, pos);
            return go;
        }
    }
}
