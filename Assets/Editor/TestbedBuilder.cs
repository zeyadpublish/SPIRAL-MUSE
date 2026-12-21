using System.IO;
using Spiral.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

namespace Spiral.Editor
{
    /// <summary>
    /// Builds Assets/Scenes/Testbed.unity ONLY from Sketchfab FBX in
    /// Assets/Models/Core (zero visible primitives; invisible BoxCollider
    /// wrappers only). Dungeon "Corridor X2" module scaled x1.5 so walls
    /// are ~3.0-3.4 m against 0.75 m children.
    /// </summary>
    public static class TestbedBuilder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";
        private const float EnvScale = 1.5f;

        [MenuItem("SPIRAL/Build Testbed Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Environment: extract Corridor X2 module from dungeon pack ---
            var dungeonPrefab = Load("CORE_Env_DungeonCorridor");
            var dungeon = Object.Instantiate(dungeonPrefab);
            var corridor = FindDeep(dungeon.transform, "Corridor X2");
            corridor.SetParent(null, true);
            Object.DestroyImmediate(dungeon);
            corridor.name = "DungeonCorridor_X2 (Sketchfab)";
            FixMaterials(corridor.gameObject, "CORE_Env_DungeonCorridor");
            corridor.rotation *= Quaternion.Euler(0f, 90f, 0f); // relative: length along X
            corridor.localScale *= EnvScale; // preserve FBX cm-scale chain (100x)
            // Center footprint on origin, floor at y=0.
            var b = GetBounds(corridor.gameObject);
            corridor.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            b = GetBounds(corridor.gameObject);
            Debug.Log($"[Testbed] corridor bounds center={b.center} size={b.size}");

            // Diorama cutaway: hide south-side corridor renderers (wall,
            // pillars, statue) so the rail camera sees the interior.
            // Colliders below still bound the play space.
            int cut = 0;
            foreach (var r in corridor.GetComponentsInChildren<Renderer>(true))
            {
                var rb = GetBounds(r.gameObject);
                if (rb.center.z < -2.0f) { r.enabled = false; cut++; }
            }
            Debug.Log($"[Testbed] cutaway disabled {cut} south renderers");

            float halfLen = b.size.x / 2f;          // ~15 m
            float halfWid = b.size.z / 2f;          // ~4 m
            float wallH = b.size.y;                 // ~3.4 m

            // Invisible collider wrappers (no renderers).
            AddCollider("FloorCollider", new Vector3(0f, -0.25f, 0f),
                new Vector3(b.size.x, 0.5f, b.size.z));
            AddCollider("WallCollider_North", new Vector3(0f, wallH / 2f, halfWid),
                new Vector3(b.size.x, wallH, 0.5f));
            AddCollider("WallCollider_South", new Vector3(0f, wallH / 2f, -halfWid),
                new Vector3(b.size.x, wallH, 0.5f));
            AddCollider("EndCollider_East", new Vector3(halfLen, wallH / 2f, 0f),
                new Vector3(0.5f, wallH, b.size.z));
            AddCollider("EndCollider_West", new Vector3(-halfLen, wallH / 2f, 0f),
                new Vector3(0.5f, wallH, b.size.z));

            // --- Characters (0.75 m) ---
            // Characters exported at 0.75 m with bottom-center pivots; do NOT
            // auto-scale from bounds (skinned bounds are unreliable here).
            Place("CORE_Char_Archer", "Archer", new Vector3(-3.6f, 0f, 0.3f), 90f, 0f, 1.27f, false);
            var tinkerer = Place("CORE_Char_Tinkerer", "Tinkerer",
                new Vector3(-2.6f, 0f, -0.4f), 90f, 0f, 1f, false);
            var skate = FindDeep(tinkerer.transform, "Skate_Board");
            if (skate != null) skate.gameObject.SetActive(false); // stray prop in source FBX

            // --- Props ---
            Place("CORE_Prop_Lantern", "Lantern", new Vector3(-4.2f, 0f, 1.1f), 0f);
            Place("CORE_Prop_Crate", "Crate", new Vector3(-1.5f, 0f, -1.2f), 20f);
            var crateTop = 0.33f;
            Place("CORE_Prop_Bottle", "Bottle", new Vector3(-1.5f, crateTop, -1.2f), 0f);
            Place("CORE_Prop_Cart", "Cart", new Vector3(2.5f, 0f, 0.9f), 90f);
            var lever = Place("CORE_Prop_Lever", "Lever", new Vector3(5.5f, 0f, -1.6f), 0f);
            var valve = Place("CORE_Prop_Valve", "Valve", new Vector3(7.5f, 0.6f, 1.9f), 180f);
            var statue = Place("CORE_Collectible_SpiralStatue", "SpiralStatue_Secret",
                new Vector3(10.5f, 0f, 1.4f), -30f);
            Place("CORE_Prop_MirrorPortal", "MirrorPortal", new Vector3(13.2f, 0f, 0f), -90f);

            // Prop collider wrappers.
            AddCollider("CrateCollider", new Vector3(-1.5f, 0.17f, -1.2f), new Vector3(0.6f, 0.34f, 0.4f));
            AddCollider("CartCollider", new Vector3(2.5f, 0.25f, 0.9f), new Vector3(1.6f, 0.5f, 0.6f));
            AddCollider("MirrorCollider", new Vector3(13.2f, 1.1f, 0f), new Vector3(0.3f, 2.2f, 1.2f));

            // --- Audit markers (testbed-scale counts) ---
            var zone = new GameObject("RoomZone_TestbedCorridor");
            zone.transform.position = Vector3.zero;
            var rz = zone.AddComponent<RoomZone>();
            rz.roomId = "TESTBED_01"; rz.displayName = "Testbed Corridor";
            rz.chapter = 1; rz.act = 1;
            var zoneCol = zone.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(b.size.x, wallH, b.size.z);
            zoneCol.center = new Vector3(0f, wallH / 2f, 0f);

            var puzzle = lever.AddComponent<CoopPuzzleController>();
            puzzle.puzzleId = "TESTBED_LEVER_VALVE"; puzzle.steps = 2;
            valve.AddComponent<CoopPuzzleController>().puzzleId = "TESTBED_LEVER_VALVE_B";
            // One puzzle total is enough for the testbed: remove the second marker.
            Object.DestroyImmediate(valve.GetComponent<CoopPuzzleController>());

            var secret = statue.AddComponent<SecretCollectible>();
            secret.secretId = "TESTBED_SPIRAL_STATUE";

            // --- Camera rail spline along the corridor ---
            var railGo = new GameObject("CameraRail");
            var container = railGo.AddComponent<SplineContainer>();
            var spline = container.Spline;
            spline.Clear();
            spline.Add(new BezierKnot(new Vector3(-halfLen + 1f, 1.6f, 0f)));
            spline.Add(new BezierKnot(new Vector3(-5f, 1.8f, 0f)));
            spline.Add(new BezierKnot(new Vector3(5f, 1.8f, 0f)));
            spline.Add(new BezierKnot(new Vector3(halfLen - 1f, 1.6f, 0f)));

            // --- Atmosphere: fog, dim directional, warm lantern point light ---
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.09f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.85f, 0.88f, 1.0f);
            RenderSettings.skybox = null;

            var sunGo = new GameObject("DimDirectional");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 3.2f;
            sun.color = new Color(0.65f, 0.72f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var lanternLightGo = new GameObject("LanternPointLight");
            lanternLightGo.transform.position = new Vector3(-4.2f, 0.55f, 1.1f);
            var pl = lanternLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.intensity = 30f;
            pl.range = 9f;
            pl.color = new Color(1f, 0.62f, 0.28f);
            pl.shadows = LightShadows.Soft;

            var mirrorLightGo = new GameObject("MirrorGlow");
            mirrorLightGo.transform.position = new Vector3(12.4f, 1.4f, 0f);
            var ml = mirrorLightGo.AddComponent<Light>();
            ml.type = LightType.Point;
            ml.intensity = 6f;
            ml.range = 7f;
            ml.color = new Color(0.45f, 0.65f, 1f);

            // --- Diorama camera ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 44f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(-8.5f, 9.5f, -13.5f);
            camGo.transform.LookAt(new Vector3(1f, 0.4f, 0f));
            camGo.AddComponent<AudioListener>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
                (EditorBuildSettings.scenes);
            if (!buildScenes.Exists(s => s.path == ScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
            Debug.Log("[Testbed] Saved " + ScenePath);
        }

        public static void BuildAndAudit() { Build(); AuditTestbed(); }
        public static void BuildAuditCapture() { Build(); AuditTestbed(); CaptureScreenshot(); }

        /// <summary>Open Testbed and log the PlaytimeAuditor table (headless).</summary>
        public static void AuditTestbed()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = PlaytimeAuditor.AuditLoadedScenes();
            Debug.Log("[PlaytimeAuditor] Testbed audit:\n" + report.ToTable());
        }

        /// <summary>Render Main Camera to PNG (needs graphics: Xvfb GUI Editor).</summary>
        public static void CaptureScreenshot()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[PlaytimeAuditor] Testbed audit (capture run):\n" + PlaytimeAuditor.AuditLoadedScenes().ToTable());
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.transform.root.name.Contains("Tinkerer") || r.transform.root.name.Contains("Dungeon"))
                    Debug.Log($"[Probe] {r.transform.root.name}/{r.name} bounds={r.bounds.size}@{r.bounds.center} " +
                        $"mat={(r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name + "/tex=" + (r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "null") : "null")}");
            }
            var cam = Camera.main;
            if (cam == null) { Debug.LogError("[Testbed] No Main Camera"); return; }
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
            var outPath = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Assets_Raw/Core/_previews/Unity_Testbed.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[Testbed] Screenshot saved: " + outPath);
        }

        private static GameObject Load(string assetId)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Core/{assetId}.fbx");
            if (go == null) throw new FileNotFoundException(assetId);
            return go;
        }

        private static GameObject Place(string assetId, string name, Vector3 pos,
            float rotY, float targetHeight = 0f, float scaleFactor = 1f, bool alignFloor = true)
        {
            var go = Object.Instantiate(Load(assetId));
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f) * go.transform.rotation; // preserve FBX axis rotation
            go.transform.localScale *= scaleFactor;
            FixMaterials(go, assetId);
            if (targetHeight > 0f)
            {
                var b = GetBounds(go);
                float s = targetHeight / Mathf.Max(0.01f, b.size.y);
                go.transform.localScale *= s;
                b = GetBounds(go);
                go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            }
            else if (alignFloor)
            {
                var b = GetBounds(go);
                go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            }
            var fb = GetBounds(go);
            Debug.Log($"[Testbed] placed {name} bounds center={fb.center} size={fb.size}");
            return go;
        }

        /// <summary>
        /// Blender FBX embedded textures import as sub-assets but are not
        /// assigned to URP Lit _BaseMap; assign best name match (else largest)
        /// on material copies. No texture -> brighten base color so form reads.
        /// </summary>
        private static void FixMaterials(GameObject go, string assetId)
        {
            var textures = new System.Collections.Generic.List<Texture2D>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/Core/{assetId}.fbx"))
                if (a is Texture2D tex) textures.Add(tex);
            Debug.Log($"[Testbed] {assetId} embedded textures: {textures.Count} " +
                string.Join(",", textures.ConvertAll(x => x.name + " " + x.width + "x" + x.height)));
            // Phase 1b: prefer extracted materials (Assets/Materials/<id>/)
            // with _BaseMap assigned by Phase1bBuilder.ExtractAllTextures.
            var extracted = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { $"Assets/Materials/{assetId}" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) extracted[m.name] = m;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (extracted.TryGetValue(mats[i].name, out var ext))
                    {
                        mats[i] = ext;
                        continue;
                    }
                    var copy = new Material(mats[i]);
                    if (copy.mainTexture == null && textures.Count > 0)
                    {
                        Texture2D best = null;
                        foreach (var tex in textures)
                            if (copy.name.ToLower().Contains(tex.name.ToLower()) ||
                                tex.name.ToLower().Contains(copy.name.ToLower()))
                                best = tex;
                        if (best == null)
                        {
                            best = textures[0];
                            foreach (var tex in textures)
                                if (tex.width * tex.height > best.width * best.height) best = tex;
                        }
                        copy.mainTexture = best;
                        if (copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", best);
                    }
                    if (copy.HasProperty("_BaseColor"))
                        copy.SetColor("_BaseColor", copy.mainTexture != null
                            ? Color.white : new Color(0.72f, 0.70f, 0.68f));
                    // FBX textures don't import as sub-assets here and vertex
                    // colors render near-black; slight emission keeps the
                    // Sketchfab forms readable in the testbed.
                    if (copy.mainTexture == null && copy.HasProperty("_EmissionColor"))
                    {
                        copy.EnableKeyword("_EMISSION");
                        copy.SetColor("_EmissionColor", new Color(0.16f, 0.15f, 0.14f));
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void AddCollider(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name); // invisible wrapper: collider, no renderer
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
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

        private static Bounds GetBounds(GameObject go)
        {
            // Manual world bounds from mesh local bounds (renderer.bounds can
            // be stale right after transform edits in batchmode).
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var lb = mf.sharedMesh.bounds;
                var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? lb.min.x : lb.max.x,
                        (i & 2) == 0 ? lb.min.y : lb.max.y,
                        (i & 4) == 0 ? lb.min.z : lb.max.z);
                    var world = m.MultiplyPoint3x4(corner);
                    if (first) { bounds = new Bounds(world, Vector3.zero); first = false; }
                    else bounds.Encapsulate(world);
                }
            }
            if (first) // skinned-only fallback
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (first) { bounds = r.bounds; first = false; }
                    else bounds.Encapsulate(r.bounds);
                }
            }
            return bounds;
        }
    }
}
