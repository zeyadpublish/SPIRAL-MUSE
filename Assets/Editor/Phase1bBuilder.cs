using System.Collections.Generic;
using System.IO;
using Spiral.CameraRig;
using Spiral.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1b: extract FBX embedded textures/materials and assign URP Lit
    /// _BaseMap, build Archer AnimatorController from her Sketchfab clips,
    /// wire Testbed (weighted controller + spline diorama camera), capture
    /// textured screenshot. Sketchfab-only; no procedural animation.
    /// </summary>
    public static class Phase1bBuilder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";
        private const string ModelsDir = "Assets/Models/Core";

        [MenuItem("SPIRAL/Phase1b All (Textures+Animator+Wire+Capture)")]
        public static void All()
        {
            ExtractAllTextures();
            TestbedBuilder.Build();
            BuildArcherAnimator();
            WireTestbed();
            CaptureTextured();
            TestbedBuilder.AuditTestbed();
            Debug.Log("[Phase1b] All done.");
        }

        // ---------------- 1. Texture / material extraction ----------------
        public static void ExtractAllTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx")) continue;
                string id = Path.GetFileNameWithoutExtension(path);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                string texDir = $"Assets/Textures/{id}";
                string matDir = $"Assets/Materials/{id}";
                Directory.CreateDirectory(texDir);
                Directory.CreateDirectory(matDir);

                bool extractedTex = false;
                try { extractedTex = importer.ExtractTextures(texDir); }
                catch (System.Exception e) { Debug.LogWarning($"[Phase1b] {id} ExtractTextures: {e.Message}"); }

                // Extract material sub-assets so _BaseMap edits persist.
                var subMats = new List<Material>();
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (a is Material m) subMats.Add(m);
                foreach (var m in subMats)
                {
                    string matPath = $"{matDir}/{Sanitize(m.name)}.mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) continue;
                    try { AssetDatabase.ExtractAsset(m, matPath); }
                    catch (System.Exception e) { Debug.LogWarning($"[Phase1b] {id} ExtractAsset {m.name}: {e.Message}"); }
                }
                AssetDatabase.Refresh();
                importer.SaveAndReimport();

                // Downscale >2K extracted textures via importer settings.
                var textures = new List<Texture2D>();
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
                {
                    string tp = AssetDatabase.GUIDToAssetPath(g);
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                    if (tex == null) continue;
                    textures.Add(tex);
                    if (tex.width > 2048 || tex.height > 2048)
                    {
                        var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                        if (ti != null && ti.maxTextureSize > 2048)
                        {
                            ti.maxTextureSize = 2048;
                            ti.SaveAndReimport();
                        }
                    }
                }

                // Assign _BaseMap on extracted materials (name match, else
                // single-texture fallback). Flat-color models keep colors.
                int assigned = 0;
                var mats = new List<Material>();
                foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { matDir }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                    if (m != null) mats.Add(m);
                }
                foreach (var m in mats)
                {
                    Texture2D best = null;
                    string mn = m.name.ToLowerInvariant();
                    foreach (var tex in textures)
                    {
                        string tn = tex.name.ToLowerInvariant();
                        if (mn.Contains(tn) || tn.Contains(mn)) { best = tex; break; }
                    }
                    if (best == null && textures.Count == 1) best = textures[0];
                    if (best != null)
                    {
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", best);
                        m.mainTexture = best;
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor", Color.black);
                            m.DisableKeyword("_EMISSION");
                        }
                        EditorUtility.SetDirty(m);
                        assigned++;
                    }
                }
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase1b] {id}: extractTextures={extractedTex} textures={textures.Count} " +
                    $"[{string.Join(",", textures.ConvertAll(t => t.name + " " + t.width + "x" + t.height))}] " +
                    $"materials={mats.Count} baseMapAssigned={assigned}");
            }
        }

        /// <summary>
        /// Assign Blender-exported &lt;Material&gt;_basecolor.png textures
        /// (Assets/Textures/&lt;id&gt;/) to extracted materials. Unity's
        /// ExtractTextures writes extensionless Image_N files for Blender
        /// FBX, which never import as Texture2D — hence the Blender export.
        /// </summary>
        public static void AssignBaseColorTextures()
        {
            AssetDatabase.Refresh();
            foreach (var dir in Directory.GetDirectories("Assets/Materials"))
            {
                string id = Path.GetFileName(dir);
                string texDir = $"Assets/Textures/{id}";
                if (!Directory.Exists(texDir)) continue;
                var texByMat = new Dictionary<string, Texture2D>();
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
                {
                    string tp = AssetDatabase.GUIDToAssetPath(g);
                    string fn = Path.GetFileNameWithoutExtension(tp);
                    if (!fn.EndsWith("_basecolor")) continue;
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                    if (tex != null) texByMat[Sanitize(fn.Substring(0, fn.Length - 10))] = tex;
                }
                int assigned = 0, total = 0;
                foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { dir }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                    if (m == null) continue;
                    total++;
                    // FBX imports often carry metallic=1, which renders
                    // black with no reflection probe. Matte horror look:
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
                    EditorUtility.SetDirty(m);
                    if (texByMat.TryGetValue(Sanitize(m.name), out var tex))
                    {
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                        m.mainTexture = tex;
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor", Color.black);
                            m.DisableKeyword("_EMISSION");
                        }
                        EditorUtility.SetDirty(m);
                        assigned++;
                    }
                }
                Debug.Log($"[Phase1b] AssignBaseColor {id}: {assigned}/{total} materials textured");
            }
            AssetDatabase.SaveAssets();
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        // ---------------- 2. Archer AnimatorController ----------------
        public static void BuildArcherAnimator()
        {
            string fbx = $"{ModelsDir}/CORE_Char_Archer.fbx";
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer != null)
            {
                var clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
                foreach (var c in clips)
                {
                    string n = c.name.ToLowerInvariant();
                    if (n.Contains("idle") || n.Contains("walk") || n.Contains("run") ||
                        n.Contains("crouch") || n.Contains("prone"))
                        c.loopTime = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            var found = new Dictionary<string, AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (a is AnimationClip clip && !clip.name.StartsWith("__preview"))
                {
                    string n = clip.name.ToLowerInvariant();
                    foreach (var key in new[] { "idle", "walk", "run", "crouch", "prone" })
                        if (n.Contains(key) && !found.ContainsKey(key)) found[key] = clip;
                    Debug.Log($"[Phase1b] Archer clip: {clip.name} len={clip.length:F2}s loop={clip.isLooping}");
                }
            }

            Directory.CreateDirectory("Assets/Animations");
            const string ctrlPath = "Assets/Animations/Archer.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            if (found.TryGetValue("idle", out var idle)) tree.AddChild(idle, 0f);
            if (found.TryGetValue("walk", out var walk)) tree.AddChild(walk, 1.15f);
            if (found.TryGetValue("run", out var run)) tree.AddChild(run, 2.3f);
            loco.motion = tree;
            sm.defaultState = loco;

            if (found.TryGetValue("crouch", out var crouchClip))
            {
                var crouchState = sm.AddState("Crouch");
                crouchState.motion = crouchClip;
                var toCrouch = sm.AddAnyStateTransition(crouchState);
                toCrouch.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
                toCrouch.duration = 0.15f;
                toCrouch.canTransitionToSelf = false;
                var toLoco = crouchState.AddTransition(loco);
                toLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
                toLoco.duration = 0.15f;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase1b] Archer.controller built, clips found: {string.Join(",", found.Keys)}");
        }

        // ---------------- 3. Wire Testbed ----------------
        public static void WireTestbed()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");
            var camGo = GameObject.Find("Main Camera");
            var railGo = GameObject.Find("CameraRail");
            if (archer == null || camGo == null) { Debug.LogError("[Phase1b] Archer/Camera missing"); return; }

            var cc = archer.GetComponent<CharacterController>();
            if (cc == null) cc = archer.AddComponent<CharacterController>();
            cc.height = 0.72f; cc.radius = 0.16f; cc.center = new Vector3(0f, 0.38f, 0f);
            cc.stepOffset = 0.18f; cc.slopeLimit = 50f;

            var ctrl = archer.GetComponent<WeightedChildController>();
            if (ctrl == null) ctrl = archer.AddComponent<WeightedChildController>();
            ctrl.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/InputSystem_Actions.inputactions");

            var animator = archer.GetComponent<Animator>();
            if (animator == null) animator = archer.AddComponent<Animator>();
            animator.runtimeAnimatorController =
                AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Archer.controller");
            animator.applyRootMotion = false;

            // Tinkerer: static companion placeholder (no clips yet, T-pose).
            if (tinkerer != null && tinkerer.GetComponent<CharacterController>() == null)
            {
                var tcc = tinkerer.AddComponent<CharacterController>();
                tcc.height = 0.72f; tcc.radius = 0.16f; tcc.center = new Vector3(0f, 0.38f, 0f);
            }

            var diorama = camGo.GetComponent<SplineDioramaCamera>();
            if (diorama == null) diorama = camGo.AddComponent<SplineDioramaCamera>();
            diorama.targets = tinkerer != null
                ? new[] { archer.transform, tinkerer.transform }
                : new[] { archer.transform };
            diorama.rail = railGo != null ? railGo.GetComponent<SplineContainer>() : null;
            diorama.offsetDirection = new Vector3(0f, 0.85f, -1f); // look over south wall
            diorama.baseDistance = 5.4f;
            diorama.separationZoom = 0.5f;
            diorama.Snap();
            Debug.Log($"[Phase1b] Wired. Camera at {camGo.transform.position}, railT={diorama.RailT:F3}");

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        // ---------------- 4. Textured screenshot ----------------
        public static void CaptureTextured()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // Slight ambient lift so textures read in the dark corridor.
            RenderSettings.ambientLight = new Color(0.95f, 0.98f, 1.05f);
            var cam = Camera.main;
            if (cam == null) { Debug.LogError("[Phase1b] No Main Camera"); return; }
            var diorama = cam.GetComponent<SplineDioramaCamera>();
            if (diorama != null) diorama.Snap();

            int textured = 0, total = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    total++;
                    if (m.mainTexture != null) textured++;
                }
            Debug.Log($"[Phase1b] Scene materials with texture: {textured}/{total}");

            const int w = 960, h = 540;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/Unity_Testbed_Textured.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[Phase1b] Screenshot saved: " + outPath);
        }
    }
}
