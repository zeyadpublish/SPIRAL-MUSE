using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>Skin select EXACT ref REF_SkinSelect_Hero.png:
    /// clean-plate backdrop (shrine frames, spiral house, boss eyes,
    /// baked title/names/Back), real 3D HERO Mira/Ren idle inside
    /// frames, Mira warm light + spiral glyph, Ren right.</summary>
    public static class HeroSkinSelect
    {
        [MenuItem("SPIRAL/HERO Skin Select Exact")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/SkinSelect.unity", OpenSceneMode.Single);

            // backdrop = exact reference plate, no overscan offset
            var plate = GameObject.Find("RefForestPlate");
            if (plate != null)
            {
                var raw = plate.GetComponent<RawImage>();
                raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Textures/UI/RefSkinSelectPlate.png");
                raw.color = Color.white;
                var rt = plate.GetComponent<RectTransform>();
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            // plate already has ground/forest: hide 3D set dressing
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
                if (t.name.StartsWith("DirtFloor") ||
                    t.name.StartsWith("Pine_"))
                    t.gameObject.SetActive(false);
            // baked text is exact: hide live labels (keep glyph)
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
                if (t.name.StartsWith("Label_"))
                    t.gameObject.SetActive(false);

            PlaceHero("Mira_Real3D", "Mira", new Vector3(-1.02f, -0.12f, 0f), 172f);
            PlaceHero("Ren_Real3D", "Ren", new Vector3(1.06f, -0.12f, 0f), 188f);

            // glyph at ref position beside Mira / mirrored for Ren
            var ctrl = Object.FindFirstObjectByType<SkinSelectController>();
            if (ctrl != null && ctrl.glyph != null)
            {
                ctrl.glyphMira = new Vector2(-298f, -54f);
                ctrl.glyphRen = new Vector2(298f, -54f);
                ctrl.glyph.anchoredPosition = ctrl.glyphMira;
                ctrl.glyph.sizeDelta = new Vector2(110f, 110f);
                EditorUtility.SetDirty(ctrl);
            }
            // warm key on Mira, cooler on Ren, aimed at new positions
            AimLight("MiraKey", new Vector3(-1.9f, 1.8f, -1.9f),
                new Vector3(-1.02f, 0.45f, 0f), new Color(1f, 0.76f, 0.48f), 20f);
            AimLight("RenKey", new Vector3(1.9f, 1.8f, -1.9f),
                new Vector3(1.06f, 0.45f, 0f), new Color(0.78f, 0.88f, 0.92f), 9f);
            AimLight("MiraRim", new Vector3(-1.6f, 1.4f, 1.6f),
                new Vector3(-1.02f, 0.5f, 0f), new Color(1f, 0.62f, 0.28f), 30f);
            AimLight("RenRim", new Vector3(1.6f, 1.4f, 1.6f),
                new Vector3(1.06f, 0.5f, 0f), new Color(0.35f, 0.75f, 0.85f), 8f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("HERO_SKINSELECT_DONE");
        }

        private static void AimLight(string name, Vector3 pos, Vector3 look,
            Color color, float intensity)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            go.transform.LookAt(look);
            var l = go.GetComponent<Light>();
            if (l != null) { l.color = color; l.intensity = intensity; }
        }

        private static void PlaceHero(string rootName, string n,
            Vector3 pos, float yaw)
        {
            var root = GameObject.Find(rootName);
            if (root == null) { Debug.LogError("HERO skin missing " + rootName); return; }
            RuntimeAnimatorController ctrl = null;
            foreach (var a in root.GetComponentsInChildren<Animator>(true))
            {
                if (a.runtimeAnimatorController != null)
                    ctrl = a.runtimeAnimatorController;
                var t = a.transform;
                while (t.parent != null && t.parent != root.transform)
                    t = t.parent;
                if (t != root.transform) t.gameObject.SetActive(false);
            }
            foreach (Transform child in root.transform)
            {
                if (child.name == "HeroModel")
                    Object.DestroyImmediate(child.gameObject);
                else child.gameObject.SetActive(false);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/CharactersHero/HERO_{n}.fbx");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(
                model, root.transform);
            inst.name = "HeroModel";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 0.42f;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                $"Assets/Materials/HERO_{n}.mat");
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var p in anim.parameters)
                {
                    if (p.name == "Speed" || p.name == "VerticalSpeed")
                        anim.SetFloat(p.name, 0f);
                    if (p.name == "Grounded") anim.SetBool(p.name, true);
                    if (p.name == "Crouch") anim.SetBool(p.name, false);
                }
                Debug.Log($"HERO skin {n} human={anim.isHuman}");
            }
            foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (var cc in root.GetComponentsInChildren<CharacterController>(true))
                Object.DestroyImmediate(cc);
            foreach (var mb in root.GetComponents<MonoBehaviour>())
                Object.DestroyImmediate(mb);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localScale = Vector3.one * 1.32f;
        }
    }
}
