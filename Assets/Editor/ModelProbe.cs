using System.Text;
using UnityEditor;
using UnityEngine;

namespace Spiral.Editor
{
    /// <summary>Headless probe: log hierarchy + world bounds of Core FBX models.</summary>
    public static class ModelProbe
    {
        public static void DumpCoreModels()
        {
            string[] names =
            {
                "CORE_Env_DungeonCorridor", "CORE_Env_AncientRuins_Backup",
                "CORE_Char_Archer", "CORE_Char_Tinkerer", "CORE_Prop_Crate",
                "CORE_Prop_Cart", "CORE_Prop_Lantern", "CORE_Prop_Lever",
                "CORE_Prop_Valve", "CORE_Prop_Bottle", "CORE_Prop_MirrorPortal",
                "CORE_Collectible_SpiralStatue"
            };
            var sb = new StringBuilder();
            foreach (var n in names)
            {
                var path = $"Assets/Models/Core/{n}.fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { sb.AppendLine($"{n}: MISSING"); continue; }
                var go = Object.Instantiate(prefab);
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                var bounds = new Bounds();
                bool first = true;
                int tris = 0;
                foreach (var r in renderers)
                {
                    if (first) { bounds = r.bounds; first = false; }
                    else bounds.Encapsulate(r.bounds);
                    var mf = r.GetComponent<MeshFilter>();
                    var smr = r as SkinnedMeshRenderer;
                    var mesh = mf != null ? mf.sharedMesh : smr != null ? smr.sharedMesh : null;
                    if (mesh != null) tris += mesh.triangles.Length / 3;
                }
                sb.AppendLine($"{n}: renderers={renderers.Length} tris={tris} " +
                    $"bounds center={bounds.center} size={bounds.size} min={bounds.min} max={bounds.max}");
                DumpChildren(go.transform, 1, sb, n.Contains("Dungeon") ? 6 : 1);
                Object.DestroyImmediate(go);
            }
            Debug.Log("[ModelProbe]\n" + sb);
        }

        private static void DumpChildren(Transform t, int depth, StringBuilder sb, int maxDepth)
        {
            if (depth > maxDepth) return;
            foreach (Transform c in t)
            {
                var r = c.GetComponent<Renderer>();
                sb.AppendLine($"{new string(' ', depth * 2)}{c.name} pos={c.localPosition} " +
                    $"scale={c.localScale}" +
                    (r != null ? $" boundsSize={r.bounds.size} boundsCenter={r.bounds.center}" : ""));
                DumpChildren(c, depth + 1, sb, maxDepth);
            }
        }
    }
}
