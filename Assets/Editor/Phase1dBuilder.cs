using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spiral.AI;
using Spiral.Core;
using Spiral.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1d: Mixamo Humanoid retargeting for Archer + Tinkerer,
    /// boss character inspection/lineup screenshot, CompanionAI +
    /// CheckpointSystem wiring in Testbed, auditor run.
    /// </summary>
    public static class Phase1dBuilder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";
        private const string AnimDir = "Assets/Animations/Mixamo";
        private const string BossDir = "Assets/Models/Mixamo";

        private static readonly string[] AnimNames =
        {
            "Idle", "Walking", "Running", "Crouching_Idle", "Sneaking_Forward",
            "Jumping_Up", "Falling_Idle", "Climbing_Ladder", "Pushing",
            "Pull_Heavy_Object", "Shooting_Arrow", "Throwing", "Carrying",
            "Standing_Melee_Attack_Horizontal", "Hit_Reaction", "Dying"
        };

        private static readonly string[] LoopAnims =
        {
            "Idle", "Walking", "Running", "Crouching_Idle", "Sneaking_Forward",
            "Falling_Idle", "Climbing_Ladder", "Pushing", "Pull_Heavy_Object",
            "Carrying"
        };

        [MenuItem("SPIRAL/Phase1d All (Retarget+Bosses+AI+Checkpoints)")]
        public static void All()
        {
            var clips = SetupMixamoAnims();
            var archerAvatar = SetupHumanoid(
                "Assets/Models/Core/CORE_Char_Archer.fbx", ArcherMap());
            // Tinkerer FBX skeleton scales are a mess (100x root, cm
            // bones): importer avatar humanScale is garbage and the mesh
            // collapses on retarget. Build the avatar manually from a
            // hierarchy scaled to 0.75 m instead.
            // Humanoid retarget AND Blender-baked Generic both collapse
            // the CC Tinkerer rig in Unity (extreme node scales poison
            // skinning; bake itself is correct in Blender, FBX export
            // breaks bind matrices). Decision: Tinkerer body = KidAlt
            // backup (clean Mixamo-style rig, retargets perfectly);
            // CC model + baked FBX kept for a future fix/retexture.
            var tinkererAvatar = SetupHumanoid(
                "Assets/Models/Core/CORE_Char_KidAlt.fbx", KidAltMap());
            Debug.Log($"[Phase1d] Avatars: Archer valid={archerAvatar?.isValid} " +
                      $"human={archerAvatar?.isHuman}; Tinkerer valid=" +
                      $"{tinkererAvatar?.isValid} human={tinkererAvatar?.isHuman}");

            var archerCtrl = BuildController("ArcherMixamo", clips);
            var tinkererCtrl = BuildController("TinkererMixamo", clips);

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WireKids(archerCtrl, archerAvatar, tinkererCtrl, tinkererAvatar);
            BossLineup();
            WireSystems();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            Debug.Log("[PlaytimeAuditor] Phase1d Testbed audit:\n" + report.ToTable());
            Debug.Log("[Phase1d] DONE");
        }

        // ---------------- Humanoid setup ----------------

        private static Dictionary<string, AnimationClip> SetupMixamoAnims()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var name in AnimNames)
            {
                string path = $"{AnimDir}/MIXAMO_{name}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Phase1d] Missing anim {path}");
                    continue;
                }
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                var clipAnims = importer.defaultClipAnimations;
                foreach (var ca in clipAnims)
                {
                    ca.loopTime = LoopAnims.Contains(name);
                    ca.lockRootRotation = true;
                    ca.lockRootHeightY = true;
                    ca.lockRootPositionXZ = true;
                    ca.keepOriginalOrientation = true;
                    ca.keepOriginalPositionY = true;
                    ca.keepOriginalPositionXZ = true;
                }
                importer.clipAnimations = clipAnims;
                importer.SaveAndReimport();

                var clip = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip != null)
                {
                    clips[name] = clip;
                    Debug.Log($"[Phase1d] Clip {name}: {clip.length:F2}s " +
                              $"humanMotion={clip.humanMotion} loop={clip.isLooping}");
                }
                else Debug.LogError($"[Phase1d] No clip in {path}");
            }
            return clips;
        }

        private static Avatar SetupHumanoid(string path,
            Dictionary<string, string> map, float globalScale = 1f)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[Phase1d] Missing model {path}");
                return null;
            }
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            if (globalScale != 1f) importer.globalScale = globalScale;
            importer.SaveAndReimport(); // populate skeleton description

            var desc = importer.humanDescription;
            desc.human = map.Select(kv => new HumanBone
            {
                humanName = kv.Key,
                boneName = kv.Value,
                limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
            importer.humanDescription = desc;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Avatar>().FirstOrDefault();
            Debug.Log($"[Phase1d] {path} avatar={(avatar != null ? avatar.name : "NULL")} " +
                      $"valid={avatar?.isValid} human={avatar?.isHuman}");
            return avatar;
        }

        private static Dictionary<string, string> ArcherMap() => new()
        {
            ["Hips"] = "pelvis", ["Spine"] = "spine_01", ["Chest"] = "spine_02",
            ["UpperChest"] = "spine_03", ["Neck"] = "neck_01", ["Head"] = "head",
            ["LeftShoulder"] = "clavicle_l", ["LeftUpperArm"] = "upperarm_l",
            ["LeftLowerArm"] = "lowerarm_l", ["LeftHand"] = "hand_l",
            ["RightShoulder"] = "clavicle_r", ["RightUpperArm"] = "upperarm_r",
            ["RightLowerArm"] = "lowerarm_r", ["RightHand"] = "hand_r",
            ["LeftUpperLeg"] = "thigh_l", ["LeftLowerLeg"] = "calf_l",
            ["LeftFoot"] = "foot_l", ["LeftToes"] = "ball_l",
            ["RightUpperLeg"] = "thigh_r", ["RightLowerLeg"] = "calf_r",
            ["RightFoot"] = "foot_r", ["RightToes"] = "ball_r",
        };

        private static Dictionary<string, string> TinkererMap() => new()
        {
            ["Hips"] = "CC_Base_Hip", ["Spine"] = "CC_Base_Waist",
            ["Chest"] = "CC_Base_Spine01", ["UpperChest"] = "CC_Base_Spine02",
            ["Neck"] = "CC_Base_NeckTwist01", ["Head"] = "CC_Base_Head",
            ["LeftShoulder"] = "CC_Base_L_Clavicle",
            ["LeftUpperArm"] = "CC_Base_L_Upperarm",
            ["LeftLowerArm"] = "CC_Base_L_Forearm",
            ["LeftHand"] = "CC_Base_L_Hand",
            ["RightShoulder"] = "CC_Base_R_Clavicle",
            ["RightUpperArm"] = "CC_Base_R_Upperarm",
            ["RightLowerArm"] = "CC_Base_R_Forearm",
            ["RightHand"] = "CC_Base_R_Hand",
            ["LeftUpperLeg"] = "CC_Base_L_Thigh",
            ["LeftLowerLeg"] = "CC_Base_L_Calf",
            ["LeftFoot"] = "CC_Base_L_Foot",
            ["LeftToes"] = "CC_Base_L_ToeBase",
            ["RightUpperLeg"] = "CC_Base_R_Thigh",
            ["RightLowerLeg"] = "CC_Base_R_Calf",
            ["RightFoot"] = "CC_Base_R_Foot",
            ["RightToes"] = "CC_Base_R_ToeBase",
        };


        private static Dictionary<string, string> KidAltMap() => new()
        {
            ["Hips"] = "Hips", ["Spine"] = "Spine", ["Chest"] = "Spine1",
            ["UpperChest"] = "Spine2", ["Neck"] = "Neck", ["Head"] = "Head",
            ["LeftShoulder"] = "LeftShoulder", ["LeftUpperArm"] = "LeftArm",
            ["LeftLowerArm"] = "LeftForeArm", ["LeftHand"] = "LeftHand",
            ["RightShoulder"] = "RightShoulder",
            ["RightUpperArm"] = "RightArm",
            ["RightLowerArm"] = "RightForeArm", ["RightHand"] = "RightHand",
            ["LeftUpperLeg"] = "LeftUpLeg", ["LeftLowerLeg"] = "LeftLeg",
            ["LeftFoot"] = "LeftFoot", ["LeftToes"] = "LeftToeBase",
            ["RightUpperLeg"] = "RightUpLeg", ["RightLowerLeg"] = "RightLeg",
            ["RightFoot"] = "RightFoot", ["RightToes"] = "RightToeBase",
        };

        // ---------------- Animator controller ----------------

        private static AnimatorController BuildController(string name,
            Dictionary<string, AnimationClip> clips)
        {
            string path = $"Assets/Animations/{name}.controller";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            foreach (var b in new[] { "Crouch", "Grounded", "Pushing", "Pulling",
                                      "Climbing", "Carrying" })
                ctrl.AddParameter(b, AnimatorControllerParameterType.Bool);
            foreach (var t in new[] { "BowShoot", "Melee", "Throw", "Hit", "Die", "Jump" })
                ctrl.AddParameter(t, AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;

            // Locomotion blend tree by Speed (m/s).
            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walking"], 1.15f);
            tree.AddChild(clips["Running"], 2.3f);
            loco.motion = tree;
            sm.defaultState = loco;

            var crouchIdle = AddState(sm, "CrouchIdle", clips["Crouching_Idle"]);
            var crouchMove = AddState(sm, "CrouchMove", clips["Sneaking_Forward"]);
            var jump = AddState(sm, "Jump", clips["Jumping_Up"]);
            var fall = AddState(sm, "Fall", clips["Falling_Idle"]);
            var climb = AddState(sm, "Climb", clips["Climbing_Ladder"]);
            var push = AddState(sm, "Push", clips["Pushing"]);
            var pull = AddState(sm, "Pull", clips["Pull_Heavy_Object"]);
            var carry = AddState(sm, "Carry", clips["Carrying"]);

            // Crouch in/out.
            var t1 = loco.AddTransition(crouchIdle);
            t1.hasExitTime = false; t1.duration = 0.15f;
            t1.AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            var t2 = crouchIdle.AddTransition(crouchMove);
            t2.hasExitTime = false; t2.duration = 0.12f;
            t2.AddCondition(AnimatorConditionMode.Greater, 0.12f, "Speed");
            var t3 = crouchMove.AddTransition(crouchIdle);
            t3.hasExitTime = false; t3.duration = 0.12f;
            t3.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");
            foreach (var from in new[] { crouchIdle, crouchMove })
            {
                var tx = from.AddTransition(loco);
                tx.hasExitTime = false; tx.duration = 0.15f;
                tx.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            }

            // Airborne.
            var tj = sm.AddAnyStateTransition(jump);
            tj.hasExitTime = false; tj.duration = 0.08f;
            tj.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            var tf = loco.AddTransition(fall);
            tf.hasExitTime = false; tf.duration = 0.15f;
            tf.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            tf.AddCondition(AnimatorConditionMode.Less, -1.2f, "VerticalSpeed");
            var tjf = jump.AddTransition(fall);
            tjf.hasExitTime = false; tjf.duration = 0.15f;
            tjf.AddCondition(AnimatorConditionMode.Less, -0.5f, "VerticalSpeed");
            foreach (var from in new[] { jump, fall })
            {
                var tg = from.AddTransition(loco);
                tg.hasExitTime = false; tg.duration = 0.12f;
                tg.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            }

            // Sustained tool states via bools.
            BoolState(sm, loco, push, "Pushing");
            BoolState(sm, loco, pull, "Pulling");
            BoolState(sm, loco, climb, "Climbing");
            BoolState(sm, loco, carry, "Carrying");

            // One-shot actions from anywhere, exit back to locomotion.
            ActionState(sm, loco, "BowShoot", clips["Shooting_Arrow"]);
            ActionState(sm, loco, "Melee",
                clips["Standing_Melee_Attack_Horizontal"]);
            ActionState(sm, loco, "Throw", clips["Throwing"]);
            ActionState(sm, loco, "Hit", clips["Hit_Reaction"]);
            var die = AddState(sm, "Die", clips["Dying"]);
            var td = sm.AddAnyStateTransition(die);
            td.hasExitTime = false; td.duration = 0.1f;
            td.AddCondition(AnimatorConditionMode.If, 0, "Die");

            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase1d] Controller {name} built " +
                      $"({sm.states.Length} states)");
            return ctrl;
        }

        private static AnimatorState AddState(AnimatorStateMachine sm,
            string name, AnimationClip clip)
        {
            var s = sm.AddState(name);
            s.motion = clip;
            return s;
        }

        private static void BoolState(AnimatorStateMachine sm,
            AnimatorState loco, AnimatorState state, string param)
        {
            var tin = loco.AddTransition(state);
            tin.hasExitTime = false; tin.duration = 0.15f;
            tin.AddCondition(AnimatorConditionMode.If, 0, param);
            var tout = state.AddTransition(loco);
            tout.hasExitTime = false; tout.duration = 0.15f;
            tout.AddCondition(AnimatorConditionMode.IfNot, 0, param);
        }

        private static void ActionState(AnimatorStateMachine sm,
            AnimatorState loco, string trigger, AnimationClip clip)
        {
            var state = AddState(sm, trigger, clip);
            var tin = sm.AddAnyStateTransition(state);
            tin.hasExitTime = false; tin.duration = 0.08f;
            tin.canTransitionToSelf = false;
            tin.AddCondition(AnimatorConditionMode.If, 0, trigger);
            var tout = state.AddTransition(loco);
            tout.hasExitTime = true; tout.exitTime = 0.92f; tout.duration = 0.15f;
        }

        // ---------------- Scene wiring ----------------

        private static void WireKids(AnimatorController archerCtrl,
            Avatar archerAvatar, AnimatorController tinkererCtrl,
            Avatar tinkererAvatar)
        {
            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");
            if (archer == null || tinkerer == null)
            {
                Debug.LogError("[Phase1d] Archer/Tinkerer missing in scene");
                return;
            }
            var aAnim = archer.GetComponentInChildren<Animator>(true);
            if (aAnim != null)
            {
                aAnim.runtimeAnimatorController = archerCtrl;
                aAnim.avatar = archerAvatar;
                aAnim.applyRootMotion = false;
                Debug.Log($"[Phase1d] Archer animator on {aAnim.gameObject.name} " +
                          $"avatarValid={aAnim.avatar?.isValid}");
            }
            // Rebuild Tinkerer model from re-scaled FBX as a child
            // (parent rig pattern like Archer). Preserve tool visuals.
            var preserve = new HashSet<string>
                { "WrenchVisual", "FlashlightBeam", "UmbrellaVisual", "Muzzle" };
            var wrench = tinkerer.GetComponent<WrenchTool>();
            if (wrench != null && wrench.wrenchVisual != null &&
                wrench.wrenchVisual.parent != tinkerer.transform)
                wrench.wrenchVisual.SetParent(tinkerer.transform, true);
            foreach (Transform child in tinkerer.transform
                         .Cast<Transform>().ToList())
                if (!preserve.Contains(child.name))
                    Object.DestroyImmediate(child.gameObject);
            var tPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Char_KidAlt.fbx");
            var tModel = (GameObject)PrefabUtility.InstantiatePrefab(tPrefab);
            tModel.name = "TinkererModel";
            tModel.transform.SetParent(tinkerer.transform, false);
            tModel.transform.localPosition = Vector3.zero;
            tModel.transform.localRotation = Quaternion.identity;
            var tb = RendererBounds(tModel);
            float tScale = tb.size.y > 0.01f ? 0.75f / tb.size.y : 1f;
            tModel.transform.localScale = Vector3.one * tScale;
            tb = RendererBounds(tModel);
            tModel.transform.localPosition =
                new Vector3(0f, tinkerer.transform.position.y - tb.min.y, 0f);
            var strayRoot = tinkerer.GetComponent<Animator>();
            if (strayRoot != null) Object.DestroyImmediate(strayRoot);
            var tAnim = tModel.GetComponent<Animator>();
            if (tAnim == null) tAnim = tModel.AddComponent<Animator>();
            tAnim.runtimeAnimatorController = tinkererCtrl;
            tAnim.avatar = tinkererAvatar;
            tAnim.applyRootMotion = false;
            Debug.Log($"[Phase1d] Tinkerer animator on {tAnim.gameObject.name} humanScale={tAnim.humanScale:F3} " +
                      $"avatarValid={tAnim.avatar?.isValid} " +
                      $"human={tAnim.isHuman}");
        }

        private static void BossLineup()
        {
            var bosses = new (string file, float targetH)[]
            {
                ("MIXAMO_Parasite_L_Starkie", 3.1f),
                ("MIXAMO_Skeletonzombie_T_Avelange", 2.6f),
                ("MIXAMO_Mutant", 3.3f),
                ("MIXAMO_Ch25_nonPBR", 2.1f),
                ("MIXAMO_Pumpkinhulk_L_Shaw", 3.3f),
                ("MIXAMO_Demon_T_Wiezzorek", 3.0f),
                ("MIXAMO_goblin_d_shareyko", 1.5f),
            };
            var lineup = new GameObject("BossLineup_TEMP");
            float x = -10.2f;
            foreach (var (file, targetH) in bosses)
            {
                string path = $"{BossDir}/{file}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Phase1d] Boss missing {path}");
                    continue;
                }
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialLocation =
                    ModelImporterMaterialLocation.External;
                importer.SaveAndReimport();
                SetupBossMaterials(importer, path, file);
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Avatar>().FirstOrDefault();

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = file;
                go.transform.SetParent(lineup.transform, false);
                var bounds = RendererBounds(go);
                float scale = bounds.size.y > 0.01f
                    ? targetH / bounds.size.y : 1f;
                go.transform.localScale *= scale;
                bounds = RendererBounds(go);
                go.transform.position = new Vector3(x, -bounds.min.y, 0.6f);
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var bAnim = go.GetComponentInChildren<Animator>(true);
                if (bAnim == null) bAnim = go.AddComponent<Animator>();
                bAnim.avatar = avatar;
                bAnim.runtimeAnimatorController =
                    AssetDatabase.LoadAssetAtPath<AnimatorController>(
                        "Assets/Animations/ArcherMixamo.controller");
                bAnim.applyRootMotion = false;
                if (avatar != null && avatar.isHuman)
                {
                    bAnim.Rebind();
                    bAnim.Play("Locomotion", 0, 0.05f);
                    bAnim.Update(0.1f);
                }
                int bones = go.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Sum(s => s.bones?.Length ?? 0);
                int tris = go.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Sum(s => s.sharedMesh != null ? s.sharedMesh.triangles.Length / 3 : 0);
                Debug.Log($"[Phase1d] Boss {file}: height={RendererBounds(go).size.y:F2}m " +
                          $"scale={scale:F3} bones={bones} tris={tris} " +
                          $"avatarValid={avatar?.isValid} human={avatar?.isHuman}");
                x += 3.4f;
            }

            // Kids in front for scale reference.
            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");
            Vector3 aPos = archer.transform.position, tPos = tinkerer.transform.position;
            archer.transform.position = new Vector3(-1.2f, 0.02f, -1.6f);
            tinkerer.transform.position = new Vector3(0.4f, 0.02f, -1.6f);
            archer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            tinkerer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Pose bosses with Mixamo Idle via AnimationMode sampling.
            var idleClip = AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/Animations/Mixamo/MIXAMO_Idle.fbx")
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview"));
            AnimationMode.StartAnimationMode();
            if (idleClip != null)
                foreach (var bAnim in lineup
                             .GetComponentsInChildren<Animator>(true))
                    AnimationMode.SampleAnimationClip(
                        bAnim.gameObject, idleClip, 0.5f);

            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                Quaternion camRot = cam.transform.rotation;
                float fov = cam.fieldOfView;
                cam.transform.position = new Vector3(0f, 2.4f, -17f);
                cam.transform.LookAt(new Vector3(0f, 1.4f, 0.6f));
                cam.fieldOfView = 55f;
                Phase1cBuilder.Capture(cam, "Unity_BossLineup.png");
                cam.transform.position = camPos;
                cam.transform.rotation = camRot;
                cam.fieldOfView = fov;
            }

            AnimationMode.StopAnimationMode();
            archer.transform.position = aPos;
            tinkerer.transform.position = tPos;
            Object.DestroyImmediate(lineup);
            Debug.Log("[Phase1d] Boss lineup captured, temp objects removed");
        }

        private static void SetupBossMaterials(ModelImporter importer,
            string path, string file)
        {
            string shortName = file.Replace("MIXAMO_", "");
            string texDir = $"Assets/Textures/Mixamo/{shortName}";
            string matDir = $"Assets/Materials/Mixamo/{shortName}";
            Directory.CreateDirectory(texDir);
            Directory.CreateDirectory(matDir);
            importer.ExtractTextures(texDir);
            AssetDatabase.Refresh();
            var textures = AssetDatabase.FindAssets("t:Texture2D",
                    new[] { texDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(
                    AssetDatabase.GUIDToAssetPath(g)))
                .Where(tx => tx != null).ToList();
            var diffuse = textures.FirstOrDefault(tx =>
                    tx.name.ToLower().Contains("diffuse") ||
                    tx.name.ToLower().Contains("albedo") ||
                    tx.name.ToLower().Contains("basecolor") ||
                    tx.name.ToLower().Contains("color"))
                ?? textures.FirstOrDefault(tx =>
                    !tx.name.ToLower().Contains("normal"));
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var srcMat in AssetDatabase.LoadAllAssetsAtPath(path)
                         .OfType<Material>().ToList())
            {
                string matPath = $"{matDir}/{srcMat.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(shader) { name = srcMat.name };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.shader = shader;
                if (diffuse != null) mat.SetTexture("_BaseMap", diffuse);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.3f);
                EditorUtility.SetDirty(mat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(
                    typeof(Material), srcMat.name), mat);
            }
            // External-location import auto-creates materials named after
            // their diffuse texture but leaves _BaseMap empty; assign by name.
            foreach (var g in AssetDatabase.FindAssets("t:Material",
                         new[] { "Assets/Models/Mixamo/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(
                    AssetDatabase.GUIDToAssetPath(g));
                var match = textures.FirstOrDefault(tx => tx.name == m.name)
                    ?? textures.FirstOrDefault(tx =>
                        tx.name.StartsWith(m.name) ||
                        m.name.StartsWith(tx.name.Replace("_body", "")));
                if (match != null)
                {
                    m.shader = shader;
                    m.SetTexture("_BaseMap", match);
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.3f);
                    m.SetColor("_EmissionColor", Color.black);
                    EditorUtility.SetDirty(m);
                }
            }
            AssetDatabase.SaveAssets();
            importer.SaveAndReimport();
            Debug.Log($"[Phase1d] Boss {file} materials: {textures.Count} " +
                      $"textures, diffuse={(diffuse != null ? diffuse.name : "none")}");
        }

        private static Dictionary<string, AnimationClip> SetupBakedTinkerer()
        {
            const string path = "Assets/Models/Core/CORE_Char_Tinkerer_Baked.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            var clips = new Dictionary<string, AnimationClip>();
            if (importer == null)
            {
                Debug.LogError($"[Phase1d] Baked tinkerer missing {path}");
                return clips;
            }
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            var clipAnims = importer.defaultClipAnimations;
            foreach (var ca in clipAnims)
            {
                string shortName = ca.name.Split('|').Last();
                ca.loopTime = LoopAnims.Contains(shortName);
                ca.lockRootRotation = true;
                ca.lockRootHeightY = true;
                ca.lockRootPositionXZ = true;
            }
            importer.clipAnimations = clipAnims;
            importer.SaveAndReimport();
            foreach (var name in AnimNames)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>()
                    .Where(c => c.name == name)
                    .FirstOrDefault();
                if (clip != null) clips[name] = clip;
                else Debug.LogError($"[Phase1d] Baked clip missing {name}");
            }
            Debug.Log($"[Phase1d] Baked tinkerer clips: {clips.Count}/16");
            return clips;
        }

        private static Avatar BuildManualAvatar(string fbxPath,
            Dictionary<string, string> map, string avatarPath, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var go = Object.Instantiate(prefab);
            var b = RendererBounds(go);
            if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
            var desc = new HumanDescription
            {
                human = map.Select(kv => new HumanBone
                {
                    humanName = kv.Key, boneName = kv.Value,
                    limit = new HumanLimit { useDefaultValues = true }
                }).ToArray(),
                // World-space skeleton (meters, unit scale): the FBX
                // bone locals are cm-scale under extreme node scales,
                // which poisons the avatar's humanScale.
                skeleton = go.GetComponentsInChildren<Transform>(true)
                    .Select(tr => new SkeletonBone
                    {
                        name = tr.name,
                        position = tr.parent != null
                            ? tr.parent.InverseTransformPoint(tr.position)
                            : tr.position,
                        rotation = tr.parent != null
                            ? Quaternion.Inverse(tr.parent.rotation)
                                * tr.rotation
                            : tr.rotation,
                        scale = Vector3.one
                    }).ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f,
                feetSpacing = 0f, hasTranslationDoF = false
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(go, desc);
            avatar.name = "TinkererAvatar";
            if (AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath) != null)
                AssetDatabase.DeleteAsset(avatarPath);
            AssetDatabase.CreateAsset(avatar, avatarPath);
            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(go);
            Debug.Log($"[Phase1d] Manual avatar {avatarPath} " +
                      $"valid={avatar.isValid} human={avatar.isHuman}");
            return avatar;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled).ToArray();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        private static void WireSystems()
        {
            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");

            var ai = tinkerer.GetComponent<CompanionAI>();
            if (ai == null) ai = tinkerer.AddComponent<CompanionAI>();
            ai.SetPlayer(archer.transform);

            var sysGo = GameObject.Find("CheckpointSystem");
            if (sysGo == null) sysGo = new GameObject("CheckpointSystem");
            var sys = sysGo.GetComponent<CheckpointSystem>();
            if (sys == null) sys = sysGo.AddComponent<CheckpointSystem>();
            sys.kids = new[]
            {
                archer.GetComponent<WeightedChildController>(),
                tinkerer.GetComponent<WeightedChildController>()
            };
            sys.checkpoints.Clear();

            AddCheckpoint(sys, "testbed_start", new Vector3(-3.6f, 0.02f, 0.3f), 1, 1);
            AddCheckpoint(sys, "testbed_mid", new Vector3(6f, 0.02f, 0.3f), 1, 1);
            Debug.Log("[Phase1d] CompanionAI + CheckpointSystem wired " +
                      "(2 checkpoints)");
        }

        private static void AddCheckpoint(CheckpointSystem sys, string id,
            Vector3 pos, int chapter, int act)
        {
            string goName = "Checkpoint_" + id;
            var existing = GameObject.Find(goName);
            if (existing != null) Object.DestroyImmediate(existing);
            var go = new GameObject(goName);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // face east
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.2f, 2f, 3.5f);
            col.center = Vector3.up * 1f;
            var trig = go.AddComponent<CheckpointTrigger>();
            trig.checkpointId = id;
            trig.system = sys;
            sys.checkpoints.Add(new CheckpointSystem.Checkpoint
            {
                id = id, point = go.transform, chapter = chapter, act = act
            });
        }
    }
}
