using System.Collections.Generic;
using System.IO;
using Spiral.CameraRig;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Realism fix (Sebastian video feedback 2026-12-20): real MeshColliders
    /// + rigidbody props, enclosed room (cutaway undone, south wall split
    /// out for occlusion fade), varied wall materials from owned Sketchfab
    /// packs, umbrella overhead, interior camera.
    /// </summary>
    public static class RealismFixBuilder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";

        [MenuItem("SPIRAL/Realism Fix Build")]
        public static void Run()
        {
            MakeReadable("Assets/Models/Core/CORE_Env_DungeonCorridor.fbx");
            MakeReadable("Assets/Models/Core/CORE_Prop_Crate.fbx");
            MakeReadable("Assets/Models/Core/CORE_Prop_Cart.fbx");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var stone = PhysMat("Stone", 0.85f, 0.05f);
            var wood = PhysMat("Wood", 0.65f, 0.08f);
            var metal = PhysMat("Metal", 0.35f, 0.15f);

            CleanupDuplicates();
            RestoreEnclosedRoom(stone);
            DressRoom(stone, wood, metal);
            PhysicsProps(wood, stone, metal);
            FixCharacters();
            FixCamera();
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Realism] Build complete");
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static void MakeReadable(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp != null && !imp.isReadable)
            {
                imp.isReadable = true;
                imp.SaveAndReimport();
                Debug.Log("[Realism] readable: " + path);
            }
        }

        private static PhysicsMaterial PhysMat(string name, float friction, float bounce)
        {
            Directory.CreateDirectory("Assets/PhysicsMaterials");
            string path = $"Assets/PhysicsMaterials/{name}.physicMaterial";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m == null)
            {
                m = new PhysicsMaterial(name);
                AssetDatabase.CreateAsset(m, path);
            }
            m.dynamicFriction = friction;
            m.staticFriction = Mathf.Min(1f, friction + 0.1f);
            m.bounciness = bounce;
            m.frictionCombine = PhysicsMaterialCombine.Average;
            m.bounceCombine = PhysicsMaterialCombine.Average;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material VariantMat(string name, string texturePath,
            Color tint, Vector2 tiling)
        {
            Directory.CreateDirectory("Assets/Materials/Realism");
            string path = $"Assets/Materials/Realism/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(
                    "Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.22f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void CleanupDuplicates()
        {
            var bow = Object.FindFirstObjectByType<BowTool>();
            GameObject keepTemplate = bow != null ? bow.arrowTemplate : null;
            var seen = new HashSet<string>();
            int removed = 0;
            foreach (var root in UnityEngine.SceneManagement.SceneManager
                         .GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "ArrowTemplate" &&
                    root.name != "DebrisBottle" && root.name != "DebrisCrate")
                    continue;
                if (root == keepTemplate) { seen.Add(root.name); continue; }
                if (!seen.Add(root.name))
                {
                    Object.DestroyImmediate(root);
                    removed++;
                }
            }
            Debug.Log($"[Realism] removed {removed} duplicate roots");
        }

        // ---------- enclosed room ----------
        private static void RestoreEnclosedRoom(PhysicsMaterial stone)
        {
            var corridor = GameObject.Find("DungeonCorridor_X2 (Sketchfab)");
            if (corridor == null) { Debug.LogError("[Realism] no corridor"); return; }

            // Fresh original meshes from the FBX (cutaway undone).
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_DungeonCorridor.fbx");
            var fresh = Object.Instantiate(prefab);
            var freshCorridor = FindDeep(fresh.transform, "Corridor X2");
            var originals = new Dictionary<string, Mesh>();
            foreach (var mf in freshCorridor.GetComponentsInChildren<MeshFilter>(true))
                originals[mf.name] = mf.sharedMesh;

            var northMat = VariantMat("NorthWall_Brick",
                "Assets/Textures/CORE_Env_DungeonCorridor/Material.002_basecolor.png",
                new Color(0.62f, 0.64f, 0.72f), new Vector2(6f, 1.2f));
            var southMat = VariantMat("SouthWall_Ruins",
                "Assets/Textures/CORE_Env_AncientRuins_Backup/Estructura1_basecolor.png",
                new Color(0.55f, 0.48f, 0.42f), new Vector2(5f, 1.1f));
            var endMat = VariantMat("EndWall_Stone",
                "Assets/Textures/CORE_Env_DungeonCorridor/Material.004_basecolor.png",
                new Color(0.58f, 0.56f, 0.60f), new Vector2(2f, 1f));
            var trimMat = VariantMat("Trim_RuinsStone",
                "Assets/Textures/CORE_Env_AncientRuins_Backup/Material.001_basecolor.png",
                new Color(0.66f, 0.62f, 0.58f), new Vector2(3f, 1f));
            var floorMat = VariantMat("Floor_Cobble",
                "Assets/Textures/CORE_Env_DungeonCorridor/Material.001_basecolor.png",
                new Color(0.60f, 0.60f, 0.64f), new Vector2(8f, 2.2f));

            Renderer southRenderer = null;
            foreach (var mf in corridor.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!originals.TryGetValue(mf.name, out var orig)) continue;
                var renderer = mf.GetComponent<Renderer>();
                renderer.enabled = true;
                if (mf.name.Contains("Material.002"))
                {
                    Object.DestroyImmediate(mf.gameObject);
                    continue;
                }
                mf.sharedMesh = orig; // undo cutaway
                if (mf.name.Contains("Material.001")) renderer.sharedMaterial = floorMat;
                else if (mf.name.Contains("Material.004")) renderer.sharedMaterial = trimMat;
                // Real mesh collider on architecture (carpet visual only,
                // floor mesh beneath it carries the collision).
                if (!mf.name.Contains("Alfombra"))
                {
                    var mc = Ensure<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = orig;
                    mc.convex = false;
                    mc.sharedMaterial = stone;
                }
            }
            // Always re-split walls from the original FBX mesh (idempotent
            // even after the merged scene object was removed).
            if (originals.TryGetValue("Corridor X2_Material.002_0", out var wallMesh))
                southRenderer = SplitWalls(corridor.transform.localToWorldMatrix,
                    wallMesh, southMat, northMat, endMat, stone);
            Object.DestroyImmediate(fresh);

            // Invisible backstops OUTSIDE the visual walls (anti-tunnel);
            // the mesh colliders are what characters actually touch.
            foreach (var n in new[] { "FloorCollider", "WallCollider_North",
                         "WallCollider_South", "EndCollider_East",
                         "EndCollider_West" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var col = go.GetComponent<BoxCollider>();
                if (n == "FloorCollider") go.transform.position = new Vector3(0, -0.55f, 0);
                else if (n.Contains("North")) go.transform.position = new Vector3(0, 1.7f, 4.45f);
                else if (n.Contains("South")) go.transform.position = new Vector3(0, 1.7f, -4.45f);
                else if (n.Contains("East")) go.transform.position = new Vector3(15.65f, 1.7f, 0);
                else go.transform.position = new Vector3(-15.65f, 1.7f, 0);
                col.sharedMaterial = stone;
            }

            // Occlusion fade only for the south wall.
            var cam = Camera.main;
            if (cam != null && southRenderer != null)
            {
                var fader = Ensure<WallOcclusionFader>(cam.gameObject);
                fader.wallRenderers = new[] { southRenderer };
                var targets = new List<Transform>();
                foreach (var n in new[] { "Archer", "Tinkerer" })
                {
                    var g = GameObject.Find(n);
                    if (g != null) targets.Add(g.transform);
                }
                fader.targets = targets.ToArray();
            }
            Debug.Log("[Realism] enclosed room restored, walls split+varied");
        }

        private static Renderer SplitWalls(Matrix4x4 m, Mesh orig,
            Material southMat, Material northMat, Material endMat,
            PhysicsMaterial stone)
        {
            var verts = orig.vertices;
            var normals = orig.normals;
            var uvs = orig.uv;
            var tris = orig.triangles;
            var buckets = new Dictionary<string, List<int>>
            {
                { "SouthWall", new List<int>() },
                { "NorthWall", new List<int>() },
                { "EndWalls", new List<int>() },
            };
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 c = Vector3.zero;
                for (int k = 0; k < 3; k++)
                    c += m.MultiplyPoint3x4(verts[tris[i + k]]);
                c /= 3f;
                string key = Mathf.Abs(c.x) > 12.5f ? "EndWalls"
                    : c.z < -1.5f ? "SouthWall"
                    : c.z > 1.5f ? "NorthWall" : "EndWalls";
                buckets[key].Add(i);
            }
            foreach (var oldName in new[] { "SouthWall (Sketchfab kitbash)",
                         "NorthWall (Sketchfab kitbash)",
                         "EndWalls (Sketchfab kitbash)" })
            {
                var oldGo = GameObject.Find(oldName);
                if (oldGo != null) Object.DestroyImmediate(oldGo);
            }
            Directory.CreateDirectory("Assets/Models/Core/Realism");
            Renderer south = null;
            foreach (var kv in buckets)
            {
                if (kv.Value.Count == 0) continue;
                var mesh = new Mesh { name = kv.Key + "_Mesh" };
                var remap = new Dictionary<int, int>();
                var vList = new List<Vector3>();
                var nList = new List<Vector3>();
                var uvList = new List<Vector2>();
                var idx = new int[kv.Value.Count * 3];
                for (int i = 0; i < kv.Value.Count; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        int src = tris[kv.Value[i] + k];
                        if (!remap.TryGetValue(src, out int dst))
                        {
                            dst = vList.Count;
                            remap[src] = dst;
                            vList.Add(m.MultiplyPoint3x4(verts[src]));
                            nList.Add(m.MultiplyVector(normals[src]).normalized);
                            uvList.Add(uvs.Length > src ? uvs[src] : Vector2.zero);
                        }
                        idx[i * 3 + k] = dst;
                    }
                mesh.vertices = vList.ToArray();
                mesh.normals = nList.ToArray();
                mesh.uv = uvList.ToArray();
                mesh.triangles = idx;
                mesh.RecalculateBounds();
                string path = $"Assets/Models/Core/Realism/{kv.Key}.asset";
                var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existingMesh != null)
                {
                    existingMesh.Clear();
                    existingMesh.vertices = mesh.vertices;
                    existingMesh.normals = mesh.normals;
                    existingMesh.uv = mesh.uv;
                    existingMesh.triangles = mesh.triangles;
                    existingMesh.RecalculateBounds();
                    EditorUtility.SetDirty(existingMesh);
                    mesh = existingMesh;
                }
                else AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject(kv.Key + " (Sketchfab kitbash)");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key == "SouthWall" ? southMat
                    : kv.Key == "NorthWall" ? northMat : endMat;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = false;
                mc.sharedMaterial = stone;
                if (kv.Key == "SouthWall") south = r;
                Debug.Log($"[Realism] {kv.Key}: {kv.Value.Count} tris, " +
                          $"bounds={r.bounds.size}@{r.bounds.center}");
            }
            return south;
        }

        // ---------- dressing: pillars, lanterns, statues, beams, tapestries
        private static void DressRoom(PhysicsMaterial stone,
            PhysicsMaterial wood, PhysicsMaterial metal)
        {
            var old = GameObject.Find("RoomDressing");
            if (old != null) { Debug.Log("[Realism] dressing exists, skip"); return; }
            var root = new GameObject("RoomDressing");

            // Ruins pillars as south-wall pilasters + north accents.
            foreach (float x in new[] { -11f, -6f, 6f, 11f })
                PlaceRuinsPiece(root, "Pillar1", new Vector3(x, 0f, -3.55f), 3.1f, stone);
            foreach (float x in new[] { -8.5f, 8.5f })
                PlaceRuinsPiece(root, "Pillar2", new Vector3(x, 0f, 3.55f), 3.1f, stone);

            // Wall lanterns (Sketchfab) + warm lights, alternating walls.
            int li = 0;
            foreach (var (x, z) in new[] { (-9f, 3.7f), (-3f, -3.7f),
                         (3f, 3.7f), (9f, -3.7f) })
            {
                var lantern = PlaceProp(root, "CORE_Prop_Lantern",
                    "WallLantern" + li, new Vector3(x, 1.55f, z), 0.42f);
                AddBoxCollider(lantern, metal);
                var lightGo = new GameObject("WallLanternLight" + li);
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.position = new Vector3(x, 1.75f, z * 0.92f);
                var pl = lightGo.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.intensity = 7f;
                pl.range = 6.5f;
                pl.color = new Color(1f, 0.6f, 0.3f);
                li++;
            }

            // Big guardian statues flanking the mirror end + west end.
            foreach (var (x, z, ry) in new[] { (-13.6f, 2.6f, 40f),
                         (-13.6f, -2.6f, 140f), (12.2f, 2.9f, -140f) })
            {
                var statue = PlaceProp(root, "CORE_Collectible_SpiralStatue",
                    "GuardianStatue", new Vector3(x, 0f, z), 2.3f, ry);
                AddBoxCollider(statue, stone);
            }

            // Ceiling beams: Sketchfab crate wood kitbashed long.
            foreach (float x in new[] { -10f, -3.3f, 3.3f, 10f })
            {
                var beam = PlaceProp(root, "CORE_Prop_Crate", "CeilingBeam",
                    new Vector3(x, 3.18f, 0f), 0.3f);
                var b = GetBounds(beam);
                beam.transform.localScale = new Vector3(
                    beam.transform.localScale.x * (0.34f / Mathf.Max(0.01f, b.size.x)),
                    beam.transform.localScale.y * (0.26f / Mathf.Max(0.01f, b.size.y)),
                    beam.transform.localScale.z * (8.1f / Mathf.Max(0.01f, b.size.z)));
                AddBoxCollider(beam, wood);
            }

            // Tapestries: dungeon square-wall mesh with carpet texture.
            var tapestryMat = VariantMat("Tapestry_Oxblood",
                "Assets/Textures/CORE_Env_DungeonCorridor/Alfombra_basecolor.png",
                new Color(0.42f, 0.10f, 0.12f), new Vector2(1f, 1f));
            foreach (float x in new[] { -6.5f, 6.5f })
            {
                var tap = PlaceDungeonPiece(root, "Ind.Asset.SquareWall",
                    new Vector3(x, 1.75f, 3.92f), 2.0f);
                if (tap != null)
                {
                    foreach (var r in tap.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = tapestryMat;
                }
            }
            Debug.Log("[Realism] room dressed: pillars/lanterns/statues/beams/tapestries");
        }

        private static GameObject PlaceRuinsPiece(GameObject root, string piece,
            Vector3 pos, float targetHeight, PhysicsMaterial mat)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_AncientRuins_Backup.fbx");
            var inst = Object.Instantiate(prefab);
            var part = FindDeep(inst.transform, piece);
            if (part == null) { Object.DestroyImmediate(inst); return null; }
            part.SetParent(root.transform, true);
            Object.DestroyImmediate(inst);
            part.name = piece + "_Pilaster";
            Normalize(part.gameObject, pos, targetHeight);
            FixMaterials(part.gameObject, "CORE_Env_AncientRuins_Backup");
            AddBoxCollider(part.gameObject, mat);
            return part.gameObject;
        }

        private static GameObject PlaceDungeonPiece(GameObject root, string piece,
            Vector3 pos, float targetHeight)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Env_DungeonCorridor.fbx");
            var inst = Object.Instantiate(prefab);
            var part = FindDeep(inst.transform, piece);
            if (part == null) { Object.DestroyImmediate(inst); return null; }
            part.SetParent(root.transform, true);
            Object.DestroyImmediate(inst);
            part.name = piece + "_Tapestry";
            Normalize(part.gameObject, pos, targetHeight);
            return part.gameObject;
        }

        private static GameObject PlaceProp(GameObject root, string assetId,
            string name, Vector3 pos, float targetHeight, float rotY = 0f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Models/Core/{assetId}.fbx");
            var go = Object.Instantiate(prefab, root.transform);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f) *
                                    go.transform.rotation;
            Normalize(go, pos, targetHeight, keepY: pos.y > 0.5f);
            FixMaterials(go, assetId);
            return go;
        }

        private static void Normalize(GameObject go, Vector3 pos,
            float targetHeight, bool keepY = false)
        {
            var b = GetBounds(go);
            float s = targetHeight / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale *= s;
            b = GetBounds(go);
            go.transform.position += new Vector3(
                pos.x - b.center.x,
                keepY ? pos.y - b.center.y : pos.y - b.min.y,
                pos.z - b.center.z);
        }

        private static void AddBoxCollider(GameObject go, PhysicsMaterial mat)
        {
            var b = GetBounds(go);
            var holder = new GameObject(go.name + "_Collider");
            holder.transform.SetParent(go.transform.parent, false);
            holder.transform.position = b.center;
            var col = holder.AddComponent<BoxCollider>();
            col.size = b.size;
            col.sharedMaterial = mat;
        }

        // ---------- physics props ----------
        private static void PhysicsProps(PhysicsMaterial wood,
            PhysicsMaterial stone, PhysicsMaterial metal)
        {
            WrapPushable("Crate", 8f, 1, wood);
            WrapPushable("Cart", 18f, 2, wood, freezeTilt: true);
            WrapPushable("DebrisCrate", 4f, 1, wood);
            WrapDynamic("Bottle", 0.4f, metal);
            WrapDynamic("DebrisBottle", 0.4f, metal);
            StaticCollider("Lantern", metal);
            StaticCollider("Lever", metal);
            StaticCollider("Valve", metal);
            StaticCollider("SpiralStatue_Secret", stone);
            StaticCollider("MirrorPortal", stone);
            StaticCollider("BoostLedge", wood);
            // Hanging / breakable / gate already have bodies; fit materials.
            foreach (var n in new[] { "HangingCrate", "BreakableCrate", "GateCart" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    c.sharedMaterial = wood;
                var rb = go.GetComponentInChildren<Rigidbody>();
                if (rb != null)
                {
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode =
                        CollisionDetectionMode.ContinuousDynamic;
                }
            }
            // Arrow template: real rigidbody + capsule.
            var bow = Object.FindFirstObjectByType<BowTool>();
            if (bow != null && bow.arrowTemplate != null)
            {
                var t = bow.arrowTemplate;
                var rb = Ensure<Rigidbody>(t);
                rb.mass = 0.05f;
                rb.useGravity = true;
                rb.collisionDetectionMode =
                    CollisionDetectionMode.ContinuousDynamic;
                var col = Ensure<CapsuleCollider>(t);
                col.radius = 0.012f;
                col.height = 0.55f;
                col.direction = 2; // Z
                col.sharedMaterial = wood;
                t.SetActive(false);
            }
            // Remove old static prop wrapper boxes (now real bodies).
            foreach (var n in new[] { "CrateCollider", "CartCollider",
                         "MirrorCollider" })
            {
                var go = GameObject.Find(n);
                if (go != null) Object.DestroyImmediate(go);
            }
            Debug.Log("[Realism] physics props wrapped");
        }

        private static GameObject WrapRoot(string name, out Bounds bounds)
        {
            var existing = GameObject.Find(name + "_Body");
            bounds = default;
            if (existing != null)
            {
                var col0 = existing.GetComponent<BoxCollider>();
                if (col0 != null) bounds = col0.bounds;
                return existing;
            }
            var go = GameObject.Find(name);
            if (go == null)
                foreach (var cand in Object.FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include))
                    if (cand.name == name) { go = cand; break; }
            if (go == null) { Debug.LogWarning("[Realism] missing " + name); return null; }
            if (go.transform.parent != null &&
                go.transform.parent.name == name + "_Body")
                return go.transform.parent.gameObject;
            bounds = GetBounds(go);
            var wrapper = new GameObject(name + "_Body");
            wrapper.transform.position = new Vector3(
                bounds.center.x, bounds.min.y, bounds.center.z);
            go.transform.SetParent(wrapper.transform, true);
            go.name = name + "_Visual";
            return wrapper;
        }

        private static void WrapPushable(string name, float mass, int pushers,
            PhysicsMaterial mat, bool freezeTilt = false)
        {
            var wrapper = WrapRoot(name, out var b);
            if (wrapper == null) return;
            var col = Ensure<BoxCollider>(wrapper);
            // Collider at least chest-high so a child pushes the crate
            // instead of depenetration-stepping on top of a low box.
            float colH = Mathf.Max(b.size.y, 0.55f);
            col.size = new Vector3(b.size.x, colH, b.size.z);
            col.center = new Vector3(0f, colH / 2f, 0f);
            col.sharedMaterial = mat;
            var rb = Ensure<Rigidbody>(wrapper);
            rb.mass = mass;
            rb.linearDamping = 0.35f;
            rb.angularDamping = 1.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (freezeTilt)
                rb.constraints = RigidbodyConstraints.FreezeRotationX |
                                 RigidbodyConstraints.FreezeRotationZ;
            var push = Ensure<PushableBody>(wrapper);
            push.requiredPushers = pushers; push.pushForcePerChild = 150f;
            wrapper.tag = "Untagged";
            Debug.Log($"[Realism] {name}: mass={mass} pushers={pushers} size={b.size}");
        }

        private static void WrapDynamic(string name, float mass,
            PhysicsMaterial mat)
        {
            var wrapper = WrapRoot(name, out var b);
            if (wrapper == null) return;
            var col = Ensure<BoxCollider>(wrapper);
            col.size = b.size;
            col.center = new Vector3(0f, b.size.y / 2f, 0f);
            col.sharedMaterial = mat;
            var rb = Ensure<Rigidbody>(wrapper);
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private static void StaticCollider(string name, PhysicsMaterial mat)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            if (go.GetComponentInChildren<Collider>(true) != null &&
                name != "MirrorPortal") return;
            var b = GetBounds(go);
            var holder = new GameObject(name + "_Collider");
            holder.transform.position = b.center;
            var col = holder.AddComponent<BoxCollider>();
            col.size = b.size;
            col.sharedMaterial = mat;
        }

        // ---------- characters / umbrella ----------
        private static void FixCharacters()
        {
            foreach (var n in new[] { "Archer", "Tinkerer" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var cc = go.GetComponent<CharacterController>();
                cc.radius = 0.15f;
                cc.skinWidth = 0.02f;
                cc.stepOffset = 0.04f; // cannot step onto pushable crates
                cc.slopeLimit = 50f;
                cc.minMoveDistance = 0f;
                var ctrl = go.GetComponent<WeightedChildController>();
                var anim = go.GetComponentInChildren<Animator>(true);
                if (ctrl != null && anim != null)
                {
                    ctrl.modelRoot = anim.transform;
                    ctrl.modelYawOffset = 0f;
                }
                go.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // face east
            }

            // Umbrella: canopy horizontal overhead, handle down to hand.
            var tinkCap = GameObject.Find("Tinkerer")?
                .GetComponentsInChildren<Renderer>(true);
            if (tinkCap != null)
                foreach (var r in tinkCap)
                    if (r.name == "cap" && r.transform.localScale.x > 0.7f)
                        r.transform.localScale *= 0.62f;
            var archer = GameObject.Find("Archer");
            var glider = archer.GetComponent<UmbrellaGlider>();
            var visual = GameObject.Find("UmbrellaVisual");
            if (glider != null && visual != null)
            {
                visual.transform.SetParent(archer.transform, false);
                visual.transform.localPosition = new Vector3(0f, 1.05f, 0.05f);
                visual.transform.localRotation = Quaternion.identity;
                var open = FindDeep(visual.transform, "UmbrellaOpen");
                var closed = FindDeep(visual.transform, "UmbrellaClosed");
                if (open != null)
                {
                    // Sketchfab canopy plane is vertical (XY); lay it flat.
                    open.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    open.localPosition = Vector3.zero;
                }
                if (closed != null)
                {
                    closed.localRotation = Quaternion.identity;
                    closed.localPosition = new Vector3(0f, -0.25f, 0f);
                }
                glider.visualRoot = visual.transform;
                glider.openVisual = open != null ? open.gameObject : glider.openVisual;
                glider.closedVisual = closed != null ? closed.gameObject : glider.closedVisual;
                glider.terminalFallSpeed = 1.2f;
                var anim = archer.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.isHuman)
                    glider.handAnchor = anim.GetBoneTransform(
                        HumanBodyBones.RightHand);
                if (open != null) open.gameObject.SetActive(false);
                if (closed != null) closed.gameObject.SetActive(true);
                Debug.Log($"[Realism] umbrella openBounds=" +
                    (open != null ? GetBounds(open.gameObject).size.ToString() : "-"));
            }
        }

        private static void FixCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rig = cam.GetComponent<SplineDioramaCamera>();
            if (rig != null)
            {
                rig.offsetDirection = new Vector3(0f, 0.18f, -1f);
                rig.baseDistance = 4.1f;
                rig.minDistance = 3.6f;
                rig.maxDistance = 6.2f;
                rig.separationZoom = 0.55f;
                rig.interiorMaxAbsZ = 2.78f; // inside inner wall face z=3.0
                rig.interiorMaxY = 1.75f;
                rig.Snap();
            }
            cam.fieldOfView = 55f;
            Debug.Log($"[Realism] camera pos={cam.transform.position}");
        }

        // ---------- helpers ----------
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

        private static Bounds GetBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        private static void FixMaterials(GameObject go, string assetId)
        {
            var extracted = new Dictionary<string, Material>();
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
                    if (mats[i] != null &&
                        extracted.TryGetValue(mats[i].name, out var ext))
                        mats[i] = ext;
                r.sharedMaterials = mats;
            }
        }
    }
}
