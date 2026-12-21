using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Spiral.Editor
{
    public static class SkinToolsAttach
    {
        [MenuItem("SPIRAL/Skin Tools Attach")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SkinSelect.unity", OpenSceneMode.Single);
            Attach("Mira_Real3D", "Assets/Models/Core/CORE_Tool_BowArrow.fbx", "SkinBow", 0.55f);
            Attach("Ren_Real3D", "Assets/Models/Core/CORE_Tool_Wrench.fbx", "SkinWrench", 0.30f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Skin] tools attached");
            EditorApplication.Exit(0);
        }
        private static void Attach(string rootName, string path, string toolName, float target)
        {
            var root = GameObject.Find(rootName);
            Transform hand = null;
            foreach (var a in root.GetComponentsInChildren<Animator>(true))
                if (a.gameObject.activeInHierarchy && a.isHuman)
                    hand = a.GetBoneTransform(HumanBodyBones.RightHand) ?? hand;
            if (hand == null)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if ((t.name == "RightHand" || t.name == "hand_r") && t.gameObject.activeInHierarchy) hand = t;
            if (hand == null) hand = root.transform;
            Debug.Log($"[Skin] {toolName} hand={hand.name} pos={hand.position}");
            Transform old = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == toolName) old = t;
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var wrap = new GameObject(toolName);
            wrap.transform.SetParent(hand, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, wrap.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (toolName == "SkinBow")
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.32f, 0.18f, 0.09f);
                if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SkinBow.mat") == null) AssetDatabase.CreateAsset(mat, "Assets/Materials/SkinBow.mat"); else mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SkinBow.mat");
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            }
            // normalize: bounds center -> hand, max dimension -> target metres
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float k = target / Mathf.Max(max, 0.0001f);
            wrap.transform.localScale = Vector3.one * k;
            inst.transform.position -= (b.center - hand.position);
            // recenter after scale: shift so bounds center sits at hand + slight forward
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            inst.transform.position += (hand.position + (toolName == "SkinBow" ? new Vector3(-0.10f, -0.05f, -0.10f) : new Vector3(-0.14f, -0.06f, -0.18f)) - b.center);
            wrap.transform.rotation = toolName == "SkinBow" ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, 0f, 35f);
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Debug.Log($"[Skin] {toolName} bounds={b.center} size={b.size} hand={hand.position}");
        }
    }
}
