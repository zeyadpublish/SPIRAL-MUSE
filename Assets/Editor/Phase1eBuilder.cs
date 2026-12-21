using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spiral.AI;
using Spiral.Core;
using Spiral.Networking;
using Spiral.Player;
using Spiral.UI;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1e: remaining Mixamo bosses + Mutant manual avatar map,
    /// KidAlt horror retexture, Netcode wiring + player prefabs,
    /// additive streaming demo scene, main menu/lobby shell.
    /// </summary>
    public static class Phase1eBuilder
    {
        private const string Testbed = "Assets/Scenes/Testbed.unity";
        private const string Act2 = "Assets/Scenes/Testbed_Act2.unity";
        private const string Menu = "Assets/Scenes/MainMenu.unity";
        private const string BossDir = "Assets/Models/Mixamo";

        [MenuItem("SPIRAL/Phase1e All")]
        public static void All()
        {
            ImportBosses();
            FixMutantAvatar();
            EditorSceneManager.OpenScene(Testbed, OpenSceneMode.Single);
            RetextureTinkerer();
            BuildPlayerPrefabsAndWire();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Testbed);
            BuildAct2Scene();
            BuildMainMenuScene();
            UpdateBuildSettings();
            EditorSceneManager.OpenScene(Testbed, OpenSceneMode.Single);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            Debug.Log("[PlaytimeAuditor] Phase1e Testbed audit:\n" + report.ToTable());
            Debug.Log("[Phase1e] DONE");
        }

        // ---------------- Bosses ----------------

        private static readonly (string file, float h)[] NewBosses =
        {
            ("MIXAMO_Ch04_nonPBR", 2.8f), ("MIXAMO_Ch30_nonPBR", 3.0f),
            ("MIXAMO_Whiteclown_N_Hallin", 2.7f),
            ("MIXAMO_Warzombie_F_Pedroso", 2.6f),
            ("MIXAMO_Zombiegirl_W_Kurniawan", 2.2f),
            ("MIXAMO_Ch45_nonPBR", 2.9f),
        };

        private static void ImportBosses()
        {
            foreach (var (file, _) in NewBosses)
            {
                string path = $"{BossDir}/{file}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Phase1e] Boss missing {path}");
                    continue;
                }
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialLocation = ModelImporterMaterialLocation.External;
                importer.SaveAndReimport();
                SetupBossMaterials(importer, path, file);
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Avatar>().FirstOrDefault();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = Object.Instantiate(prefab);
                var b = RendererBounds(go);
                int bones = go.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Sum(s => s.bones?.Length ?? 0);
                int tris = go.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Sum(s => s.sharedMesh != null ? s.sharedMesh.triangles.Length / 3 : 0);
                Debug.Log($"[Phase1e] Boss {file}: rawH={b.size.y:F2}m bones={bones} " +
                          $"tris={tris} avatarValid={avatar?.isValid} human={avatar?.isHuman}");
                Object.DestroyImmediate(go);
            }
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
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(
                    AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToList();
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
                var match = textures.FirstOrDefault(t => t.name == srcMat.name)
                    ?? textures.FirstOrDefault(t =>
                        t.name.ToLower().Contains("diffuse") ||
                        t.name.ToLower().Contains("albedo") ||
                        t.name.ToLower().Contains("color"))
                    ?? textures.FirstOrDefault(t =>
                        !t.name.ToLower().Contains("normal"));
                if (match != null) mat.SetTexture("_BaseMap", match);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.3f);
                mat.SetColor("_EmissionColor", Color.black);
                EditorUtility.SetDirty(mat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(
                    typeof(Material), srcMat.name), mat);
            }
            AssetDatabase.SaveAssets();
            importer.SaveAndReimport();
            Debug.Log($"[Phase1e] Boss {file} materials: {textures.Count} textures");
        }

        private static void FixMutantAvatar()
        {
            string path = $"{BossDir}/MIXAMO_Mutant.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var map = new Dictionary<string, string>
            {
                ["Hips"] = "mixamorig:Hips", ["Spine"] = "mixamorig:Spine",
                ["Chest"] = "mixamorig:Spine1", ["UpperChest"] = "mixamorig:Spine2",
                ["Neck"] = "mixamorig:Neck", ["Head"] = "mixamorig:Head",
                ["LeftShoulder"] = "mixamorig:LeftShoulder",
                ["LeftUpperArm"] = "mixamorig:LeftArm",
                ["LeftLowerArm"] = "mixamorig:LeftForeArm",
                ["LeftHand"] = "mixamorig:LeftHand",
                ["RightShoulder"] = "mixamorig:RightShoulder",
                ["RightUpperArm"] = "mixamorig:RightArm",
                ["RightLowerArm"] = "mixamorig:RightForeArm",
                ["RightHand"] = "mixamorig:RightHand",
                ["LeftUpperLeg"] = "mixamorig:LeftUpLeg",
                ["LeftLowerLeg"] = "mixamorig:LeftLeg",
                ["LeftFoot"] = "mixamorig:LeftFoot",
                ["LeftToes"] = "mixamorig:LeftToeBase",
                ["RightUpperLeg"] = "mixamorig:RightUpLeg",
                ["RightLowerLeg"] = "mixamorig:RightLeg",
                ["RightFoot"] = "mixamorig:RightFoot",
                ["RightToes"] = "mixamorig:RightToeBase",
            };
            var desc = importer.humanDescription;
            desc.human = map.Select(kv => new HumanBone
            {
                humanName = kv.Key, boneName = kv.Value,
                limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
            importer.humanDescription = desc;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Avatar>().FirstOrDefault();
            Debug.Log($"[Phase1e] Mutant manual map: valid={avatar?.isValid} " +
                      $"human={avatar?.isHuman}");
        }

        // ---------------- Retexture ----------------

        private static void RetextureTinkerer()
        {
            var tinkerer = GameObject.Find("Tinkerer");
            if (tinkerer == null) { Debug.LogError("[Phase1e] No Tinkerer"); return; }
            Directory.CreateDirectory("Assets/Materials/Horror");
            int changed = 0;
            foreach (var r in tinkerer.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string p = $"Assets/Materials/Horror/Tinkerer_{mats[i].name}.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                    if (m == null)
                    {
                        m = new Material(mats[i]) { name = "Tinkerer_" + mats[i].name };
                        AssetDatabase.CreateAsset(m, p);
                    }
                    // Dark horror palette: desaturate + darken base color,
                    // kill the bright green cap toward murky olive-black.
                    Color c = m.HasProperty("_BaseColor")
                        ? m.GetColor("_BaseColor") : Color.white;
                    float grey = c.grayscale;
                    c = Color.Lerp(c, new Color(grey, grey, grey), 0.72f);
                    c *= 0.42f;
                    c.a = 1f;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                    EditorUtility.SetDirty(m);
                    mats[i] = m;
                    changed++;
                }
                r.sharedMaterials = mats;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase1e] Tinkerer horror retexture: {changed} material slots");
        }

        // ---------------- Netcode wiring ----------------

        private static GameObject MakePlayerPrefab(string sceneName, KidRole role,
            string prefabPath)
        {
            var src = GameObject.Find(sceneName);
            if (src == null) { Debug.LogError($"[Phase1e] No {sceneName}"); return null; }
            var copy = Object.Instantiate(src);
            copy.name = sceneName + "Player";
            copy.transform.position = Vector3.zero;
            copy.transform.rotation = Quaternion.identity;
            var ai = copy.GetComponent<CompanionAI>();
            if (ai != null) Object.DestroyImmediate(ai);
            if (copy.GetComponent<NetworkObject>() == null)
                copy.AddComponent<NetworkObject>();
            var nt = copy.GetComponent<NetworkTransform>();
            if (nt == null) nt = copy.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.Interpolate = true;
            var sync = copy.GetComponent<NetworkPlayerSync>();
            if (sync == null) sync = copy.AddComponent<NetworkPlayerSync>();
            sync.role = role;
            sync.controller = copy.GetComponent<WeightedChildController>();
            sync.animator = copy.GetComponentInChildren<Animator>(true);
            if (role == KidRole.Archer &&
                copy.GetComponent<NetworkCheckpointSync>() == null)
                copy.AddComponent<NetworkCheckpointSync>();
            Directory.CreateDirectory("Assets/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(copy, prefabPath);
            Object.DestroyImmediate(copy);
            Debug.Log($"[Phase1e] Player prefab {prefabPath} role={role}");
            return prefab;
        }

        private static void BuildPlayerPrefabsAndWire()
        {
            var archerPrefab = MakePlayerPrefab("Archer", KidRole.Archer,
                "Assets/Prefabs/ArcherPlayer.prefab");
            var tinkererPrefab = MakePlayerPrefab("Tinkerer", KidRole.Tinkerer,
                "Assets/Prefabs/TinkererPlayer.prefab");

            var net = GameObject.Find("CoopNetwork");
            if (net == null) net = new GameObject("CoopNetwork");
            if (net.GetComponent<NetworkManager>() == null)
                net.AddComponent<NetworkManager>();
            if (net.GetComponent<UnityTransport>() == null)
                net.AddComponent<UnityTransport>();
            var coop = net.GetComponent<CoopNetworkManager>();
            if (coop == null) coop = net.AddComponent<CoopNetworkManager>();
            coop.archerPrefab = archerPrefab;
            coop.tinkererPrefab = tinkererPrefab;
            coop.archerSpawn = EnsureSpawn("ArcherSpawn", new Vector3(-3.6f, 0f, 0.3f));
            coop.tinkererSpawn = EnsureSpawn("TinkererSpawn", new Vector3(-2.6f, 0f, -0.4f));
            var nm = net.GetComponent<NetworkManager>();
            nm.NetworkConfig.PlayerPrefab = archerPrefab;
            nm.NetworkConfig.NetworkTransport = net.GetComponent<UnityTransport>();
            nm.NetworkConfig.ConnectionApproval = true;
            // Register both prefabs as spawnable.
            var prefabsList = nm.NetworkConfig.Prefabs;
            foreach (var p in new[] { archerPrefab, tinkererPrefab })
                if (p != null && !prefabsList.Contains(p))
                    prefabsList.Add(new NetworkPrefab { Prefab = p });

            if (GameObject.Find("SceneStreamer") == null)
            {
                var s = new GameObject("SceneStreamer");
                s.AddComponent<AdditiveSceneStreamer>();
            }
            var trig = GameObject.Find("StreamTrigger_Act2");
            if (trig == null)
            {
                trig = new GameObject("StreamTrigger_Act2");
                trig.transform.position = new Vector3(11f, 1f, 0f);
                var col = trig.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1f, 2.5f, 6f);
                var st = trig.AddComponent<StreamTrigger>();
                st.activateScene = "Testbed_Act2";
                st.unloadScene = "";
            }
            BuildPauseMenu();
            Debug.Log("[Phase1e] Netcode + streamer wired in Testbed");
        }

        private static Transform EnsureSpawn(string name, Vector3 pos)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.position = pos;
            return go.transform;
        }

        private static void BuildPauseMenu()
        {
            if (GameObject.Find("PauseCanvas") != null) return;
            var canvasGo = MakeCanvas("PauseCanvas");
            var panel = MakePanel(canvasGo.transform, "PausePanel",
                new Color(0.02f, 0.02f, 0.03f, 0.88f));
            MakeText(panel.transform, "PAUSED", 42, new Vector2(0, 130));
            var resume = MakeButton(panel.transform, "Resume", new Vector2(0, 40));
            var quit = MakeButton(panel.transform, "Quit to Menu", new Vector2(0, -40));
            var pm = canvasGo.AddComponent<PauseMenu>();
            pm.panel = panel;
            pm.resumeButton = resume;
            pm.quitToMenuButton = quit;
            panel.SetActive(false);
        }

        // ---------------- Act2 streaming scene ----------------

        private static void BuildAct2Scene()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ruinsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_AncientRuins_Backup.fbx");
            var ruins = Object.Instantiate(ruinsPrefab);
            ruins.name = "AncientRuins (Sketchfab)";
            FixMaterials(ruins, "CORE_Env_AncientRuins_Backup");
            var b = RendererBounds(ruins);
            float scale = b.size.y > 0.01f ? 4.2f / b.size.y : 1f;
            ruins.transform.localScale *= scale;
            b = RendererBounds(ruins);
            // East of the testbed corridor, floor at y=0.
            ruins.transform.position += new Vector3(
                34f - b.center.x, -b.min.y, -b.center.z);
            b = RendererBounds(ruins);
            Debug.Log($"[Phase1e] Act2 ruins bounds center={b.center} size={b.size}");

            AddCollider("Act2Floor", new Vector3(b.center.x, -0.25f, b.center.z),
                new Vector3(Mathf.Max(b.size.x, 12f), 0.5f, Mathf.Max(b.size.z, 8f)));
            var zone = new GameObject("RoomZone_Act2Ruins");
            zone.transform.position = b.center;
            var rz = zone.AddComponent<RoomZone>();
            rz.roomId = "TESTBED_ACT2_01"; rz.displayName = "Ruins (streamed)";
            rz.chapter = 1; rz.act = 2;
            var zc = zone.AddComponent<BoxCollider>();
            zc.isTrigger = true;
            zc.size = new Vector3(b.size.x, 4f, b.size.z);

            var lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_Lantern.fbx");
            var lantern = Object.Instantiate(lanternPrefab);
            lantern.name = "Act2Lantern";
            FixMaterials(lantern, "CORE_Prop_Lantern");
            lantern.transform.position = new Vector3(30f, 0f, 1f);
            var lightGo = new GameObject("Act2LanternLight");
            lightGo.transform.position = new Vector3(30f, 0.7f, 1f);
            var li = lightGo.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(1f, 0.62f, 0.3f);
            li.intensity = 26f;
            li.range = 9f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Act2);
            Debug.Log("[Phase1e] Act2 scene saved");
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
                    if (shared[i] == null) continue;
                    var match = mats.FirstOrDefault(m => m.name == shared[i].name);
                    if (match != null) shared[i] = match;
                }
                r.sharedMaterials = shared;
            }
        }

        private static void AddCollider(string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        // ---------------- Main menu ----------------

        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = new Color(0.015f, 0.02f, 0.03f);
            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.24f);

            // Backdrop: dungeon corridor module (Sketchfab) + lantern.
            var dungeonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_DungeonCorridor.fbx");
            var dungeon = Object.Instantiate(dungeonPrefab);
            var corridor = FindDeep(dungeon.transform, "Corridor X2");
            if (corridor != null)
            {
                corridor.SetParent(null, true);
                Object.DestroyImmediate(dungeon);
                corridor.name = "MenuBackdrop_Dungeon (Sketchfab)";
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
            var mirror = Object.Instantiate(mirrorPrefab);
            mirror.name = "MenuMirrorPortal";
            FixMaterials(mirror, "CORE_Prop_MirrorPortal");
            mirror.transform.position = new Vector3(3.4f, 0f, 0.6f);
            mirror.transform.rotation = Quaternion.Euler(0f, -18f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.016f, 0.026f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-3.4f, 1.45f, -1.7f);
            camGo.transform.LookAt(new Vector3(1.2f, 1.0f, 0.8f));

            var keyGo = new GameObject("MenuKeyLight");
            keyGo.transform.position = new Vector3(-1.8f, 0.9f, -0.6f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Point;
            key.color = new Color(1f, 0.6f, 0.28f);
            key.intensity = 42f;
            key.range = 11f;
            var fillGo = new GameObject("MenuFill");
            fillGo.transform.rotation = Quaternion.Euler(38f, -24f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.55f, 0.75f);
            fill.intensity = 0.28f;

            // No mood volume in menu: it crushed the backdrop to black
            // in batchmode capture; fog + lights carry the mood here.

            // Network manager lives in menu so host/join starts here.
            var net = new GameObject("CoopNetwork");
            net.AddComponent<NetworkManager>();
            net.AddComponent<UnityTransport>();
            var coop = net.AddComponent<CoopNetworkManager>();
            coop.archerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/ArcherPlayer.prefab");
            coop.tinkererPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/TinkererPlayer.prefab");
            var nm = net.GetComponent<NetworkManager>();
            nm.NetworkConfig.PlayerPrefab = coop.archerPrefab;
            nm.NetworkConfig.NetworkTransport = net.GetComponent<UnityTransport>();
            nm.NetworkConfig.ConnectionApproval = true;
            foreach (var p in new[] { coop.archerPrefab, coop.tinkererPrefab })
                if (p != null && !nm.NetworkConfig.Prefabs.Contains(p))
                    nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = p });

            // UI
            var canvasGo = MakeCanvas("MenuCanvas");
            var title = MakeText(canvasGo.transform, "S P I R A L", 84,
                new Vector2(0, 258), TextAnchor.MiddleCenter);
            title.rectTransform.sizeDelta = new Vector2(1000, 130);
            title.color = new Color(0.92f, 0.88f, 0.80f);
            var sub = MakeText(canvasGo.transform,
                "a co-op horror for two small children", 22,
                new Vector2(0, 195), TextAnchor.MiddleCenter);
            sub.color = new Color(0.62f, 0.60f, 0.58f);

            var ctrl = canvasGo.AddComponent<MainMenuController>();
            ctrl.coop = coop;

            var main = MakePanel(canvasGo.transform, "MainPanel", Color.clear);
            ctrl.mainPanel = main;
            ctrl.continueButton = MakeButton(main.transform, "Continue", new Vector2(0, 110));
            ctrl.newGameButton = MakeButton(main.transform, "New Game", new Vector2(0, 40));
            ctrl.coopButton = MakeButton(main.transform, "Co-op", new Vector2(0, -30));
            ctrl.soloButton = MakeButton(main.transform, "Solo (AI companion)", new Vector2(0, -100));
            ctrl.settingsButton = MakeButton(main.transform, "Settings", new Vector2(0, -170));
            ctrl.quitButton = MakeButton(main.transform, "Quit", new Vector2(0, -240));

            var chapters = MakePanel(canvasGo.transform, "ChapterPanel",
                new Color(0.02f, 0.02f, 0.03f, 0.82f));
            ctrl.chapterPanel = chapters;
            string[] names = { "1  The Sunken Necropolis", "2  The Candy Factory",
                "3  The Floating Carnevale", "4  The Abandoned Institute",
                "5  The Foundry of Hollows", "6  The Mirror Lighthouse" };
            ctrl.chapterButtons = new Button[6];
            ctrl.chapterLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                ctrl.chapterButtons[i] = MakeButton(chapters.transform, names[i],
                    new Vector2(0, 175 - i * 62), 520f);
                ctrl.chapterLabels[i] =
                    ctrl.chapterButtons[i].GetComponentInChildren<Text>();
            }
            var back1 = MakeButton(chapters.transform, "Back", new Vector2(0, -215));
            back1.onClick.AddListener(() => ctrl.BackToMain());

            var coopPanel = MakePanel(canvasGo.transform, "CoopPanel",
                new Color(0.02f, 0.02f, 0.03f, 0.82f));
            ctrl.coopPanel = coopPanel;
            MakeText(coopPanel.transform, "CO-OP", 40, new Vector2(0, 210));
            ctrl.hostButton = MakeButton(coopPanel.transform,
                "Host (Archer) — direct IP", new Vector2(0, 130), 520f);
            ctrl.addressField = MakeInput(coopPanel.transform,
                "Host IP (127.0.0.1)", new Vector2(0, 60), 520f);
            ctrl.joinButton = MakeButton(coopPanel.transform,
                "Join (Tinkerer) — direct IP", new Vector2(0, -10), 520f);
            ctrl.lobbyCodeField = MakeInput(coopPanel.transform,
                "Online lobby code", new Vector2(0, -80), 520f);
            ctrl.hostOnlineButton = MakeButton(coopPanel.transform,
                "Host online (Relay/Lobby)", new Vector2(0, -150), 520f);
            ctrl.joinOnlineButton = MakeButton(coopPanel.transform,
                "Join online by code", new Vector2(0, -220), 520f);
            ctrl.coopStatusText = MakeText(coopPanel.transform,
                coop.ServicesLinked ? "online ready"
                    : "online needs Unity Services link — direct IP works now",
                18, new Vector2(0, -280));
            var back2 = MakeButton(coopPanel.transform, "Back", new Vector2(0, -330));
            back2.onClick.AddListener(() => ctrl.BackToMain());

            var settings = MakePanel(canvasGo.transform, "SettingsPanel",
                new Color(0.02f, 0.02f, 0.03f, 0.82f));
            ctrl.settingsPanel = settings;
            MakeText(settings.transform, "SETTINGS", 40, new Vector2(0, 190));
            MakeText(settings.transform, "Volume", 24, new Vector2(-160, 100));
            ctrl.volumeSlider = MakeSlider(settings.transform, new Vector2(90, 100));
            MakeText(settings.transform, "Quality", 24, new Vector2(-160, 30));
            ctrl.qualityDropdown = MakeDropdown(settings.transform, new Vector2(90, 30));
            var back3 = MakeButton(settings.transform, "Back", new Vector2(0, -90));
            back3.onClick.AddListener(() => ctrl.BackToMain());

            chapters.SetActive(false);
            coopPanel.SetActive(false);
            settings.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Menu);
            Debug.Log("[Phase1e] Main menu scene saved");
        }

        [MenuItem("SPIRAL/Phase1e Rebuild Prefabs")]
        public static void RebuildPrefabs()
        {
            EditorSceneManager.OpenScene(Testbed, OpenSceneMode.Single);
            BuildPlayerPrefabsAndWire();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Testbed);
        }

        [MenuItem("SPIRAL/Phase1e Rebuild Menu")]
        public static void RebuildMenu()
        {
            BuildMainMenuScene();
            UpdateBuildSettings();
        }

        [MenuItem("SPIRAL/Phase1e Capture Menu")]
        public static void CaptureMenu()
        {
            EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null) return;
            // Overlay canvas does not render into a camera RT; switch to
            // ScreenSpaceCamera for the capture, then restore.
            var canvas = Object.FindObjectOfType<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1.2f;
            Canvas.ForceUpdateCanvases();
            Phase1cBuilder.Capture(cam, "Unity_MainMenu.png");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
        }

        // ---------------- UI helpers ----------------

        private static GameObject MakeCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            go.AddComponent<GraphicRaycaster>();
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            return go;
        }

        private static GameObject MakePanel(Transform parent, string name, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (bg.a > 0f)
            {
                var img = go.AddComponent<Image>();
                img.color = bg;
            }
            return go;
        }

        private static Text MakeText(Transform parent, string text, int size,
            Vector2 pos, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text_" + text);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(900, 70);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = new Color(0.88f, 0.85f, 0.80f);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.85f);
            shadow.effectDistance = new Vector2(2, -2);
            return t;
        }

        private static Button MakeButton(Transform parent, string label,
            Vector2 pos, float width = 380f)
        {
            var go = new GameObject("Button_" + label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 54);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.05f, 0.07f, 0.78f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.35f, 0.10f, 0.10f, 0.95f);
            colors.pressedColor = new Color(0.5f, 0.14f, 0.14f, 1f);
            colors.disabledColor = new Color(0.05f, 0.05f, 0.05f, 0.4f);
            btn.colors = colors;
            var t = MakeText(go.transform, label, 26, Vector2.zero);
            t.rectTransform.sizeDelta = new Vector2(width, 54);
            return btn;
        }

        private static InputField MakeInput(Transform parent, string placeholder,
            Vector2 pos, float width)
        {
            var go = new GameObject("Input_" + placeholder);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 48);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.08f, 0.10f, 0.9f);
            var input = go.AddComponent<InputField>();
            var text = MakeText(go.transform, "", 24, Vector2.zero);
            text.rectTransform.sizeDelta = new Vector2(width - 20, 48);
            var ph = MakeText(go.transform, placeholder, 22, Vector2.zero);
            ph.color = new Color(0.5f, 0.5f, 0.52f);
            ph.rectTransform.sizeDelta = new Vector2(width - 20, 48);
            input.textComponent = text;
            input.placeholder = ph;
            return input;
        }

        private static Slider MakeSlider(Transform parent, Vector2 pos)
        {
            var go = new GameObject("VolumeSlider");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(320, 28);
            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0, 0.35f);
            bgRt.anchorMax = new Vector2(1, 0.65f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f);
            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0, 0.35f);
            faRt.anchorMax = new Vector2(1, 0.65f);
            faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;
            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.55f, 0.16f, 0.16f);
            var slider = go.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.targetGraphic = fillImg;
            slider.value = 0.8f;
            return slider;
        }

        private static Dropdown MakeDropdown(Transform parent, Vector2 pos)
        {
            var go = new GameObject("QualityDropdown");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(320, 44);
            go.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.9f);
            var dd = go.AddComponent<Dropdown>();
            var label = MakeText(go.transform, "High", 24, Vector2.zero);
            label.rectTransform.sizeDelta = new Vector2(300, 44);
            dd.captionText = label;
            dd.options = QualitySettings.names
                .Select(n => new Dropdown.OptionData(n)).ToList();
            dd.value = QualitySettings.GetQualityLevel();
            return dd;
        }

        // ---------------- Misc ----------------

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Menu, true),
                new EditorBuildSettingsScene(Testbed, true),
                new EditorBuildSettingsScene(Act2, true),
            };
            Debug.Log("[Phase1e] Build settings: MainMenu, Testbed, Testbed_Act2");
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled).ToArray();
            if (rends.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var found = FindDeep(c, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
