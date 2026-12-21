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
    /// <summary>UI overhaul: premium horror main menu + in-game UI.</summary>
    public static class UIOverhaulBuilder
    {
        private const string Menu = "Assets/Scenes/MainMenu.unity";
        private const string Testbed = "Assets/Scenes/Testbed.unity";
        private static readonly Color Bone = new Color(0.90f, 0.87f, 0.80f);
        private static readonly Color Ash = new Color(0.55f, 0.56f, 0.58f);
        private static readonly Color Oxblood = new Color(0.55f, 0.10f, 0.12f);
        private static Font Serif, SerifBold, Sans;

        private static readonly string[] Chapters =
        {
            "The Sunken Necropolis", "The Candy Factory",
            "The Floating Carnevale", "The Abandoned Institute",
            "The Foundry of Hollows", "The Mirror Lighthouse",
        };

        [MenuItem("SPIRAL/UI Overhaul All")]
        public static void All()
        {
            Serif = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSerif-Regular.ttf");
            SerifBold = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSerif-Bold.ttf");
            Sans = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSans-Regular.ttf");
            BuildMenu();
            AddInGameUI();
            EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            Debug.Log("[UI] Overhaul DONE");
        }

        private static Sprite SpriteAt(string p)
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }

        private static GameObject GO(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform RT(GameObject go, Vector2 anchor,
            Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text MakeText(Transform parent, string name, string text,
            Font font, int size, Color color, Vector2 anchor, Vector2 pos,
            Vector2 dims, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = GO(name, parent);
            RT(go, anchor, pos, dims);
            var t = go.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static Image MakeImage(Transform parent, string name, Sprite spr,
            Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = GO(name, parent);
            RT(go, anchor, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = spr; img.color = color; img.raycastTarget = false;
            return img;
        }

        private static Button MenuItem(Transform parent, string label, float y)
        {
            var go = GO("Item_" + label, parent);
            RT(go, new Vector2(0f, 0.5f), new Vector2(330f, y),
                new Vector2(520f, 54f));
            var img = go.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var txt = MakeText(go.transform, "Label", label, Sans, 30, Bone,
                new Vector2(0f, 0.5f), new Vector2(260f, 0f),
                new Vector2(520f, 54f));
            var scratch = MakeImage(go.transform, "Scratch",
                SpriteAt("Assets/Textures/UI/ScratchLine.png"),
                new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0f),
                new Vector2(0f, 0.5f), new Vector2(150f, -24f),
                new Vector2(300f, 18f));
            var fx = go.AddComponent<MenuItemFX>();
            fx.label = txt; fx.scratch = scratch;
            return btn;
        }

        private static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.012f, 0.016f, 0.024f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.10f);

            // ---- 3D backdrop (proven Phase 1e framing) ----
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
                corridor.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
                foreach (var r in corridor.GetComponentsInChildren<Renderer>(true))
                    if (RendererBounds(r.gameObject).center.z < -2f) r.enabled = false;
            }
            var mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_MirrorPortal.fbx");
            if (mirrorPrefab != null)
            {
                var m = Object.Instantiate(mirrorPrefab);
                FixMaterials(m, "CORE_Prop_MirrorPortal");
                m.transform.position = new Vector3(3.4f, 0f, 0.6f);
                m.transform.rotation = Quaternion.Euler(0f, -18f, 0f);
            }
            var lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_Lantern.fbx");
            if (lanternPrefab != null)
            {
                var l = Object.Instantiate(lanternPrefab);
                FixMaterials(l, "CORE_Prop_Lantern");
                l.transform.position = new Vector3(-1.8f, 0f, -0.6f);
            }
            var warm = new GameObject("LanternGlow").AddComponent<Light>();
            warm.type = LightType.Point; warm.color = new Color(1f, 0.6f, 0.28f);
            warm.intensity = 42f; warm.range = 11f;
            warm.transform.position = new Vector3(-1.8f, 0.9f, -0.6f);
            var cool = new GameObject("MoonFill").AddComponent<Light>();
            cool.type = LightType.Directional;
            cool.color = new Color(0.45f, 0.55f, 0.75f); cool.intensity = 0.28f;
            cool.transform.rotation = Quaternion.Euler(38f, -24f, 0f);

            var camGo = new GameObject("Main Camera", typeof(Camera),
                typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.016f, 0.026f);
            camGo.transform.position = new Vector3(-3.4f, 1.45f, -1.7f);
            camGo.transform.LookAt(new Vector3(1.2f, 1.0f, 0.8f));

            var dustGo = new GameObject("DustMotes");
            dustGo.transform.position = new Vector3(0f, 1.2f, 0f);
            var dust = dustGo.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.startLifetime = 9f; main.startSpeed = 0.04f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.02f);
            main.startColor = new Color(0.85f, 0.82f, 0.72f, 0.30f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission; emission.rateOverTime = 18f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 3.5f, 4f);
            var rend = dust.GetComponent<ParticleSystemRenderer>();
            rend.material = new Material(Shader.Find(
                "Universal Render Pipeline/Particles/Unlit"));
            rend.material.SetColor("_BaseColor",
                new Color(0.85f, 0.82f, 0.72f, 0.30f));
            rend.material.SetTexture("_BaseMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Textures/UI/SpiralGlyph.png"));

            var es = new GameObject("EventSystem", typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            // ---- Canvas ----
            var canvasGo = new GameObject("Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1.2f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasGo.transform;

            // left dark gradient panel (image, alpha)
            var grad = MakeImage(root, "LeftShade", null,
                new Color(0.01f, 0.01f, 0.02f, 0.34f),
                new Vector2(0f, 0.5f), new Vector2(430f, 0f),
                new Vector2(900f, 1200f));
            // fog layers
            var fogTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/FogNoise.png");
            SetWrap(fogTex);
            RawImage Fog(string name, float alpha, float scale)
            {
                var go = GO(name, root);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(-120f, -80f);
                rt.offsetMax = new Vector2(120f, 80f);
                var raw = go.AddComponent<RawImage>();
                raw.texture = fogTex;
                raw.color = new Color(0.72f, 0.76f, 0.84f, alpha);
                raw.uvRect = new Rect(0f, 0f, scale, scale * 0.6f);
                raw.raycastTarget = false;
                return raw;
            }
            var fogA = Fog("FogA", 0.07f, 2.2f);
            var fogB = Fog("FogB", 0.05f, 3.4f);
            MakeImage(root, "Vignette",
                SpriteAt("Assets/Textures/UI/Vignette.png"),
                new Color(0f, 0f, 0f, 0.9f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(2100f, 1200f));

            // sound bank
            var bankGo = new GameObject("UISoundBank");
            var bank = bankGo.AddComponent<UISoundBank>();
            bank.hover = Clip("Assets/Audio/UI/UI_Hover.wav");
            bank.select = Clip("Assets/Audio/UI/UI_Select.wav");
            bank.back = Clip("Assets/Audio/UI/UI_Back.wav");
            bank.sting = Clip("Assets/Audio/UI/HorrorSting.wav");
            bank.unlock = Clip("Assets/Audio/UI/ChapterUnlock.wav");
            bank.pauseOpen = Clip("Assets/Audio/UI/UI_PauseOpen.wav");
            bank.pauseClose = Clip("Assets/Audio/UI/UI_PauseClose.wav");
            bank.checkpoint = Clip("Assets/Audio/UI/CheckpointWhisper.wav");
            bank.deathToll = Clip("Assets/Audio/UI/DeathToll.wav");
            bank.secret = Clip("Assets/Audio/UI/SecretToast.wav");
            bank.menuDrone = Clip("Assets/Audio/Ambience/MenuDrone.wav");

            // ---- Title ----
            var glyph = MakeImage(root, "SpiralGlyph",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"),
                new Color(Bone.r, Bone.g, Bone.b, 0.55f),
                new Vector2(0f, 1f), new Vector2(150f, -128f),
                new Vector2(120f, 120f));
            var title = MakeText(root, "Title", "S P I R A L", Serif, 118, Bone,
                new Vector2(0f, 1f), new Vector2(560f, -150f),
                new Vector2(980f, 150f));
            var subtitle = MakeText(root, "Subtitle",
                "t w o   c h i l d r e n   ·   o n e   d a r k", Sans, 24, Ash,
                new Vector2(0f, 1f), new Vector2(430f, -238f),
                new Vector2(760f, 40f));
            MakeImage(root, "TitleRule",
                SpriteAt("Assets/Textures/UI/ScratchLine.png"),
                new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0.85f),
                new Vector2(0f, 1f), new Vector2(360f, -272f),
                new Vector2(560f, 22f));

            // ---- Panels ----
            var mainPanel = GO("MainPanel", root);
            RT(mainPanel, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            string[] items = { "Continue", "New Game", "Co-op", "Solo",
                               "Settings", "Quit" };
            var buttons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
                buttons[i] = MenuItem(mainPanel.transform,
                    "  " + items[i].ToUpperInvariant(), 120f - i * 72f);
            MakeText(mainPanel.transform, "Hint",
                "headphones recommended  ·  a game for two, or one and a shadow",
                Sans, 19, Ash, new Vector2(0f, 0f), new Vector2(520f, 56f),
                new Vector2(900f, 34f));

            // chapter select
            var chapterPanel = GO("ChapterPanel", root);
            RT(chapterPanel, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            MakeText(chapterPanel.transform, "ChapterHead",
                "C H O O S E   Y O U R   D E S C E N T", Serif, 44, Bone,
                new Vector2(0.5f, 1f), new Vector2(0f, -330f),
                new Vector2(1200f, 70f), TextAnchor.MiddleCenter);
            var chapterButtons = new Button[6];
            var chapterLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -775f + i * 310f;
                var card = GO($"ChapterCard{i + 1}", chapterPanel.transform);
                RT(card, new Vector2(0.5f, 0.5f), new Vector2(x, -60f),
                    new Vector2(280f, 400f));
                var bg = card.AddComponent<Image>();
                bg.color = new Color(0.03f, 0.03f, 0.05f, 0.82f);
                var btn = card.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                chapterButtons[i] = btn;
                var glow = MakeImage(card.transform, "Glow", null,
                    new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0f),
                    new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(288f, 408f));
                glow.transform.SetSiblingIndex(0);
                MakeText(card.transform, "Numeral", Roman(i + 1), Serif, 84,
                    new Color(Bone.r, Bone.g, Bone.b, 0.9f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -90f),
                    new Vector2(260f, 110f), TextAnchor.MiddleCenter);
                MakeImage(card.transform, "CardRule",
                    SpriteAt("Assets/Textures/UI/ScratchLine.png"),
                    new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0.8f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -168f),
                    new Vector2(180f, 16f));
                chapterLabels[i] = MakeText(card.transform, "Name",
                    Chapters[i], Serif, 27, Bone,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, -30f),
                    new Vector2(252f, 110f), TextAnchor.MiddleCenter);
                chapterLabels[i].horizontalOverflow =
                    HorizontalWrapMode.Wrap;
                var cardFx = card.AddComponent<ChapterCardFX>();
                cardFx.glow = glow;
            }
            var chapterBack = MenuItem(chapterPanel.transform, "  BACK", -360f);
            chapterPanel.SetActive(false);

            // co-op panel
            var coopPanel = Panel(root, "CoopPanel", "C O - O P");
            var address = Field(coopPanel.transform, "Address", "127.0.0.1", 90f);
            var host = MenuItem(coopPanel.transform, "  HOST  (DIRECT IP)", 10f);
            var join = MenuItem(coopPanel.transform, "  JOIN  (DIRECT IP)", -62f);
            var code = Field(coopPanel.transform, "LobbyCode", "lobby code", -150f);
            var hostOnline = MenuItem(coopPanel.transform, "  HOST ONLINE", -230f);
            var joinOnline = MenuItem(coopPanel.transform, "  JOIN ONLINE", -302f);
            var coopStatus = MakeText(coopPanel.transform, "Status",
                "online needs Unity Services link — direct IP works now",
                Sans, 20, Ash, new Vector2(0f, 0.5f), new Vector2(560f, -380f),
                new Vector2(900f, 36f));
            var coopBack = MenuItem(coopPanel.transform, "  BACK", -452f);
            coopPanel.SetActive(false);

            // settings panel
            var settingsPanel = Panel(root, "SettingsPanel", "S E T T I N G S");
            MakeText(settingsPanel.transform, "VolLabel", "MASTER VOLUME",
                Sans, 24, Bone, new Vector2(0f, 0.5f), new Vector2(300f, 80f),
                new Vector2(420f, 40f));
            var volume = StyledSlider(settingsPanel.transform, 10f);
            MakeText(settingsPanel.transform, "QualLabel", "QUALITY",
                Sans, 24, Bone, new Vector2(0f, 0.5f), new Vector2(300f, -80f),
                new Vector2(420f, 40f));
            var quality = StyledDropdown(settingsPanel.transform, -150f);
            var settingsBack = MenuItem(settingsPanel.transform, "  BACK", -280f);
            settingsPanel.SetActive(false);

            // fade + iris on top
            var fadeGo = GO("Fade", root);
            var frt = fadeGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Color.black; fadeImg.raycastTarget = false;
            var fadeGroup = fadeGo.AddComponent<CanvasGroup>();
            var iris = MakeImage(root, "Iris",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"),
                new Color(0f, 0f, 0f, 0f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900f, 900f));
            iris.gameObject.SetActive(false);

            // controller + fx
            var ctrlGo = new GameObject("MainMenuController");
            var ctrl = ctrlGo.AddComponent<MainMenuController>();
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
            ctrl.volumeSlider = volume; ctrl.qualityDropdown = quality;
            var coopGo = new GameObject("CoopNetworkManager");
            ctrl.coop = coopGo.AddComponent<CoopNetworkManager>();
            foreach (var b in new[] { chapterBack, coopBack, settingsBack })
                b.onClick.AddListener(() =>
                {
                    if (UISoundBank.Instance != null) UISoundBank.Instance.Back();
                    ctrl.BackToMain();
                });

            var fxGo = new GameObject("SpiralMenuFX");
            var fx = fxGo.AddComponent<SpiralMenuFX>();
            fx.titleText = title; fx.subtitleText = subtitle;
            fx.spiralGlyph = glyph; fx.fogA = fogA; fx.fogB = fogB;
            fx.backdrop = grad.rectTransform; fx.dust = dust;
            fx.fadeGroup = fadeGroup; fx.irisImage = iris;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Menu);
            Debug.Log("[UI] MainMenu rebuilt");
        }

        private static GameObject Panel(Transform root, string name, string head)
        {
            var p = GO(name, root);
            RT(p, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(1920f, 1080f));
            MakeText(p.transform, "Head", head, Serif, 44, Bone,
                new Vector2(0f, 0.5f), new Vector2(430f, 210f),
                new Vector2(700f, 70f));
            return p;
        }

        private static InputField Field(Transform parent, string name,
            string placeholder, float y)
        {
            var go = GO(name, parent);
            RT(go, new Vector2(0f, 0.5f), new Vector2(430f, y),
                new Vector2(460f, 52f));
            var img = go.AddComponent<Image>();
            img.color = new Color(0.02f, 0.02f, 0.03f, 0.85f);
            var field = go.AddComponent<InputField>();
            var txt = MakeText(go.transform, "Text", "", Sans, 24, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(10f, 0f),
                new Vector2(430f, 48f));
            var ph = MakeText(go.transform, "Placeholder", placeholder, Sans,
                24, Ash, new Vector2(0.5f, 0.5f), new Vector2(10f, 0f),
                new Vector2(430f, 48f));
            field.textComponent = txt; field.placeholder = ph;
            return field;
        }

        private static Slider StyledSlider(Transform parent, float y)
        {
            var go = GO("VolumeSlider", parent);
            RT(go, new Vector2(0f, 0.5f), new Vector2(430f, y),
                new Vector2(460f, 36f));
            var bg = MakeImage(go.transform, "Background", null,
                new Color(0.16f, 0.16f, 0.18f, 0.9f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 6f));
            var fillArea = GO("Fill Area", go.transform);
            RT(fillArea, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(440f, 6f));
            var fill = MakeImage(fillArea.transform, "Fill", null, Oxblood,
                new Vector2(0f, 0.5f), new Vector2(220f, 0f),
                new Vector2(440f, 6f));
            var handleArea = GO("Handle Slide Area", go.transform);
            RT(handleArea, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(440f, 36f));
            var handle = MakeImage(handleArea.transform, "Handle",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"), Bone,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            handle.raycastTarget = true;
            var slider = go.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;
            return slider;
        }

        private static Dropdown StyledDropdown(Transform parent, float y)
        {
            var go = GO("QualityDropdown", parent);
            RT(go, new Vector2(0f, 0.5f), new Vector2(430f, y),
                new Vector2(460f, 52f));
            var img = go.AddComponent<Image>();
            img.color = new Color(0.02f, 0.02f, 0.03f, 0.85f);
            var dd = go.AddComponent<Dropdown>();
            var label = MakeText(go.transform, "Label", "High", Sans, 24, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(10f, 0f),
                new Vector2(430f, 48f));
            dd.captionText = label;
            dd.options = QualitySettings.names
                .Select(n => new Dropdown.OptionData(n)).ToList();
            dd.value = QualitySettings.GetQualityLevel();
            // template
            var template = GO("Template", go.transform);
            RT(template, new Vector2(0.5f, 0f), new Vector2(0f, -90f),
                new Vector2(460f, 180f));
            var tImg = template.AddComponent<Image>();
            tImg.color = new Color(0.02f, 0.02f, 0.03f, 0.95f);
            var scroll = template.AddComponent<ScrollRect>();
            var viewport = GO("Viewport", template.transform);
            RT(viewport, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(460f, 180f));
            viewport.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            viewport.AddComponent<Mask>().showMaskGraphic = false;
            var content = GO("Content", viewport.transform);
            RT(content, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(460f, 180f));
            var item = GO("Item", content.transform);
            RT(item, new Vector2(0.5f, 1f), new Vector2(0f, -24f),
                new Vector2(460f, 48f));
            var toggle = item.AddComponent<Toggle>();
            var itemBg = MakeImage(item.transform, "Item Background", null,
                new Color(0.10f, 0.03f, 0.04f, 0.9f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 48f));
            var check = MakeImage(item.transform, "Item Checkmark", null,
                Oxblood, new Vector2(0f, 0.5f), new Vector2(18f, 0f),
                new Vector2(14f, 14f));
            var itemLabel = MakeText(item.transform, "Item Label", "Option",
                Sans, 24, Bone, new Vector2(0.5f, 0.5f),
                new Vector2(20f, 0f), new Vector2(400f, 48f));
            toggle.targetGraphic = itemBg; toggle.graphic = check;
            dd.itemText = itemLabel;
            scroll.content = content.GetComponent<RectTransform>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            dd.template = template.GetComponent<RectTransform>();
            template.SetActive(false);
            return dd;
        }

        private static void AddInGameUI()
        {
            var scene = EditorSceneManager.OpenScene(Testbed, OpenSceneMode.Single);
            var old = GameObject.Find("InGameUI");
            if (old != null) Object.DestroyImmediate(old);
            var oldBank = GameObject.Find("UISoundBank");
            if (oldBank == null)
            {
                var bankGo = new GameObject("UISoundBank");
                var bank = bankGo.AddComponent<UISoundBank>();
                bank.hover = Clip("Assets/Audio/UI/UI_Hover.wav");
                bank.select = Clip("Assets/Audio/UI/UI_Select.wav");
                bank.back = Clip("Assets/Audio/UI/UI_Back.wav");
                bank.sting = Clip("Assets/Audio/UI/HorrorSting.wav");
                bank.unlock = Clip("Assets/Audio/UI/ChapterUnlock.wav");
                bank.pauseOpen = Clip("Assets/Audio/UI/UI_PauseOpen.wav");
                bank.pauseClose = Clip("Assets/Audio/UI/UI_PauseClose.wav");
                bank.checkpoint = Clip("Assets/Audio/UI/CheckpointWhisper.wav");
                bank.deathToll = Clip("Assets/Audio/UI/DeathToll.wav");
                bank.secret = Clip("Assets/Audio/UI/SecretToast.wav");
                bank.menuDrone = Clip("Assets/Audio/Ambience/MenuDrone.wav");
            }
            var canvasGo = new GameObject("InGameUI", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1.2f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            Transform root = canvasGo.transform;
            var ui = canvasGo.AddComponent<InGameUI>();

            CanvasGroup Group(string name)
            {
                var go = GO(name, root);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var g = go.AddComponent<CanvasGroup>();
                g.alpha = 0f; g.blocksRaycasts = false;
                return g;
            }

            ui.promptGroup = Group("Prompt");
            MakeImage(ui.promptGroup.transform, "PromptBg", null,
                new Color(0.01f, 0.01f, 0.02f, 0.34f),
                new Vector2(0.5f, 0f), new Vector2(0f, 130f),
                new Vector2(560f, 64f));
            ui.promptText = MakeText(ui.promptGroup.transform, "PromptText",
                "[E]  take the lantern", Sans, 27, Bone,
                new Vector2(0.5f, 0f), new Vector2(0f, 130f),
                new Vector2(560f, 64f), TextAnchor.MiddleCenter);

            ui.pingGroup = Group("Ping");
            var ring = MakeImage(ui.pingGroup.transform, "Ring",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"),
                new Color(Bone.r, Bone.g, Bone.b, 0.9f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f));
            ui.pingRing = ring.rectTransform;

            ui.whisperGroup = Group("Whisper");
            ui.whisperText = MakeText(ui.whisperGroup.transform, "WhisperText",
                "", Serif, 30, new Color(Bone.r, Bone.g, Bone.b, 0.85f),
                new Vector2(0.5f, 0f), new Vector2(0f, 84f),
                new Vector2(1100f, 50f), TextAnchor.MiddleCenter);

            ui.deathGroup = Group("Death");
            MakeImage(ui.deathGroup.transform, "DeathBg", null,
                new Color(0.005f, 0.005f, 0.01f, 0.96f),
                new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(2100f, 1200f));
            MakeImage(ui.deathGroup.transform, "DeathGlyph",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"),
                new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0.8f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 130f),
                new Vector2(170f, 170f));
            ui.deathText = MakeText(ui.deathGroup.transform, "DeathText",
                "S P I R A L", Serif, 92, Bone,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -60f),
                new Vector2(1100f, 130f), TextAnchor.MiddleCenter);

            ui.chapterGroup = Group("ChapterCard");
            MakeImage(ui.chapterGroup.transform, "CardBg", null,
                new Color(0.005f, 0.005f, 0.01f, 0.72f),
                new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(2100f, 1200f));
            ui.chapterKicker = MakeText(ui.chapterGroup.transform, "Kicker",
                "", Sans, 30, Ash, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 90f), new Vector2(1200f, 50f),
                TextAnchor.MiddleCenter);
            ui.chapterTitle = MakeText(ui.chapterGroup.transform, "Title",
                "", Serif, 76, Bone, new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(1500f, 110f),
                TextAnchor.MiddleCenter);
            MakeImage(ui.chapterGroup.transform, "CardRule",
                SpriteAt("Assets/Textures/UI/ScratchLine.png"),
                new Color(Oxblood.r, Oxblood.g, Oxblood.b, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -92f),
                new Vector2(520f, 20f));

            ui.secretGroup = Group("Secret");
            MakeImage(ui.secretGroup.transform, "SecretBg", null,
                new Color(0.01f, 0.01f, 0.02f, 0.7f),
                new Vector2(1f, 1f), new Vector2(-330f, -90f),
                new Vector2(600f, 84f));
            ui.secretText = MakeText(ui.secretGroup.transform, "SecretText",
                "", Serif, 27, Bone, new Vector2(1f, 1f),
                new Vector2(-330f, -90f), new Vector2(560f, 84f),
                TextAnchor.MiddleCenter);

            ui.loadingGroup = Group("Loading");
            MakeImage(ui.loadingGroup.transform, "LoadBg", null,
                new Color(0.005f, 0.005f, 0.01f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(2100f, 1200f));
            ui.loadingSpiral = MakeImage(ui.loadingGroup.transform, "Spiral",
                SpriteAt("Assets/Textures/UI/SpiralGlyph.png"), Bone,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 70f),
                new Vector2(190f, 190f));
            ui.loadingTip = MakeText(ui.loadingGroup.transform, "Tip", "",
                Serif, 28, Ash, new Vector2(0.5f, 0.5f),
                new Vector2(0f, -120f), new Vector2(1300f, 50f),
                TextAnchor.MiddleCenter);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Testbed);
            Debug.Log("[UI] InGameUI added to Testbed");
        }


        private static Bounds RendererBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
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

        private static void SetWrap(Texture2D t)
        {
            if (t == null) return;
            var imp = AssetImporter.GetAtPath(
                AssetDatabase.GetAssetPath(t)) as TextureImporter;
            if (imp != null && imp.wrapMode != TextureWrapMode.Repeat)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
        }

        private static string Roman(int n) =>
            new[] { "I", "II", "III", "IV", "V", "VI" }[n - 1];

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }
    }
}
