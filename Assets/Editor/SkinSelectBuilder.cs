using System.Collections.Generic;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>
    /// Builds Assets/Scenes/SkinSelect.unity: REAL in-game Mira/Ren
    /// prefabs (controllers/network stripped, Mixamo idle, bow +
    /// wrench visible) standing in the exact forest-menu theme
    /// (RefMainMenuPlate on a far screen-space-camera canvas),
    /// pine silhouettes + dirt floor in 3D, rim/key lights, floating
    /// names, spiral glyph selector. No boxes, no panels.
    /// Also reroutes menu New Game / Singleplayer to this scene.
    /// </summary>
    public static class SkinSelectBuilder
    {
        private const string ScenePath = "Assets/Scenes/SkinSelect.unity";

        [MenuItem("SPIRAL/Build Skin Select (real 3D)")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- camera ----------
            var camGo = new GameObject("Main Camera", typeof(Camera),
                typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0.78f, -3.35f);
            cam.transform.LookAt(new Vector3(0f, 0.62f, 0f));
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.045f, 0.055f);
            var camData = camGo.AddComponent(
                System.Type.GetType(
                    "UnityEngine.Rendering.Universal." +
                    "UniversalAdditionalCameraData, " +
                    "Unity.RenderPipelines.Universal.Runtime"));
            if (camData != null)
            {
                var so = new SerializedObject(camData);
                var pp = so.FindProperty("m_RenderPostProcessing");
                if (pp != null) { pp.boolValue = true; so.ApplyModifiedProperties(); }
            }

            // ---------- backdrop plate (exact forest menu photo) --
            var plateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/RefMainMenuPlate.png");
            var backCanvasGo = new GameObject("BackdropCanvas",
                typeof(Canvas), typeof(CanvasScaler));
            var backCanvas = backCanvasGo.GetComponent<Canvas>();
            backCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            backCanvas.worldCamera = cam;
            backCanvas.planeDistance = 14f;
            backCanvas.sortingOrder = -10;
            var bScaler = backCanvasGo.GetComponent<CanvasScaler>();
            bScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            bScaler.referenceResolution = new Vector2(1920, 1080);
            var plate = new GameObject("RefForestPlate",
                typeof(RectTransform), typeof(RawImage));
            plate.transform.SetParent(backCanvasGo.transform, false);
            var prt = plate.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(-60, -34);
            prt.offsetMax = new Vector2(60, 34);
            var praw = plate.GetComponent<RawImage>();
            praw.texture = plateTex;
            praw.raycastTarget = false;
            // dim slightly so the real children pop in front
            praw.color = new Color(0.82f, 0.86f, 0.88f, 1f);

            // ---------- 3D set: dirt floor + pines ----------
            var floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Itch/Ch1/KK_floor_dirt.fbx");
            if (floorPrefab != null)
                for (int ix = -2; ix <= 2; ix++)
                    for (int iz = -1; iz <= 2; iz++)
                    {
                        var f = (GameObject)PrefabUtility
                            .InstantiatePrefab(floorPrefab);
                        f.name = $"DirtFloor_{ix}_{iz}";
                        f.transform.position =
                            new Vector3(ix * 2.4f, -0.02f, iz * 2.4f - 0.6f);
                        f.transform.localScale = Vector3.one * 2.4f;
                        Darken(f, 0.55f);
                    }
            var pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Opening2/OP_PineTree.fbx");
            if (pinePrefab != null)
            {
                // asymmetric hand-placed silhouettes framing the shot
                var spots = new[]
                {
                    new Vector3(-2.35f, 0f, 0.9f),
                    new Vector3(-2.9f, 0f, 2.2f),
                    new Vector3(2.45f, 0f, 1.1f),
                    new Vector3(3.05f, 0f, 2.6f),
                    new Vector3(-1.95f, 0f, 3.4f),
                    new Vector3(2.0f, 0f, 3.8f),
                };
                float[] scales = { 1.15f, 1.5f, 1.25f, 1.65f, 1.9f, 2.1f };
                for (int i = 0; i < spots.Length; i++)
                {
                    var p = (GameObject)PrefabUtility
                        .InstantiatePrefab(pinePrefab);
                    p.name = $"Pine_{i}";
                    p.transform.position = spots[i];
                    p.transform.rotation = Quaternion.Euler(
                        0f, i * 57f + 13f, (i % 2 == 0 ? 1.2f : -1.6f));
                    p.transform.localScale = Vector3.one * scales[i];
                    Darken(p, 0.4f);
                }
            }

            // ---------- fog + ambient ----------
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.09f, 0.10f);
            RenderSettings.fogDensity = 0.055f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight =
                new Color(0.10f, 0.16f, 0.17f);

            // ---------- real characters ----------
            var mira = SpawnCharacter(
                "Assets/Prefabs/ArcherPlayer.prefab", "Mira_Real3D",
                new Vector3(-0.82f, 0f, 0f), 14f,
                new[] { "BowVisual" },
                new[] { "FlashlightVisual", "UmbrellaVisual" });
            var ren = SpawnCharacter(
                "Assets/Prefabs/TinkererPlayer.prefab", "Ren_Real3D",
                new Vector3(0.82f, 0f, 0f), -14f,
                new[] { "tools_pipe_wrench" },
                System.Array.Empty<string>());

            // ---------- lights ----------
            var miraKey = Spot("MiraKey", new Vector3(-1.7f, 1.9f, -1.9f),
                mira.transform.position + Vector3.up * 0.45f,
                new Color(1f, 0.78f, 0.52f), 15f, 42f);
            var renKey = Spot("RenKey", new Vector3(1.7f, 1.9f, -1.9f),
                ren.transform.position + Vector3.up * 0.45f,
                new Color(0.75f, 0.88f, 0.92f), 7f, 42f);
            var miraRim = Spot("MiraRim", new Vector3(-1.35f, 1.5f, 1.7f),
                mira.transform.position + Vector3.up * 0.5f,
                new Color(1f, 0.62f, 0.28f), 26f, 36f);
            var renRim = Spot("RenRim", new Vector3(1.35f, 1.5f, 1.7f),
                ren.transform.position + Vector3.up * 0.5f,
                new Color(0.35f, 0.75f, 0.85f), 6f, 36f);
            // soft house glow from behind, like the plate
            var house = new GameObject("HouseGlow", typeof(Light));
            house.transform.position = new Vector3(0.25f, 1.6f, 4.5f);
            var hl = house.GetComponent<Light>();
            hl.type = LightType.Point;
            hl.color = new Color(1f, 0.66f, 0.34f);
            hl.intensity = 18f; hl.range = 9f;
            hl.shadows = LightShadows.None;

            // ---------- UI overlay (text only, no boxes) ----------
            var serif = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSerif-Regular.ttf");
            var glyphTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/SpiralGlyph.png");
            var canvasGo = new GameObject("Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            if (Object.FindFirstObjectByType<
                    UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.InputSystem.UI.
                        InputSystemUIInputModule));

            Text Label(string text, Vector2 pos, int size, Color color,
                float w = 900f)
            {
                var go = new GameObject("Label_" + text,
                    typeof(RectTransform));
                go.transform.SetParent(canvasGo.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(w, 80f);
                var t = go.AddComponent<Text>();
                t.text = text; t.font = serif; t.fontSize = size;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = color; t.raycastTarget = false;
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.85f);
                sh.effectDistance = new Vector2(2f, -2f);
                return t;
            }

            Label("S P I R A L", new Vector2(0, 468), 54,
                new Color(0.90f, 0.85f, 0.74f, 0.92f));
            Label("CHOOSE YOUR SKIN", new Vector2(0, 330), 44,
                new Color(0.93f, 0.89f, 0.79f, 1f));
            Label("The other child stays with you",
                new Vector2(0, 272), 24,
                new Color(0.88f, 0.84f, 0.74f, 0.75f));
            var miraName = Label("M I R A", new Vector2(-430, -392), 46,
                new Color(1f, 0.80f, 0.46f, 1f), 420f);
            var renName = Label("R E N", new Vector2(430, -392), 38,
                new Color(0.86f, 0.82f, 0.72f, 0.55f), 420f);
            var miraRole = Label("the Archer", new Vector2(-430, -440),
                22, new Color(0.92f, 0.86f, 0.72f, 0.9f), 420f);
            var renRole = Label("the Tinkerer", new Vector2(430, -440),
                22, new Color(0.86f, 0.82f, 0.72f, 0.4f), 420f);
            Label("Back", new Vector2(0, -500), 24,
                new Color(0.88f, 0.84f, 0.74f, 0.7f), 300f);
            Label("select   esc back", new Vector2(800, -505), 18,
                new Color(0.88f, 0.84f, 0.74f, 0.45f), 300f);

            // spiral glyph selector beside Mira's shoulder
            var glyphGo = new GameObject("SpiralGlyph",
                typeof(RectTransform), typeof(RawImage));
            glyphGo.transform.SetParent(canvasGo.transform, false);
            var grt = glyphGo.GetComponent<RectTransform>();
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(-640, -40);
            grt.sizeDelta = new Vector2(92f, 92f);
            var graw = glyphGo.GetComponent<RawImage>();
            graw.texture = glyphTex;
            graw.color = new Color(1f, 0.78f, 0.45f, 0.96f);
            graw.raycastTarget = false;

            // invisible click zones over each child (no visible box)
            var ctrlGo = new GameObject("SkinSelectController");
            var ctrl = ctrlGo.AddComponent<SkinSelectController>();
            ctrl.miraRoot = mira.transform;
            ctrl.renRoot = ren.transform;
            ctrl.miraRim = miraRim; ctrl.renRim = renRim;
            ctrl.miraKey = miraKey; ctrl.renKey = renKey;
            ctrl.glyph = grt;
            ctrl.miraName = miraName; ctrl.renName = renName;
            ctrl.miraRole = miraRole; ctrl.renRole = renRole;
            ctrl.glyphMira = new Vector2(-640f, -40f);
            ctrl.glyphRen = new Vector2(640f, -40f);

            void ClickZone(string name, Vector2 pos, int index)
            {
                var go = new GameObject(name, typeof(RectTransform),
                    typeof(Image), typeof(Button));
                go.transform.SetParent(canvasGo.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(560f, 760f);
                go.GetComponent<Image>().color = Color.clear;
                var btn = go.GetComponent<Button>();
                btn.targetGraphic = go.GetComponent<Image>();
                btn.onClick.AddListener(() =>
                {
                    if (ctrl.Selected == index) ctrl.Confirm();
                    else ctrl.Select(index);
                });
            }
            ClickZone("ClickMira", new Vector2(-430, -60), 0);
            ClickZone("ClickRen", new Vector2(430, -60), 1);
            // keep glyph + labels above click zones
            glyphGo.transform.SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // add to build settings after MainMenu
            var scenes = new List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            int at = scenes.FindIndex(
                s => s.path == "Assets/Scenes/MainMenu.unity");
            scenes.Insert(at >= 0 ? at + 1 : scenes.Count,
                new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Skin] real-3D selector scene built: " +
                      $"mira={mira.name} ren={ren.name}");
        }

        private static GameObject SpawnCharacter(string prefabPath,
            string name, Vector3 pos, float yaw,
            string[] forceShow, string[] forceHide)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                prefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            // unpack so we can strip gameplay components for display
            PrefabUtility.UnpackPrefabInstance(go,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            foreach (var mb in go.GetComponentsInChildren<
                         MonoBehaviour>(true))
                Object.DestroyImmediate(mb);
            foreach (var cc in go.GetComponentsInChildren<
                         CharacterController>(true))
                Object.DestroyImmediate(cc);
            foreach (var rb in go.GetComponentsInChildren<
                         Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (var col in go.GetComponentsInChildren<
                         Collider>(true))
                Object.DestroyImmediate(col);
            foreach (var src in go.GetComponentsInChildren<
                         AudioSource>(true))
                Object.DestroyImmediate(src);

            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                foreach (var n in forceShow)
                    if (t.name == n) t.gameObject.SetActive(true);
                foreach (var n in forceHide)
                    if (t.name == n) t.gameObject.SetActive(false);
            }

            var anim = go.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.enabled = true;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // Mixamo idle = Locomotion blend at Speed 0
                if (HasParam(anim, "Speed")) anim.SetFloat("Speed", 0f);
                if (HasParam(anim, "VerticalSpeed"))
                    anim.SetFloat("VerticalSpeed", 0f);
                if (HasParam(anim, "Grounded"))
                    anim.SetBool("Grounded", true);
                if (HasParam(anim, "Crouch"))
                    anim.SetBool("Crouch", false);
            }
            Debug.Log($"[Skin] spawned {name} animator=" +
                      $"{(anim != null)} controller=" +
                      $"{anim?.runtimeAnimatorController?.name}");
            return go;
        }

        private static bool HasParam(Animator anim, string param)
        {
            foreach (var p in anim.parameters)
                if (p.name == param) return true;
            return false;
        }

        private static Light Spot(string name, Vector3 pos,
            Vector3 lookAt, Color color, float intensity, float angle)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.position = pos;
            go.transform.LookAt(lookAt);
            var l = go.GetComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.spotAngle = angle;
            l.range = 12f;
            l.shadows = LightShadows.Soft;
            return l;
        }

        private static void Darken(GameObject root, float factor)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var m = new Material(mats[i]);
                    if (m.HasProperty("_BaseColor"))
                    {
                        var c = m.GetColor("_BaseColor");
                        m.SetColor("_BaseColor", new Color(
                            c.r * factor, c.g * factor, c.b * factor, c.a));
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }
    }
}
