using System.Collections.Generic;
using Spiral.Coop;
using Spiral.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>
    /// Realism Fix 2 (Zeyad v2 review): wall colliders that visibly match
    /// the visual walls, grab handles on designated pushables only,
    /// non-pushable props static. Forward-only locomotion is in
    /// WeightedChildController.
    /// </summary>
    public static class RealismFix2Builder
    {
        private const string ScenePath = "Assets/Scenes/Testbed.unity";

        [MenuItem("SPIRAL/Realism Fix 2 Build")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var stone = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(
                "Assets/PhysicsMaterials/Stone.physicMaterial");
            AuditAndFitWalls(stone);
            AddHandles();
            MakeNonPushablesStatic();
            FixCharacters();
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Realism2] Build complete");
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static void AuditAndFitWalls(PhysicsMaterial stone)
        {
            // Audit: raycast from room centre toward each wall.
            Physics.SyncTransforms();
            foreach (var (name, dir) in new[]
            {
                ("north", Vector3.forward), ("south", Vector3.back),
                ("east", Vector3.right), ("west", Vector3.left)
            })
            {
                var origin = new Vector3(0f, 0.6f, 0f);
                if (Physics.Raycast(origin, dir, out var hit, 30f, ~0,
                        QueryTriggerInteraction.Ignore))
                    Debug.Log($"[Realism2] audit {name}: hit {hit.collider.name} " +
                              $"at {hit.distance:F2}m point={hit.point}");
                else
                    Debug.LogWarning($"[Realism2] audit {name}: NO HIT (gap!)");
            }

            // Fitted invisible box colliders exactly at the VISUAL inner
            // faces of the split Sketchfab walls (wrapper colliders are
            // allowed; mesh colliders remain too). Contact now happens
            // precisely where the eye sees the wall — no gap, no offset.
            FitWall("NorthWall (Sketchfab kitbash)", stone, axis: 2, innerSign: -1);
            FitWall("SouthWall (Sketchfab kitbash)", stone, axis: 2, innerSign: +1);
            FitWall("EndWalls (Sketchfab kitbash)", stone, axis: 0, innerSign: 0);

            // Floor slab top at y=0.
            var floor = EnsureBox("FloorFitCollider",
                new Vector3(0f, -0.25f, 0f), new Vector3(32f, 0.5f, 9f), stone);
            Debug.Log("[Realism2] floor fit " + floor.name);
        }

        private static void FitWall(string wallName, PhysicsMaterial stone,
            int axis, int innerSign)
        {
            var wall = GameObject.Find(wallName);
            if (wall == null) { Debug.LogWarning("[Realism2] missing " + wallName); return; }
            var b = RendererBounds(wall);
            Debug.Log($"[Realism2] {wallName} visual bounds center={b.center} size={b.size}");
            if (axis == 2)
            {
                // Inner face = side facing room centre (z=0).
                float innerZ = innerSign < 0 ? b.min.z : b.max.z;
                float thickness = 0.6f;
                float centerZ = innerZ - innerSign * thickness / 2f;
                EnsureBox(wallName.Split(' ')[0] + "FitCollider",
                    new Vector3(b.center.x, 1.7f, centerZ),
                    new Vector3(b.size.x + 1f, 3.6f, thickness), stone);
                Debug.Log($"[Realism2] {wallName} inner face z={innerZ:F2}");
            }
            else
            {
                // End walls: two slabs at x extremes of bounds.
                float t = 0.6f;
                EnsureBox("EastFitCollider",
                    new Vector3(b.max.x - t / 2f + 0.0f, 1.7f, b.center.z),
                    new Vector3(t, 3.6f, b.size.z + 1f), stone);
                EnsureBox("WestFitCollider",
                    new Vector3(b.min.x + t / 2f, 1.7f, b.center.z),
                    new Vector3(t, 3.6f, b.size.z + 1f), stone);
                Debug.Log($"[Realism2] EndWalls x range {b.min.x:F2}..{b.max.x:F2}");
            }
        }

        private static GameObject EnsureBox(string name, Vector3 pos,
            Vector3 size, PhysicsMaterial mat)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.sharedMaterial = mat;
            return go;
        }

        private static void AddHandles()
        {
            AddHandleTo("Crate_Body", "CrateHandle", zOffset: 0f);
            var crateBody = GameObject.Find("Crate_Body");
            if (crateBody != null)
            {
                var pb = crateBody.GetComponent<PushableBody>();
                if (pb != null) pb.pushForcePerChild = 125f;
                var rb = crateBody.GetComponent<Rigidbody>();
                if (rb != null) { rb.mass = 8f; rb.linearDamping = 0.8f; rb.angularDamping = 8f; }
                var cc2 = crateBody.GetComponent<BoxCollider>();
                if (cc2 != null)
                {
                    var pm = new PhysicsMaterial("PushableWood")
                    { dynamicFriction = 0.38f, staticFriction = 0.45f, bounciness = 0.02f };
                    cc2.sharedMaterial = pm;
                }
            }
            AddHandleTo("Cart_Body", "CartHandle_L", zOffset: -0.38f);
            AddHandleTo("Cart_Body", "CartHandle_R", zOffset: 0.38f);
        }

        private static void AddHandleTo(string bodyName, string handleName,
            float zOffset)
        {
            var body = GameObject.Find(bodyName);
            if (body == null) { Debug.LogWarning("[Realism2] no " + bodyName); return; }
            var old = body.transform.Find(handleName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var col = body.GetComponent<BoxCollider>();
            float halfX = col != null ? col.size.x / 2f : 0.3f;
            float topY = col != null ? col.size.y : 0.6f;

            // Visible handle: Sketchfab lever mesh laid horizontal as a
            // grab bar on the west face, at child hand height.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Models/Core/CORE_Prop_Lever.fbx");
            var handle = Object.Instantiate(prefab, body.transform);
            handle.name = handleName;
            handle.transform.localPosition =
                new Vector3(-halfX - 0.10f, Mathf.Min(0.48f, topY * 0.8f), zOffset);
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Normalize bar length to ~0.55 m across Z.
            var b = RendererBounds(handle);
            float s = 0.55f / Mathf.Max(0.01f, Mathf.Max(b.size.y, b.size.z));
            handle.transform.localScale *= s;
            FixMaterials(handle, "CORE_Prop_Lever");
            foreach (var c in handle.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            var ph = handle.AddComponent<PushHandle>();
            ph.body = body.GetComponent<PushableBody>();
            ph.localAxis = Vector3.right; // push east, pull west
            ph.grabRadius = 0.65f;
            Debug.Log($"[Realism2] handle {handleName} on {bodyName} " +
                      $"local={handle.transform.localPosition}");
        }

        private static void FixMaterials(GameObject go, string assetId)
        {
            // Reuse Phase1b materials if present.
            var mats = AssetDatabase.FindAssets("t:Material",
                new[] { $"Assets/Materials/{assetId}" });
            if (mats.Length == 0) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                AssetDatabase.GUIDToAssetPath(mats[0]));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
        }

        private static void MakeNonPushablesStatic()
        {
            // Only Crate + Cart (handled) are pushable. Everything else:
            // static/kinematic — bumping it moves nothing.
            foreach (var name in new[] { "DebrisCrate_Body", "Bottle_Body",
                         "DebrisBottle_Body" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                var push = go.GetComponent<PushableBody>();
                if (push != null) Object.DestroyImmediate(push);
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
                Debug.Log("[Realism2] static: " + name);
            }
        }

        private static void FixCharacters()
        {
            foreach (var n in new[] { "Archer", "Tinkerer" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var cc = go.GetComponent<CharacterController>();
                cc.radius = 0.17f;      // body visibly stops before wall
                cc.skinWidth = 0.015f;
                cc.stepOffset = 0.04f;
                cc.minMoveDistance = 0f;
                var ctrl = go.GetComponent<WeightedChildController>();
                if (ctrl != null) ctrl.turnSpeed = 500f;
            }
        }
    }
}
