using System.IO;
using Spiral.CameraRig;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Spiral.Editor
{
    /// <summary>
    /// Phase 1c: horror mood pass (lower cinematic camera, URP volume,
    /// darker fog/lights, desaturated carpet) + wire core tools into
    /// Testbed (bow/wrench/flashlight/umbrella/callout/boost + rope,
    /// breakable, valve-gate, boost ledge props — all Sketchfab meshes,
    /// invisible collider wrappers only). Captures mood screenshot,
    /// runs auditor, saves scene.
    /// </summary>
    public static class Phase1cBuilder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";

        [MenuItem("SPIRAL/Phase1c All (Mood+Tools+Capture+Audit)")]
        public static void All()
        {
            FixArcherClipRoot();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RestructureArcher();
            MoodPass();
            WireTools();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            CaptureMood();
            var report = PlaytimeAuditor.AuditLoadedScenes();
            Debug.Log("[PlaytimeAuditor] Phase1c Testbed audit:\n" + report.ToTable());
            Debug.Log("[Phase1c] DONE");
        }

        public static void Probe()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var n in new[] { "Archer", "Tinkerer", "UmbrellaVisual",
                         "UmbrellaOpen", "UmbrellaClosed", "BowVisual",
                         "Main Camera", "DungeonCorridor_X2 (Sketchfab)" })
            {
                var go = GameObject.Find(n);
                if (go == null) { Debug.Log($"[Probe] {n} MISSING"); continue; }
                var b = GetRendererBounds(go);
                Debug.Log($"[Probe] {n} active={go.activeInHierarchy} pos={go.transform.position} " +
                          $"lossyScale={go.transform.lossyScale} rendererBounds center={b.center} size={b.size}");
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r.bounds.size.magnitude > 2f)
                        Debug.Log($"[Probe]   big renderer {r.name} enabled={r.enabled} " +
                                  $"active={r.gameObject.activeInHierarchy} center={r.bounds.center} size={r.bounds.size}");
            }
        }

        /// <summary>
        /// Diorama cutaway: dungeon FBX meshes are merged by material, so
        /// renderer toggling can't hide the south wall. Kitbash the
        /// Sketchfab meshes: drop triangles whose world centroid is on
        /// the south side (z &lt; -2), keep everything else. Modified
        /// meshes saved as assets; originals untouched.
        /// </summary>
        public static void CutawaySouthWall()
        {
            var corridor = GameObject.Find("DungeonCorridor_X2 (Sketchfab)");
            if (corridor == null) return;
            System.IO.Directory.CreateDirectory("Assets/Models/Core/Cutaway");
            foreach (var mf in corridor.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || mesh.name.Contains("_Cutaway")) continue;
                var verts = mesh.vertices;
                var m = mf.transform.localToWorldMatrix;
                var keepSub = new System.Collections.Generic.List<int>[mesh.subMeshCount];
                int kept = 0, dropped = 0;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    keepSub[s] = new System.Collections.Generic.List<int>();
                    var tris = mesh.GetTriangles(s);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        Vector3 c = (verts[tris[i]] + verts[tris[i + 1]] +
                                     verts[tris[i + 2]]) / 3f;
                        Vector3 world = m.MultiplyPoint3x4(c);
                        // Floor/carpet triangles span the width (centroid
                        // z ~ 0) and survive; south wall/pillars/statues go.
                        if (world.z > -2.0f || world.y < 0.05f)
                        {
                            keepSub[s].Add(tris[i]);
                            keepSub[s].Add(tris[i + 1]);
                            keepSub[s].Add(tris[i + 2]);
                            kept++;
                        }
                        else dropped++;
                    }
                }
                if (dropped == 0) continue;
                var cut = new Mesh
                {
                    name = mesh.name + "_Cutaway",
                    vertices = verts,
                    normals = mesh.normals,
                    uv = mesh.uv,
                    colors = mesh.colors,
                    subMeshCount = mesh.subMeshCount
                };
                for (int s = 0; s < mesh.subMeshCount; s++)
                    cut.SetTriangles(keepSub[s], s);
                cut.RecalculateBounds();
                string path = $"Assets/Models/Core/Cutaway/{cut.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(cut, path);
                mf.sharedMesh = cut;
                Debug.Log($"[Phase1c] Cutaway {mesh.name}: kept {kept} tris, dropped {dropped} south tris");
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Avri clips carry root curves at cm scale (root y ~28.5) that
        /// teleport the character when airborne. Lock root transform in
        /// clip import settings so clips are in-place; controller owns
        /// position. Sketchfab clip itself unchanged.
        /// </summary>
        public static void FixArcherClipRoot()
        {
            const string fbx = "Assets/Models/Core/CORE_Char_Archer.fbx";
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer == null) return;
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;
            bool changed = false;
            foreach (var c in clips)
            {
                if (!c.lockRootHeightY || !c.lockRootPositionXZ)
                    changed = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.lockRootRotation = true;
                c.keepOriginalPositionY = false;
                c.keepOriginalPositionXZ = false;
                c.keepOriginalOrientation = false;
            }
            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                Debug.Log("[Phase1c] Archer clip root locked (in-place)");
            }
        }

        /// <summary>
        /// Avri clips write root transform y ~28.5 (cm scale) on the FBX
        /// root. Split Archer into a gameplay parent (controller/tools,
        /// scale 1) + ArcherModel child (Animator + meshes) so clip root
        /// curves only offset the model, never gameplay position.
        /// </summary>
        public static void RestructureArcher()
        {
            var archer = GameObject.Find("Archer");
            var existingModel = GameObject.Find("ArcherModel");
            if (existingModel != null)
            {
                var dup = existingModel.GetComponent<CharacterController>();
                if (dup != null) Object.DestroyImmediate(dup);
                return;
            }
            if (archer == null) return;
            if (archer.GetComponent<Animator>() == null) return;

            var parent = new GameObject("Archer");
            parent.transform.position = archer.transform.position;
            parent.transform.rotation = archer.transform.rotation;
            archer.name = "ArcherModel";
            archer.transform.SetParent(parent.transform, false);
            archer.transform.localPosition = Vector3.zero;
            archer.transform.localRotation = Quaternion.identity;
            // archer localScale (1.27) preserved by SetParent(false) intent:
            // it was world scale before, now local under scale-1 parent.

            foreach (var type in new[]
                     {
                         typeof(WeightedChildController),
                         typeof(BowTool), typeof(FlashlightTool),
                         typeof(UmbrellaGlider), typeof(Callout),
                         typeof(CharacterController)
                     })
            {
                var comp = archer.GetComponent(type);
                if (comp == null) continue;
                UnityEditorInternal.ComponentUtility.CopyComponent(comp);
                UnityEditorInternal.ComponentUtility.PasteComponentAsNew(parent);
                Object.DestroyImmediate(comp);
            }
            var cc = parent.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 0.9f; cc.radius = 0.2f;
                cc.center = new Vector3(0f, 0.48f, 0f);
                cc.stepOffset = 0.18f; cc.slopeLimit = 50f;
            }
            foreach (var n in new[] { "Muzzle", "FlashlightBeam", "UmbrellaVisual" })
            {
                var child = GameObject.Find(n);
                if (child != null && child.transform.parent == archer.transform)
                    child.transform.SetParent(parent.transform, true);
            }
            Debug.Log("[Phase1c] Archer restructured: parent rig + ArcherModel child");
        }

        public static void MoodAndCapture()
        {
            FixArcherClipRoot();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RestructureArcher();
            MoodPass();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            CaptureMood();
            Debug.Log("[Phase1c] MoodAndCapture DONE");
        }

        // ---------------- Mood ----------------
        public static void MoodPass()
        {
            CutawaySouthWall();
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 42f;
            var diorama = camGo.GetComponent<SplineDioramaCamera>();
            // Lower, more cinematic side angle (was 0.85,-1 top-down).
            diorama.offsetDirection = new Vector3(0f, 0.44f, -1f); // cinematic side angle over cutaway south wall
            diorama.baseDistance = 5.0f;
            diorama.separationZoom = 0.5f;
            diorama.minDistance = 4.2f;
            diorama.maxDistance = 7.5f;
            diorama.lookHeight = 0.5f;
            var railGo = GameObject.Find("CameraRail");
            var rail = railGo != null
                ? railGo.GetComponent<UnityEngine.Splines.SplineContainer>() : null;
            if (rail != null)
            {
                var spline = rail.Spline;
                for (int i = 0; i < spline.Count; i++)
                {
                    var knot = spline[i];
                    knot.Position.y = 0.9f;
                    spline[i] = knot;
                }
            }
            var urpCam = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.04f);
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.66f, 0.69f, 0.79f);

            var sun = GameObject.Find("DimDirectional")?.GetComponent<Light>();
            if (sun != null)
            {
                sun.intensity = 1.9f; // cool moon fill, not daylight
                sun.color = new Color(0.55f, 0.65f, 0.9f);
            }
            var lantern = GameObject.Find("LanternPointLight")?.GetComponent<Light>();
            if (lantern != null)
            {
                lantern.intensity = 34f; // warm pool around the children
                lantern.range = 8.5f;
                lantern.color = new Color(1f, 0.58f, 0.24f);
            }
            var mirror = GameObject.Find("MirrorGlow")?.GetComponent<Light>();
            if (mirror != null) mirror.intensity = 4f;

            // Carpet: garish bright red -> deep desaturated oxblood.
            var carpet = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/CORE_Env_DungeonCorridor/Alfombra.mat");
            if (carpet != null)
            {
                if (carpet.HasProperty("_BaseColor"))
                    carpet.SetColor("_BaseColor", new Color(0.30f, 0.055f, 0.065f));
                EditorUtility.SetDirty(carpet);
                Debug.Log("[Phase1c] Carpet tinted deep desaturated red");
            }

            // URP global volume: exposure down, contrast, desaturate, vignette.
            const string profilePath = "Assets/Settings/SpiralMoodProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            if (!profile.TryGet(out ColorAdjustments color))
                color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0f);
            color.contrast.Override(16f);
            color.saturation.Override(-32f);
            color.colorFilter.Override(new Color(0.92f, 0.96f, 1.05f));
            if (!profile.TryGet(out Vignette vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(new Color(0.01f, 0.01f, 0.02f));
            if (!profile.TryGet(out WhiteBalance wb))
                wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(-10f);
            EditorUtility.SetDirty(profile);

            var volGo = GameObject.Find("MoodVolume");
            if (volGo == null) volGo = new GameObject("MoodVolume");
            var volume = volGo.GetComponent<Volume>();
            if (volume == null) volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase1c] Mood pass applied");
        }

        // ---------------- Tools wiring ----------------
        public static void WireTools()
        {
            foreach (var n in new[]
                     {
                         "BowVisual", "ArrowTemplate", "WrenchVisual", "FlashlightVisual",
                         "UmbrellaVisual", "RopeTarget_HangingCrate", "HangingCrate",
                         "BreakableCrate", "DebrisBottle", "DebrisCrate", "GateCart",
                         "BoostLedge", "StatuePulseLight", "FlashlightBeam",
                         "Muzzle"
                     })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            var archer = GameObject.Find("Archer");
            var tinkerer = GameObject.Find("Tinkerer");
            if (archer == null || tinkerer == null)
            {
                Debug.LogError("[Phase1c] Archer/Tinkerer missing");
                return;
            }

            // Tinkerer gets a controller too (static T-pose, no clips yet).
            var tCtrl = tinkerer.GetComponent<WeightedChildController>();
            if (tCtrl == null) tCtrl = tinkerer.AddComponent<WeightedChildController>();
            tCtrl.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/InputSystem_Actions.inputactions");
            var aCtrl = archer.GetComponent<WeightedChildController>();

            Transform aHandR = FindBone(archer.transform, "hand_r", "Hand_R", "RightHand");
            Transform aHandL = FindBone(archer.transform, "hand_l", "Hand_L", "LeftHand");
            Transform tHandR = FindBone(tinkerer.transform,
                "CC_Base_R_Hand", "hand_r", "Hand_R", "RightHand");
            Debug.Log($"[Phase1c] bones archerR={Name(aHandR)} archerL={Name(aHandL)} tinkererR={Name(tHandR)}");

            // --- Bow + arrow template ---
            var bow = PlaceTool("CORE_Tool_BowArrow", "BowVisual", 0.75f);
            DumpRenderers(bow, "Bow");
            var arrowTemplate = ExtractArrowTemplate(bow);
            AttachToBone(bow, aHandR != null ? aHandR : archer.transform,
                archer.transform.rotation);
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(archer.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.55f, 0.2f);
            var bowTool = archer.GetComponent<BowTool>() ?? archer.AddComponent<BowTool>();
            bowTool.bowVisual = bow.transform;
            bowTool.arrowTemplate = arrowTemplate;
            bowTool.muzzle = muzzle.transform;

            // --- Wrench ---
            var wrench = PlaceTool("CORE_Tool_Wrench", "WrenchVisual", 0.45f);
            DumpRenderers(wrench, "Wrench");
            AttachToBone(wrench, tHandR != null ? tHandR : tinkerer.transform,
                tinkerer.transform.rotation);
            var wrenchTool = tinkerer.GetComponent<WrenchTool>() ??
                             tinkerer.AddComponent<WrenchTool>();
            wrenchTool.wrenchVisual = wrench.transform;
            wrenchTool.range = 1.1f;

            // --- Flashlight (Archer carries; shared tool) ---
            var flash = PlaceTool("CORE_Tool_Flashlight", "FlashlightVisual", 0.25f);
            DumpRenderers(flash, "Flashlight");
            AttachToBone(flash, aHandL != null ? aHandL : archer.transform,
                archer.transform.rotation);
            var beamGo = new GameObject("FlashlightBeam");
            beamGo.transform.SetParent(archer.transform, false);
            beamGo.transform.localPosition = new Vector3(0.18f, 0.58f, 0.12f);
            beamGo.transform.localRotation = Quaternion.Euler(14f, 0f, 0f); // +Z facing, tilted down
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.spotAngle = 34f;
            beam.range = 10f;
            beam.intensity = 60f;
            beam.color = new Color(1f, 0.92f, 0.78f);
            beam.shadows = LightShadows.Soft;
            beam.enabled = false;
            var flashTool = archer.GetComponent<FlashlightTool>() ??
                            archer.AddComponent<FlashlightTool>();
            flashTool.beam = beam;
            flashTool.beamIntensity = 60f;
            flashTool.meshVisual = flash;

            // --- Umbrella glider (open/closed groups by material suffix) ---
            var umbrella = PlaceTool("CORE_Tool_Umbrella", "UmbrellaVisual", 0.9f);
            DumpRenderers(umbrella, "Umbrella");
            SplitUmbrella(umbrella, out var openGroup, out var closedGroup);
            umbrella.transform.position = archer.transform.position +
                archer.transform.rotation * new Vector3(0f, 0.62f, -0.16f);
            umbrella.transform.rotation = archer.transform.rotation;
            umbrella.transform.SetParent(archer.transform, true);
            var glider = archer.GetComponent<UmbrellaGlider>() ??
                         archer.AddComponent<UmbrellaGlider>();
            glider.openVisual = openGroup;
            glider.closedVisual = closedGroup;
            if (openGroup != null) openGroup.SetActive(false);
            if (closedGroup != null) closedGroup.SetActive(true);

            // --- Rope target: hanging crate ---
            var hanging = PlaceProp("CORE_Prop_Crate", "HangingCrate",
                new Vector3(1.6f, 2.0f, 0.3f), 15f);
            var hb = GetBounds(hanging);
            var hCol = hanging.AddComponent<BoxCollider>();
            hCol.center = hanging.transform.InverseTransformPoint(hb.center);
            hCol.size = LocalSize(hb.size, hanging.transform);
            var hRb = hanging.AddComponent<Rigidbody>();
            hRb.mass = 8f;
            hRb.isKinematic = true;
            var ropeGo = new GameObject("RopeTarget_HangingCrate");
            ropeGo.transform.position = new Vector3(1.6f, 2.78f, 0.3f);
            var ropeCol = ropeGo.AddComponent<SphereCollider>();
            ropeCol.isTrigger = true;
            ropeCol.radius = 0.5f;
            var rope = ropeGo.AddComponent<RopeTarget>();
            rope.heldProp = hRb;

            // --- Breakable crate + debris ---
            var breakable = PlaceProp("CORE_Prop_Crate", "BreakableCrate",
                new Vector3(4.3f, 0f, -0.9f), -10f);
            var bb = GetBounds(breakable);
            var bCol = breakable.AddComponent<BoxCollider>();
            bCol.center = breakable.transform.InverseTransformPoint(bb.center);
            bCol.size = LocalSize(bb.size, breakable.transform);
            var debrisBottle = PlaceProp("CORE_Prop_Bottle", "DebrisBottle",
                new Vector3(4.05f, 0f, -0.65f), 40f);
            var debrisCrate = PlaceProp("CORE_Prop_Crate", "DebrisCrate",
                new Vector3(4.6f, 0f, -1.15f), 55f);
            debrisCrate.transform.localScale *= 0.55f;
            var breakComp = breakable.AddComponent<BreakableProp>();
            breakComp.intactVisual = breakable.transform.childCount > 0
                ? breakable.transform.GetChild(0).gameObject : breakable;
            breakComp.debrisVisuals = new[] { debrisBottle, debrisCrate };
            debrisBottle.SetActive(false);
            debrisCrate.SetActive(false);

            // --- Valve + gate cart ---
            var valveGo = GameObject.Find("Valve");
            var gate = PlaceProp("CORE_Prop_Cart", "GateCart",
                new Vector3(8.8f, 0f, 0.2f), 90f);
            var gb = GetBounds(gate);
            var gCol = gate.AddComponent<BoxCollider>();
            gCol.center = gate.transform.InverseTransformPoint(gb.center);
            gCol.size = LocalSize(gb.size, gate.transform);
            if (valveGo != null)
            {
                var valve = valveGo.GetComponent<ValveInteractable>() ??
                            valveGo.AddComponent<ValveInteractable>();
                valve.wheel = valveGo.transform;
                valve.gate = gate.transform;
                valve.gateOpenOffset = new Vector3(0f, 0f, -2.2f);
            }

            // --- Boost ledge: stack of 3 crates ---
            var ledgeRoot = new GameObject("BoostLedge");
            ledgeRoot.transform.position = new Vector3(-6.2f, 0f, 1.3f);
            float y = 0f;
            for (int i = 0; i < 3; i++)
            {
                var c = PlaceProp("CORE_Prop_Crate", $"BoostCrate{i}",
                    new Vector3(-6.2f, y, 1.3f), i * 18f);
                c.transform.SetParent(ledgeRoot.transform, true);
                y = GetBounds(c).max.y;
            }
            var ledgeCol = ledgeRoot.AddComponent<BoxCollider>();
            ledgeCol.center = new Vector3(0f, y / 2f, 0f);
            ledgeCol.size = new Vector3(0.65f, y, 0.65f);
            var ledgeMarker = new GameObject("LedgeTarget");
            ledgeMarker.transform.SetParent(ledgeRoot.transform, false);
            ledgeMarker.transform.localPosition = new Vector3(0f, y + 0.02f, 0f);
            Debug.Log($"[Phase1c] Boost ledge top y={y:F2}");

            var boost = tinkerer.GetComponent<CoopBoost>() ??
                        tinkerer.AddComponent<CoopBoost>();
            boost.partner = aCtrl;
            boost.ledgeTarget = ledgeMarker.transform;

            // --- Callout + statue pulse + listener ---
            var statue = GameObject.Find("SpiralStatue_Secret");
            var pulseGo = new GameObject("StatuePulseLight");
            pulseGo.transform.position = statue != null
                ? statue.transform.position + Vector3.up * 0.7f
                : new Vector3(10.5f, 0.7f, 1.4f);
            var pulse = pulseGo.AddComponent<Light>();
            pulse.type = LightType.Point;
            pulse.intensity = 1.5f;
            pulse.range = 6f;
            pulse.color = new Color(0.65f, 0.8f, 1f);
            var callout = archer.GetComponent<Callout>() ?? archer.AddComponent<Callout>();
            callout.pulseLight = pulse;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tinkerer);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(archer);
            if (tinkerer.GetComponent<CalloutListener>() == null)
                tinkerer.AddComponent<CalloutListener>();

            Debug.Log("[Phase1c] Tools wired");
        }

        // ---------------- Capture ----------------
        public static void CaptureMood()
        {
            var cam = Camera.main;
            if (cam == null) { Debug.LogError("[Phase1c] No Main Camera"); return; }
            var diorama = cam.GetComponent<SplineDioramaCamera>();
            if (diorama != null) diorama.Snap();
            Capture(cam, "Unity_Testbed_Mood.png");
            Debug.Log($"[Phase1c] Mood camera at {cam.transform.position}");
        }

        public static void Capture(Camera cam, string fileName)
        {
            const int w = 1280, h = 720;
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
                "..", "Assets_Raw/Core/_previews", fileName));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[Phase1c] Screenshot saved: " + outPath);
        }

        // ---------------- Helpers ----------------
        private static Vector3 LocalSize(Vector3 worldSize, Transform t)
        {
            var s = t.lossyScale;
            return new Vector3(worldSize.x / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
                worldSize.y / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
                worldSize.z / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
        }

        private static string Name(Transform t) => t != null ? t.name : "null";

        private static Transform FindBone(Transform root, params string[] names)
        {
            foreach (var n in names)
            {
                var found = FindDeep(root, n);
                if (found != null) return found;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains("hand") &&
                    (t.name.ToLower().Contains("_r") || t.name.ToLower().Contains("right")))
                    return t;
            return null;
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

        private static GameObject Load(string assetId)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/Core/{assetId}.fbx");
            if (go == null) throw new FileNotFoundException(assetId);
            return go;
        }

        /// <summary>Instantiate tool FBX, normalize max dimension, fix materials.</summary>
        private static GameObject PlaceTool(string assetId, string name, float maxDim)
        {
            var go = Object.Instantiate(Load(assetId));
            go.name = name;
            go.transform.position = Vector3.zero;
            FixMaterials(go, assetId);
            var b = GetRendererBounds(go); // skinned tools: mesh bounds lie
            float cur = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (cur > 0.001f) go.transform.localScale *= maxDim / cur;
            b = GetRendererBounds(go);
            Debug.Log($"[Phase1c] tool {name} bounds size={b.size}");
            return go;
        }

        private static GameObject PlaceProp(string assetId, string name,
            Vector3 pos, float rotY)
        {
            var go = Object.Instantiate(Load(assetId));
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f) * go.transform.rotation;
            FixMaterials(go, assetId);
            var b = GetBounds(go);
            go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            return go;
        }

        private static void AttachToBone(GameObject visual, Transform bone,
            Quaternion worldRotation)
        {
            visual.transform.position = bone.position;
            visual.transform.rotation = worldRotation;
            visual.transform.SetParent(bone, true); // keep world scale/pos
        }

        /// <summary>
        /// Clone the arrow sub-mesh out of the bow FBX as an inactive
        /// projectile template. Falls back to a scaled bow clone.
        /// </summary>
        private static GameObject ExtractArrowTemplate(GameObject bow)
        {
            Transform arrowNode = null;
            foreach (var r in bow.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLower();
                string m = r.sharedMaterial != null ? r.sharedMaterial.name.ToLower() : "";
                if (n.Contains("arrow") || m.Contains("arrow"))
                {
                    arrowNode = r.transform;
                    break;
                }
            }
            GameObject template;
            if (arrowNode != null)
            {
                template = Object.Instantiate(arrowNode.gameObject);
                template.name = "ArrowTemplate";
                template.transform.SetParent(null, false);
                template.transform.position = Vector3.zero;
                template.transform.rotation = Quaternion.identity;
                var b = GetBounds(template);
                float cur = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (cur > 0.001f) template.transform.localScale *= 0.55f / cur;
                Debug.Log($"[Phase1c] Arrow template from node '{arrowNode.name}' bounds={GetBounds(template).size}");
            }
            else
            {
                template = Object.Instantiate(bow);
                template.name = "ArrowTemplate";
                template.transform.SetParent(null, false);
                template.transform.localScale *= 0.6f;
                Debug.LogWarning("[Phase1c] No separate arrow node; template = scaled bow clone");
            }
            template.SetActive(false);
            return template;
        }

        /// <summary>
        /// Umbrella FBX holds open+closed states; split renderers into two
        /// groups (material ".001" suffix vs not); larger bounds = open.
        /// </summary>
        private static void SplitUmbrella(GameObject umbrella,
            out GameObject openGroup, out GameObject closedGroup)
        {
            var groupA = new GameObject("UmbrellaStateA");
            var groupB = new GameObject("UmbrellaStateB");
            groupA.transform.SetParent(umbrella.transform, false);
            groupB.transform.SetParent(umbrella.transform, false);
            foreach (var r in umbrella.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform == groupA.transform || r.transform == groupB.transform)
                    continue;
                string m = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                var parent = m.Contains(".001") ? groupB.transform : groupA.transform;
                r.transform.SetParent(parent, true);
            }
            float sizeA = GetBounds(groupA).size.magnitude;
            float sizeB = GetBounds(groupB).size.magnitude;
            Debug.Log($"[Phase1c] Umbrella groups A={sizeA:F2} B={sizeB:F2}");
            if (sizeA >= sizeB) { openGroup = groupA; closedGroup = groupB; }
            else { openGroup = groupB; closedGroup = groupA; }
            openGroup.name = "UmbrellaOpen";
            closedGroup.name = "UmbrellaClosed";
        }

        private static void DumpRenderers(GameObject go, string label)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                Debug.Log($"[Phase1c] {label} renderer '{r.name}' mat=" +
                          $"'{(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}' " +
                          $"boundsSize={r.bounds.size}");
        }

        private static void FixMaterials(GameObject go, string assetId)
        {
            var extracted = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material",
                         new[] { $"Assets/Materials/{assetId}" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) extracted[m.name] = m;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && extracted.TryGetValue(mats[i].name, out var ext))
                        mats[i] = ext;
                }
                r.sharedMaterials = mats;
            }
        }

        private static Bounds GetRendererBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        private static Bounds GetBounds(GameObject go)
        {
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
            if (first)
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
