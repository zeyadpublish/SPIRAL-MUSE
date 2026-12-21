using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// HERO Mira/Ren (CGTrader AI, approved by Zeyad): decimated 595k->30k,
// fitted mixamorig armature + auto weights in Blender. FBX height 1.80m,
// prefab scale 0.42 -> 0.756m miniature in game.
namespace Spiral.Editor
{
    public static class HeroCharSwap
    {
        private const float Scale = 0.42f;

        [MenuItem("SPIRAL/Swap HERO Characters")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            foreach (var n in new[] { "Mira", "Ren" })
            {
                SetupImport(n);
                MakeMaterial(n);
            }
            SwapPrefab("Assets/Prefabs/ArcherPlayer.prefab", "Mira", "BowVisual", "mixamorig:LeftHand");
            SwapPrefab("Assets/Prefabs/TinkererPlayer.prefab", "Ren", "WrenchVisual", "mixamorig:RightHand");
            SwapSceneCharacters("Assets/Scenes/Opening.unity");
            HeroSkinSelect.Run();
            AssetDatabase.SaveAssets();
            Debug.Log("HERO_SWAP_DONE");
        }

        private static string ModelPath(string n) => $"Assets/Models/CharactersHero/HERO_{n}.fbx";
        private static string MatPath(string n) => $"Assets/Materials/HERO_{n}.mat";

        private static void SetupImport(string n)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath(n));
            if (imp == null) { Debug.LogError("HERO missing " + ModelPath(n)); return; }
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.SaveAndReimport();
            foreach (var kind in new[] { "texture_0", "texture_0_normal", "texture_0_roughness" })
            {
                var p = $"Assets/Textures/CharactersHero/HERO_{n}_{kind}.png";
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                if (ti == null) continue;
                if (kind.Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
        }

        private static void MakeMaterial(string n)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath(n));
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MatPath(n));
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Textures/CharactersHero/HERO_{n}_texture_0.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Textures/CharactersHero/HERO_{n}_texture_0_normal.png"));
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetColor("_BaseColor", new Color(1.35f, 1.35f, 1.35f, 1f));
            EditorUtility.SetDirty(mat);
        }

        private static GameObject InstantiateHero(string n, Transform parent)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(n));
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            inst.name = "HeroModel";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * Scale;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath(n));
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            return inst;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void SwapPrefab(string prefabPath, string n, string toolName, string handBone)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            RuntimeAnimatorController ctrl = null;
            foreach (var a in root.GetComponentsInChildren<Animator>(true))
            {
                if (a.runtimeAnimatorController != null) ctrl = a.runtimeAnimatorController;
                // deactivate old model roots (direct children holding animators)
                var t = a.transform;
                while (t.parent != null && t.parent != root.transform) t = t.parent;
                if (t != root.transform) t.gameObject.SetActive(false);
            }
            var old = FindDeep(root.transform, "HeroModel");
            var keepTool = FindDeep(root.transform, toolName);
            if (keepTool != null) keepTool.SetParent(root.transform, true);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var inst = InstantiateHero(n, root.transform);
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                Debug.Log($"HERO {n} avatar human={anim.isHuman} valid={anim.avatar != null && anim.avatar.isValid}");
            }
            // reparent tool visual to hero hand
            var tool = FindDeep(root.transform, toolName);
            var hand = FindDeep(inst.transform, handBone);
            if (tool != null && hand != null)
            {
                var worldScale = tool.lossyScale;
                tool.SetParent(hand, false);
                tool.localPosition = Vector3.zero;
                tool.localRotation = Quaternion.identity;
                var hs = hand.lossyScale;
                float shrink = toolName == "BowVisual" ? 0.6f : 1f;
                tool.localScale = new Vector3(
                    shrink * worldScale.x / Mathf.Max(0.0001f, hs.x),
                    shrink * worldScale.y / Mathf.Max(0.0001f, hs.y),
                    shrink * worldScale.z / Mathf.Max(0.0001f, hs.z));
                Debug.Log($"HERO {n} tool {toolName} -> {handBone}");
            }
            else if (toolName == "BowVisual" && hand != null)
            {
                // bow was destroyed with previous HeroModel: recreate
                var bowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Models/Core/CORE_Tool_BowArrow.fbx");
                var bow = (GameObject)PrefabUtility.InstantiatePrefab(bowPrefab, hand);
                bow.name = "BowVisual";
                bow.transform.localPosition = Vector3.zero;
                bow.transform.localRotation = Quaternion.identity;
                bow.transform.localScale = Vector3.one * 0.25f;
                Debug.Log("HERO Mira bow recreated in LeftHand");
            }
            else Debug.LogWarning($"HERO {n} tool/hand missing tool={tool != null} hand={hand != null}");
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("HERO_SWAPPED " + prefabPath);
        }

        // Opening / SkinSelect hold baked model instances, not prefab refs.
        private static void SwapSceneCharacters(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var (objName, n) in new[] { ("Mira", "Mira"), ("Ren", "Ren"),
                                                  ("Mira_Real3D", "Mira"), ("Ren_Real3D", "Ren") })
            {
                var go = GameObject.Find(objName);
                if (go == null) continue;
                // prefab instances of player prefabs update via SwapPrefab
                var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
                if (src != null && AssetDatabase.GetAssetPath(src).Contains("/Prefabs/")) continue;
                if (FindDeep(go.transform, "HeroModel") != null) continue;
                RuntimeAnimatorController ctrl = null;
                foreach (var a in go.GetComponentsInChildren<Animator>(true))
                    if (a.runtimeAnimatorController != null) ctrl = a.runtimeAnimatorController;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                var inst = InstantiateHero(n, go.transform);
                // scene instances may already be scaled; hero FBX 1.8m at
                // Scale=0.756m, compensate parent scale to keep that height
                var ps = go.transform.lossyScale.y;
                if (ps > 0.001f) inst.transform.localScale = Vector3.one * (Scale / ps);
                var anim = inst.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                    anim.applyRootMotion = false;
                }
                Debug.Log($"HERO scene {scenePath} {objName} swapped");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
