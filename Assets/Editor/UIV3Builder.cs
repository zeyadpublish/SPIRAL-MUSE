using System.Linq;
using Spiral.Networking;
using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>UI v3 — LN3 vibes grammar, original staging.
    /// UI is a place, not a panel: text floats on a living dim
    /// diorama, no cards/boxes/borders/filled buttons, 80-90%
    /// negative space, narrow centered column, selection by
    /// brightness/scale only, chapter select = row of tall mirrors
    /// (locked sheet-draped), hairline settings, chalk cursor.</summary>
    public static class UIV3Builder
    {
        private const string Menu = "Assets/Scenes/MainMenu.unity";
        private const string Testbed = "Assets/Scenes/Testbed.unity";
        private static readonly Color Bone = new Color(0.93f, 0.89f, 0.80f);
        private static readonly Color Ash = new Color(0.62f, 0.64f, 0.62f);
        private static Font Serif, Sans;
        private static readonly string[] Chapters =
        {
            "The Sunken Necropolis", "The Candy Factory",
            "The Floating Carnevale", "The Abandoned Institute",
            "The Foundry of Hollows", "The Mirror Lighthouse",
        };

        [MenuItem("SPIRAL/UI V3 All")]
        public static void All()
        {
            Serif = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSerif-Regular.ttf");
            Sans = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSans-Regular.ttf");
            BuildMenu();
            RestyleTestbed();
            EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            Debug.Log("[UI3] DONE");
        }

        // ---------- helpers ----------
        private static Sprite SpriteAt(string p)
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            { imp.textureType = TextureImporterType.Sprite; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        private static GameObject GO(string n, Transform p)
        { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return g; }
        private static RectTransform RT(GameObject g, Vector2 a, Vector2 pos, Vector2 size)
        {
            var rt = g.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = a; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }
        private static string Track(string s) =>
            string.Join("\u2009", s.Select(c => c.ToString()));
        private static Text MakeText(Transform p, string n, string text,
            int size, Color col, Vector2 a, Vector2 pos, Vector2 dims,
            TextAnchor align = TextAnchor.MiddleCenter, Font font = null)
        {
            var g = GO(n, p); RT(g, a, pos, dims);
            var t = g.AddComponent<Text>();
            t.text = text; t.font = font ?? Serif; t.fontSize = size;
            t.color = col; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = g.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
        private static Image MakeImage(Transform p, string n, Sprite s,
            Color col, Vector2 a, Vector2 pos, Vector2 size)
        {
            var g = GO(n, p); RT(g, a, pos, size);
            var i = g.AddComponent<Image>();
            i.sprite = s; i.color = col; i.raycastTarget = false; return i;
        }
        /// <summary>Floating text item. No box: transparent raycast only.</summary>
        private static Button Item(Transform p, string label, Vector2 pos,
            int size = 30, float width = 520f)
        {
            var g = GO("Item_" + label, p);
            RT(g, new Vector2(0.5f, 0.5f), pos, new Vector2(width, 52f));
            var img = g.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            var btn = g.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var txt = MakeText(g.transform, "Label", Track(label), size,
                new Color(Bone.r, Bone.g, Bone.b, 0.45f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 52f));
            var fx = g.AddComponent<MenuItemFX3>(); fx.label = txt;
            btn.onClick.AddListener(() =>
            { if (UISoundBank.Instance != null) UISoundBank.Instance.Select(); });
            return btn;
        }
        private static void SubTitle(Transform p, string title)
        {
            MakeText(p, "SubTitle", Track(title), 30, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 300f),
                new Vector2(900f, 50f));
            MakeImage(p, "HandRule",
                SpriteAt("Assets/Textures/UI/HandRule.png"),
                new Color(Bone.r, Bone.g, Bone.b, 0.55f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 262f),
                new Vector2(340f, 11f));
        }
        private static GameObject Panel(Transform root, string n, string title)
        {
            var p = GO(n, root);
            RT(p, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
            SubTitle(p.transform, title);
            return p;
        }
        private static Slider HairlineSlider(Transform p, string n, Vector2 pos,
            float min, float max, float val)
        {
            var g = GO(n, p); RT(g, new Vector2(0.5f, 0.5f), pos, new Vector2(360f, 30f));
            MakeImage(g.transform, "Track", null,
                new Color(Bone.r, Bone.g, Bone.b, 0.28f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 1.6f));
            var fillArea = GO("Fill Area", g.transform);
            RT(fillArea, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(348f, 2f));
            var fill = MakeImage(fillArea.transform, "Fill", null,
                new Color(Bone.r, Bone.g, Bone.b, 0.85f),
                new Vector2(0f, 0.5f), new Vector2(174f, 0f), new Vector2(348f, 1.6f));
            var handleArea = GO("Handle Slide Area", g.transform);
            RT(handleArea, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(348f, 30f));
            var handle = MakeImage(handleArea.transform, "Handle", null, Bone,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 16f));
            handle.raycastTarget = true;
            var s = g.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform;
            s.targetGraphic = handle; s.minValue = min; s.maxValue = max; s.value = val;
            return s;
        }
        private static InputField Field(Transform p, string n, string ph, Vector2 pos)
        {
            var g = GO(n, p); RT(g, new Vector2(0.5f, 0.5f), pos, new Vector2(420f, 48f));
            var img = g.AddComponent<Image>(); img.color = new Color(0f, 0f, 0f, 0f);
            var f = g.AddComponent<InputField>();
            var txt = MakeText(g.transform, "Text", "", 24, Bone,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 44f));
            var place = MakeText(g.transform, "Placeholder", Track(ph), 22,
                new Color(Ash.r, Ash.g, Ash.b, 0.6f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 44f));
            f.textComponent = txt; f.placeholder = place;
            MakeImage(g.transform, "Underline",
                SpriteAt("Assets/Textures/UI/HandRule.png"),
                new Color(Bone.r, Bone.g, Bone.b, 0.4f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(360f, 8f));
            return f;
        }

        // ---------- menu scene ----------
        private static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.008f, 0.030f, 0.034f); // deep teal
            RenderSettings.ambientLight = new Color(0.015f, 0.040f, 0.050f);

            var dungeonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_DungeonCorridor.fbx");
            var dungeon = Object.Instantiate(dungeonPrefab);
            var corridor = FindDeep(dungeon.transform, "Corridor X2");
            if (corridor != null)
            {
                corridor.SetParent(null, true);
                Object.DestroyImmediate(dungeon);
                FixMaterials(corridor.gameObject, "CORE_Env_DungeonCorridor");
                corridor.rotation *= Quaternion.Euler(0f, 90f, 0f);
                corridor.localScale *= 1.5f;
                var b = RendererBounds(corridor.gameObject);
                corridor.position += new Vector3(-b.center.x + 3.4f, -b.min.y, -b.center.z);
                foreach (var r in corridor.GetComponentsInChildren<Renderer>(true))
                    if (RendererBounds(r.gameObject).center.z < -0.5f) r.enabled = false;
            }

            // row of tall mirrors (chapter select staging, always in room)
            var mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_MirrorPortal.fbx");
            var umbrellaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Tool_Umbrella.fbx");
            var drapeMat = new Material(Shader.Find(
                "Universal Render Pipeline/Lit"))
            { color = new Color(0.10f, 0.11f, 0.12f) };
            AssetDatabase.CreateAsset(drapeMat,
                "Assets/Materials/UI3_Drape.mat");
            var mirrorLights = new Light[6];
            var drapes = new GameObject[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -2.375f + i * 0.95f;
                var m = Object.Instantiate(mirrorPrefab);
                m.name = $"ChapterMirror{i + 1}";
                FixMaterials(m, "CORE_Prop_MirrorPortal");
                m.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var mb = RendererBounds(m);
                float s = mb.size.y > 0.01f ? 1.55f / mb.size.y : 1f;
                m.transform.localScale *= s;
                mb = RendererBounds(m);
                m.transform.position += new Vector3(
                    x - mb.center.x, -mb.min.y, 2.3f - mb.center.z);
                // sheet drape: dark cloth copy of the mirror silhouette
                // hung just in front of the glass (owned Sketchfab mesh)
                var d = Object.Instantiate(m);
                d.name = $"MirrorDrape{i + 1}";
                foreach (var r in d.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = drapeMat;
                d.transform.localScale *= 1.04f;
                d.transform.position += new Vector3(0f, 0.02f, -0.07f);
                drapes[i] = d;
                var lg = new GameObject($"MirrorGlow{i + 1}");
                lg.transform.position = new Vector3(x, 1.0f, 1.6f);
                var li = lg.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(0.55f, 0.85f, 0.82f);
                li.range = 3.2f; li.intensity = 0f;
                mirrorLights[i] = li;
            }

            var lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_Lantern.fbx");
            if (lanternPrefab != null)
            {
                var l = Object.Instantiate(lanternPrefab);
                FixMaterials(l, "CORE_Prop_Lantern");
                l.transform.position = new Vector3(-2.4f, 0f, -0.4f);
            }
            var warm = new GameObject("LanternGlow").AddComponent<Light>();
            warm.type = LightType.Point; warm.color = new Color(1f, 0.58f, 0.26f);
            warm.intensity = 6f; warm.range = 9f;
            warm.transform.position = new Vector3(-2.4f, 0.8f, -0.4f);

            var fill = new GameObject("TealFill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.35f, 0.65f, 0.66f); fill.intensity = 0.16f;
            fill.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            var camGo = new GameObject("Main Camera", typeof(Camera),
                typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.008f, 0.028f, 0.032f);
            camGo.transform.position = new Vector3(0f, 1.35f, -2.6f);
            camGo.transform.LookAt(new Vector3(0f, 0.95f, 2.3f));

            var dustGo = new GameObject("DustMotes");
            dustGo.transform.position = new Vector3(0f, 1.3f, 0.8f);
            var dust = dustGo.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.startLifetime = 10f; main.startSpeed = 0.03f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.016f);
            main.startColor = new Color(0.85f, 0.86f, 0.78f, 0.22f);
            main.maxParticles = 130;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(13f);
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 3.2f, 4f);
            var rend = dust.GetComponent<ParticleSystemRenderer>();
            rend.material = new Material(Shader.Find(
                "Universal Render Pipeline/Particles/Unlit"));
            rend.material.SetColor("_BaseColor",
                new Color(0.85f, 0.86f, 0.78f, 0.22f));
            rend.material.SetTexture("_BaseMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Textures/UI/SpiralGlyph.png"));

            new GameObject("EventSystem", typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam; canvas.planeDistance = 1.2f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasGo.transform;

            // shade/fog layer (accessibility background opacity)
            var shadeGo = GO("Shade", root);
            var srt = shadeGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = srt.offsetMax = Vector2.zero;
            var shadeGroup = shadeGo.AddComponent<CanvasGroup>();
            var shadeImg = shadeGo.AddComponent<Image>();
            shadeImg.color = new Color(0.004f, 0.016f, 0.020f, 0.58f);
            shadeImg.raycastTarget = false;
            var fogTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/FogNoise.png");
            RawImage Fog(string n, float a, float sc)
            {
                var g = GO(n, root);
                var rt = g.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(-140f, -90f);
                rt.offsetMax = new Vector2(140f, 90f);
                var raw = g.AddComponent<RawImage>();
                raw.texture = fogTex;
                raw.color = new Color(0.30f, 0.50f, 0.50f, a);
                raw.uvRect = new Rect(0f, 0f, sc, sc * 0.6f);
                raw.raycastTarget = false; return raw;
            }
            var fogA = Fog("FogA", 0.045f, 2.2f);
            var fogB = Fog("FogB", 0.032f, 3.4f);
            MakeImage(root, "Vignette",
                SpriteAt("Assets/Textures/UI/Vignette.png"),
                new Color(0f, 0f, 0f, 0.92f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(2100f, 1200f));

            // sound bank: quiet, under ambience; back = silence
            var bank = new GameObject("UISoundBank").AddComponent<UISoundBank>();
            bank.hover = Clip("Assets/Audio/UI/UI_Hover3.wav");
            bank.select = Clip("Assets/Audio/UI/UI_Select3.wav");
            bank.back = null;
            bank.sting = Clip("Assets/Audio/UI/HorrorSting.wav");
            bank.unlock = Clip("Assets/Audio/UI/UI_MusicBox.wav");
            bank.pauseOpen = Clip("Assets/Audio/UI/UI_PauseOpen.wav");
            bank.pauseClose = Clip("Assets/Audio/UI/UI_PauseClose.wav");
            bank.checkpoint = Clip("Assets/Audio/UI/CheckpointWhisper.wav");
            bank.deathToll = Clip("Assets/Audio/UI/DeathToll.wav");
            bank.secret = Clip("Assets/Audio/UI/SecretToast.wav");
            bank.menuDrone = Clip("Assets/Audio/Ambience/MenuDrone.wav");

            var cursor = new GameObject("ChalkCursor").AddComponent<ChalkCursor>();
            cursor.handprint = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/ChalkHandprint.png");

            // title: small, centered, lots of air
            var titleGroup = GO("TitleGroup", root);
            RT(titleGroup, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            var title = MakeText(titleGroup.transform, "Title", Track("SPIRAL"), 64, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 356f),
                new Vector2(900f, 90f));
            var subtitle = MakeText(titleGroup.transform, "Subtitle",
                Track("two children, one dark"), 21,
                new Color(Ash.r, Ash.g, Ash.b, 0.8f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 300f),
                new Vector2(800f, 36f));

            // tiny bottom-right glyph prompts
            MakeText(root, "Glyphs", "↵  select      esc  back", 17,
                new Color(Ash.r, Ash.g, Ash.b, 0.55f),
                new Vector2(1f, 0f), new Vector2(-210f, 44f),
                new Vector2(380f, 30f), TextAnchor.MiddleRight, Sans);

            // main column
            var mainPanel = GO("MainPanel", root);
            RT(mainPanel, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            string[] items = { "Continue", "New game", "Co-op", "Solo",
                               "Settings", "Quit" };
            var buttons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
                buttons[i] = Item(mainPanel.transform, items[i],
                    new Vector2(0f, 130f - i * 62f));

            // chapters: transparent targets over mirrors + names below
            var chapterPanel = Panel(root, "ChapterPanel", "Choose your descent");
            var chapterButtons = new Button[6];
            var chapterLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -775f + i * 310f;
                var b = Item(chapterPanel.transform, Chapters[i],
                    new Vector2(x, -240f), 20, 290f);
                var rt = b.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(300f, 560f);
                var label = b.GetComponentInChildren<Text>();
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.rectTransform.sizeDelta = new Vector2(285f, 90f);
                label.rectTransform.anchoredPosition = new Vector2(0f, -200f);
                chapterButtons[i] = b; chapterLabels[i] = label;
                var mfx = b.gameObject.AddComponent<MirrorChapterFX>();
                mfx.glow = mirrorLights[i]; mfx.drape = drapes[i];
                mfx.unlocked = i == 0;
            }
            var chapterBack = Item(chapterPanel.transform, "Back",
                new Vector2(0f, -488f), 22);
            chapterPanel.SetActive(false);

            // co-op
            var coopPanel = Panel(root, "CoopPanel", "Co-op");
            var address = Field(coopPanel.transform, "Address", "127.0.0.1",
                new Vector2(0f, 150f));
            var host = Item(coopPanel.transform, "Host (direct IP)", new Vector2(0f, 70f), 26);
            var join = Item(coopPanel.transform, "Join (direct IP)", new Vector2(0f, 8f), 26);
            var code = Field(coopPanel.transform, "LobbyCode", "lobby code",
                new Vector2(0f, -90f));
            var hostOnline = Item(coopPanel.transform, "Host online", new Vector2(0f, -170f), 26);
            var joinOnline = Item(coopPanel.transform, "Join online", new Vector2(0f, -232f), 26);
            var coopStatus = MakeText(coopPanel.transform, "Status",
                "online needs the Unity Services link — direct IP works now",
                18, new Color(Ash.r, Ash.g, Ash.b, 0.75f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -310f),
                new Vector2(1000f, 34f), TextAnchor.MiddleCenter, Sans);
            var coopBack = Item(coopPanel.transform, "Back", new Vector2(0f, -390f), 24);
            coopPanel.SetActive(false);

            // settings: centered list, hairlines, chevrons
            var settingsPanel = Panel(root, "SettingsPanel", "Settings");
            Transform sp = settingsPanel.transform;
            MakeImage(sp, "HairlineScrollbar", null,
                new Color(Bone.r, Bone.g, Bone.b, 0.18f),
                new Vector2(0.5f, 0.5f), new Vector2(430f, -60f),
                new Vector2(1.6f, 560f));
            MakeImage(sp, "HairlineThumb", null,
                new Color(Bone.r, Bone.g, Bone.b, 0.55f),
                new Vector2(0.5f, 0.5f), new Vector2(430f, 120f),
                new Vector2(3f, 110f));
            Text RowLabel(string s, float y) => MakeText(sp, "Lbl_" + s,
                Track(s), 24, new Color(Bone.r, Bone.g, Bone.b, 0.8f),
                new Vector2(0.5f, 0.5f), new Vector2(-210f, y),
                new Vector2(380f, 40f), TextAnchor.MiddleRight);
            RowLabel("Volume", 170f);
            var volume = HairlineSlider(sp, "VolumeSlider",
                new Vector2(170f, 170f), 0f, 1f, 0.8f);
            RowLabel("Quality", 100f);
            var qualityValue = MakeText(sp, "QualityValue", "", 24, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(170f, 100f),
                new Vector2(300f, 40f));
            var qPrev = Item(sp, "‹", new Vector2(-20f, 100f), 30, 60f);
            var qNext = Item(sp, "›", new Vector2(360f, 100f), 30, 60f);
            RowLabel("Text size", 30f);
            var textSize = HairlineSlider(sp, "TextSizeSlider",
                new Vector2(170f, 30f), 0.8f, 1.5f, 1f);
            RowLabel("Text colour", -40f);
            var textColour = HairlineSlider(sp, "TextColourSlider",
                new Vector2(170f, -40f), 0f, 1f, 0.7f);
            RowLabel("Background", -110f);
            var bgOpacity = HairlineSlider(sp, "BgOpacitySlider",
                new Vector2(170f, -110f), 0.1f, 1f, 0.55f);
            var settingsBack = Item(sp, "Back", new Vector2(0f, -230f), 24);
            settingsPanel.SetActive(false);

            // fade through black (no iris in v3)
            var fadeGo = GO("Fade", root);
            var frt = fadeGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Color.black; fadeImg.raycastTarget = false;
            var fadeGroup = fadeGo.AddComponent<CanvasGroup>();

            var access = new GameObject("Accessibility")
                .AddComponent<AccessibilitySettings>();
            access.shadeGroup = shadeGroup; access.textRoot = root;

            var ctrl = new GameObject("MainMenuController")
                .AddComponent<MainMenuController>();
            ctrl.mainPanel = mainPanel; ctrl.chapterPanel = chapterPanel;
            ctrl.coopPanel = coopPanel; ctrl.settingsPanel = settingsPanel;
            ctrl.continueButton = buttons[0]; ctrl.newGameButton = buttons[1];
            ctrl.coopButton = buttons[2]; ctrl.soloButton = buttons[3];
            ctrl.settingsButton = buttons[4]; ctrl.quitButton = buttons[5];
            ctrl.chapterButtons = chapterButtons;
            ctrl.chapterLabels = chapterLabels;
            ctrl.addressField = address; ctrl.lobbyCodeField = code;
            ctrl.hostButton = host; ctrl.joinButton = join;
            ctrl.hostOnlineButton = hostOnline;
            ctrl.joinOnlineButton = joinOnline;
            ctrl.coopStatusText = coopStatus;
            ctrl.volumeSlider = volume;
            ctrl.fadeGroup = fadeGroup;
            ctrl.titleGroup = titleGroup;
            ctrl.qualityValueText = qualityValue;
            ctrl.qualityPrevButton = qPrev; ctrl.qualityNextButton = qNext;
            ctrl.accessibility = access;
            ctrl.textSizeSlider = textSize;
            ctrl.textColourSlider = textColour;
            ctrl.bgOpacitySlider = bgOpacity;
            ctrl.coop = new GameObject("CoopNetworkManager")
                .AddComponent<CoopNetworkManager>();
            foreach (var b in new[] { chapterBack, coopBack, settingsBack })
                b.onClick.AddListener(() => ctrl.BackToMain());

            var fx = new GameObject("SpiralMenuFX").AddComponent<SpiralMenuFX>();
            fx.titleText = title; fx.subtitleText = subtitle;
            fx.fogA = fogA; fx.fogB = fogB; fx.dust = dust;
            fx.fadeGroup = fadeGroup; fx.quietMode = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Menu);
            Debug.Log("[UI3] MainMenu rebuilt");
        }

        // ---------- testbed: pause v3 + strip in-game boxes ----------
        private static void RestyleTestbed()
        {
            var scene = EditorSceneManager.OpenScene(Testbed, OpenSceneMode.Single);
            var oldPause = GameObject.Find("PauseCanvas");
            if (oldPause != null) Object.DestroyImmediate(oldPause);
            foreach (var n in new[] { "PromptBg", "SecretBg", "CardBg" })
            {
                var g = GameObject.Find(n);
                if (g != null)
                {
                    var img = g.GetComponent<Image>();
                    if (img != null) { var c = img.color; c.a = 0f; img.color = c; }
                }
            }
            var bank = Object.FindFirstObjectByType<UISoundBank>();
            if (bank != null)
            {
                bank.hover = Clip("Assets/Audio/UI/UI_Hover3.wav");
                bank.select = Clip("Assets/Audio/UI/UI_Select3.wav");
                bank.back = null;
                bank.unlock = Clip("Assets/Audio/UI/UI_MusicBox.wav");
            }
            var canvasGo = new GameObject("PauseCanvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main; canvas.planeDistance = 1.2f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            Transform root = canvasGo.transform;
            var panel = GO("PausePanel", root);
            RT(panel, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            var shade = MakeImage(panel.transform, "PauseShade", null,
                new Color(0.004f, 0.016f, 0.020f, 0.72f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2100f, 1200f));
            var fogTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/FogNoise.png");
            var fogGo = GO("PauseFog", panel.transform);
            var frt = fogGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(-140f, -90f);
            frt.offsetMax = new Vector2(140f, 90f);
            var fog = fogGo.AddComponent<RawImage>();
            fog.texture = fogTex;
            fog.color = new Color(0.30f, 0.50f, 0.50f, 0.05f);
            fog.uvRect = new Rect(0f, 0f, 2.4f, 1.4f);
            fog.raycastTarget = false;
            SubTitle(panel.transform, "Paused");
            var resume = Item(panel.transform, "Resume", new Vector2(0f, 60f));
            var quit = Item(panel.transform, "Quit to menu", new Vector2(0f, -10f));
            MakeText(panel.transform, "Glyphs", "esc  resume", 17,
                new Color(Ash.r, Ash.g, Ash.b, 0.55f),
                new Vector2(1f, 0f), new Vector2(-150f, 44f),
                new Vector2(260f, 30f), TextAnchor.MiddleRight, Sans);
            var pm = canvasGo.AddComponent<PauseMenu>();
            pm.panel = panel; pm.resumeButton = resume;
            pm.quitToMenuButton = quit;
            panel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Testbed);
            Debug.Log("[UI3] Pause restyled, in-game boxes stripped");
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }
        private static void FixMaterials(GameObject go, string assetId)
        {
            string dir = $"Assets/Materials/{assetId}";
            var mats = AssetDatabase.FindAssets("t:Material", new[] { dir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Material>(
                    AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null).ToList();
            if (mats.Count == 0) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var match = mats.FirstOrDefault(m =>
                        shared[i] != null && m.name == shared[i].name);
                    if (match != null) shared[i] = match;
                }
                r.sharedMaterials = shared;
            }
        }
        private static AudioClip Clip(string p) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            { var f = FindDeep(c, name); if (f != null) return f; }
            return null;
        }
    }
}
