using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>UI v8 EXACT reference match (Zeyad: copy paste as
    /// the photo). Clean-plate ref backdrops (interactive text
    /// inpainted out, titles kept baked = pixel exact) + live UI
    /// at measured ref coordinates + parallax/fog/dust/eye-glow/
    /// house-flicker/marker gaze-light life. Human grain baked
    /// into plates, uneven sway in RefMenuFX.</summary>
    public static class UIV8ExactBuilder
    {
        // image px (2048x1152) -> canvas (1920x1080, center origin)
        private static Vector2 P(float px, float py) => new Vector2(
            (px / 2048f - 0.5f) * 1920f, (0.5f - py / 1152f) * 1080f);

        [MenuItem("SPIRAL/UI V8 Exact Ref Menu")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var ctrl = Object.FindFirstObjectByType<MainMenuController>();
            var canvas = GameObject.Find("Canvas");
            if (ctrl == null || canvas == null)
            { Debug.LogError("[UI8] ctrl/canvas missing"); return; }
            var serif = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/LiberationSerif-Regular.ttf");
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/SoftGlow.png");
            var glyphTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/UI/SpiralGlyph.png");

            foreach (var n in new[] { "RefMainPlate", "RefChapterPlate",
                         "RefEyeL", "RefEyeR", "RefHouseGlow",
                         "RefMarkerGlow", "RefChapterSelector" })
            {
                var old = canvas.transform.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            // ---- plates (oversized for parallax sway)
            var mainPlate = Plate(canvas.transform, "RefMainPlate",
                "Assets/Textures/UI/RefMainMenuPlate.png");
            var chapPlate = Plate(canvas.transform, "RefChapterPlate",
                "Assets/Textures/UI/RefChapterPlate.png");
            chapPlate.SetActive(false);
            mainPlate.transform.SetSiblingIndex(0);
            chapPlate.transform.SetSiblingIndex(1);
            // fog/dust above plates, below panels
            int idx = 2;
            foreach (var n in new[] { "FogA", "FogB", "DustMotes" })
            {
                var f = canvas.transform.Find(n);
                if (f != null) f.SetSiblingIndex(idx++);
            }

            // ---- glows (main)
            var eyeL = Glow(canvas.transform, "RefEyeL", glowTex,
                P(1065, 255), new Vector2(30, 30));
            var eyeR = Glow(canvas.transform, "RefEyeR", glowTex,
                P(1155, 285), new Vector2(30, 30));
            var house = Glow(canvas.transform, "RefHouseGlow", glowTex,
                P(1090, 565), new Vector2(420, 560));

            // ---- main menu items at ref positions
            var items = new[] { ctrl.continueButton, ctrl.newGameButton,
                ctrl.soloButton, ctrl.coopButton, ctrl.settingsButton,
                ctrl.quitButton };
            float[] itemY = { 445, 495, 545, 595, 645, 692 };
            var rts = new RectTransform[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var rt = items[i].GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = P(150, itemY[i]);
                rt.sizeDelta = new Vector2(360f, 48f);
                rts[i] = rt;
                var label = items[i].GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.font = serif; label.fontSize = 27;
                    label.text = new[] { "Continue", "New Game",
                        "Singleplayer", "Multiplayer", "Settings",
                        "Quit" }[i];
                    label.alignment = TextAnchor.MiddleLeft;
                    label.color = new Color(0.88f, 0.84f, 0.76f, 0.9f);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = Vector2.zero;
                    label.rectTransform.offsetMax = Vector2.zero;
                }
                var fx = items[i].GetComponent<MenuItemFX3>();
                if (fx != null)
                { fx.dimAlpha = 0.82f; fx.selectedScale = 1.04f; }
                var img = items[i].GetComponent<Image>();
                if (img != null) img.color = Color.clear;
            }
            // selector glyph at Continue (ref px 105,438)
            var panel = ctrl.mainPanel.transform;
            var sel = panel.Find("SpiralSelector");
            if (sel != null)
            {
                var srt = sel.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                // panel-local: panel is full-screen centered
                srt.anchoredPosition = P(105, 438);
                srt.sizeDelta = new Vector2(58f, 58f);
                var sfx = sel.GetComponent<MenuSelectorFX>();
                if (sfx != null) { sfx.glyph = srt; sfx.items = rts; }
            }
            // baked title in plate: clear live title texts
            if (ctrl.titleGroup != null)
                foreach (var t in ctrl.titleGroup
                             .GetComponentsInChildren<Text>(true))
                    t.text = "";

            // ---- chapter select at ref positions
            float[] labX = { 318, 583, 872, 1160, 1450, 1735 };
            float[] labY = { 640, 700, 745, 745, 700, 640 };
            float[] markX = { 305, 583, 855, 1175, 1450, 1735 };
            float[] markY = { 855, 895, 935, 935, 895, 855 };
            var markerPos = new Vector2[6];
            var selectorPos = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                markerPos[i] = P(markX[i], markY[i]);
                selectorPos[i] = P(markX[i] + 105, markY[i] - 15);
                if (ctrl.chapterLabels != null &&
                    i < ctrl.chapterLabels.Length &&
                    ctrl.chapterLabels[i] != null)
                {
                    var lt = ctrl.chapterLabels[i];
                    lt.font = serif; lt.fontSize = 31;
                    lt.alignment = TextAnchor.MiddleCenter;
                    lt.lineSpacing = 1.08f;
                    var lrt = lt.rectTransform;
                    lrt.anchorMin = lrt.anchorMax =
                        new Vector2(0.5f, 0.5f);
                    lrt.pivot = new Vector2(0.5f, 0.5f);
                    lrt.anchoredPosition = P(labX[i], labY[i]);
                    lrt.sizeDelta = new Vector2(320f, 130f);
                }
                if (ctrl.chapterButtons != null &&
                    i < ctrl.chapterButtons.Length &&
                    ctrl.chapterButtons[i] != null)
                {
                    var brt = ctrl.chapterButtons[i]
                        .GetComponent<RectTransform>();
                    brt.anchorMin = brt.anchorMax =
                        new Vector2(0.5f, 0.5f);
                    brt.pivot = new Vector2(0.5f, 0.5f);
                    brt.anchoredPosition = markerPos[i];
                    brt.sizeDelta = new Vector2(190f, 280f);
                    var bimg = ctrl.chapterButtons[i]
                        .GetComponent<Image>();
                    if (bimg != null) bimg.color = Color.clear;
                }
            }
            // baked chapter title: clear live texts in chapter panel
            // except chapter labels + Back
            if (ctrl.chapterPanel != null)
                foreach (var t in ctrl.chapterPanel
                             .GetComponentsInChildren<Text>(true))
                {
                    bool isLabel = false;
                    if (ctrl.chapterLabels != null)
                        foreach (var l in ctrl.chapterLabels)
                            if (l == t) isLabel = true;
                    if (!isLabel && t.text != "Back" &&
                        !t.text.Contains("Back"))
                        t.text = "";
                }
            var markerGlow = Glow(canvas.transform, "RefMarkerGlow",
                glowTex, markerPos[0], new Vector2(300, 340));
            var chapSel = new GameObject("RefChapterSelector",
                typeof(RectTransform), typeof(RawImage));
            chapSel.transform.SetParent(canvas.transform, false);
            var csrt = chapSel.GetComponent<RectTransform>();
            csrt.anchorMin = csrt.anchorMax = new Vector2(0.5f, 0.5f);
            csrt.anchoredPosition = selectorPos[0];
            csrt.sizeDelta = new Vector2(64f, 64f);
            var craw = chapSel.GetComponent<RawImage>();
            craw.texture = glyphTex;
            craw.color = new Color(1f, 0.78f, 0.45f, 0.95f);
            craw.raycastTarget = false;
            markerGlow.gameObject.SetActive(false);
            chapSel.SetActive(false);


            // chapter UI container (full-screen, exact coords)
            var chapUI = canvas.transform.Find("ChapterUI");
            if (chapUI == null)
            {
                var cgo = new GameObject("ChapterUI",
                    typeof(RectTransform));
                cgo.transform.SetParent(canvas.transform, false);
                var crt = cgo.GetComponent<RectTransform>();
                crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
                crt.offsetMin = crt.offsetMax = Vector2.zero;
                chapUI = cgo.transform;
            }
            if (ctrl.chapterLabels != null)
                foreach (var l in ctrl.chapterLabels)
                    if (l != null) l.transform.SetParent(chapUI, false);
            if (ctrl.chapterButtons != null)
                foreach (var b in ctrl.chapterButtons)
                    if (b != null) b.transform.SetParent(chapUI, false);
            // re-apply exact positions after reparent
            for (int i = 0; i < 6; i++)
            {
                if (ctrl.chapterLabels != null &&
                    i < ctrl.chapterLabels.Length &&
                    ctrl.chapterLabels[i] != null)
                    ctrl.chapterLabels[i].rectTransform
                        .anchoredPosition = P(labX[i], labY[i]);
                if (ctrl.chapterButtons != null &&
                    i < ctrl.chapterButtons.Length &&
                    ctrl.chapterButtons[i] != null)
                    ctrl.chapterButtons[i]
                        .GetComponent<RectTransform>()
                        .anchoredPosition = markerPos[i];
            }
            chapUI.gameObject.SetActive(false);
            // hide leftover decorative images in chapter panel
            if (ctrl.chapterPanel != null)
                foreach (var img in ctrl.chapterPanel
                             .GetComponentsInChildren<Image>(true))
                    if (img.GetComponentInParent<Button>() == null)
                        img.enabled = false;
            var vig = canvas.transform.Find("Vignette");
            if (vig != null)
            {
                var vraw = vig.GetComponent<RawImage>();
                if (vraw != null)
                { var c = vraw.color; c.a *= 0.45f; vraw.color = c; }
                var vimg = vig.GetComponent<Image>();
                if (vimg != null)
                { var c = vimg.color; c.a *= 0.45f; vimg.color = c; }
            }
            // ---- FX wiring: two instances (main / chapter)
            var fxMain = mainPlate.AddComponent<RefMenuFX>();
            fxMain.plate = mainPlate.GetComponent<RectTransform>();
            fxMain.eyeGlowL = eyeL; fxMain.eyeGlowR = eyeR;
            fxMain.houseGlow = house; fxMain.chapterMode = false;
            var fxChap = chapPlate.AddComponent<RefMenuFX>();
            fxChap.plate = chapPlate.GetComponent<RectTransform>();
            fxChap.chapterMode = true;
            fxChap.chapterSelector = csrt;
            fxChap.markerGlow = markerGlow;
            fxChap.markerPos = markerPos;
            fxChap.selectorPos = selectorPos;
            fxChap.chapterLabels = ctrl.chapterLabels;
            // chapter plate toggles its glow/selector children state
            // via controller backdrop switching; keep them parented
            // to canvas but synced in recorder/game by SetActive
            // calls in ShowImmediate patch below (backdrop objects).
            if (ctrl.chapterButtons != null)
                for (int i = 0; i < ctrl.chapterButtons.Length; i++)
                {
                    if (ctrl.chapterButtons[i] == null) continue;
                    var hov = ctrl.chapterButtons[i]
                        .GetComponent<ChapterHover>() ??
                        ctrl.chapterButtons[i].gameObject
                            .AddComponent<ChapterHover>();
                    hov.fx = fxChap; hov.index = i;
                }

            // controller backdrop switching drives plates
            ctrl.mainBackdrop = mainPlate;
            ctrl.chapterBackdrop = chapPlate;
            EditorUtility.SetDirty(ctrl);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,
                "Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[UI8] exact ref menu built");
        }

        private static GameObject Plate(Transform parent, string name,
            string texPath)
        {
            var go = new GameObject(name, typeof(RectTransform),
                typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1920f * 1.045f, 1080f * 1.045f);
            var raw = go.GetComponent<RawImage>();
            raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            raw.color = Color.white;
            raw.raycastTarget = false;
            return go;
        }

        private static RawImage Glow(Transform parent, string name,
            Texture2D tex, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform),
                typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var raw = go.GetComponent<RawImage>();
            raw.texture = tex;
            raw.color = new Color(1f, 0.66f, 0.30f, 0.5f);
            raw.raycastTarget = false;
            return raw;
        }
    }
}
