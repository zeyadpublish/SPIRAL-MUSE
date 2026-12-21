using System.Collections.Generic;
using System.Text;
using Spiral.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

namespace Spiral.Editor
{
    /// <summary>
    /// SPIRAL PlaytimeAuditor. Scans the loaded scenes (the 4 additive Act
    /// sub-scenes of a chapter when auditing a chapter) and checks the
    /// per-chapter quotas from GAME_DESIGN_DOC.md:
    ///   >= 32 room zones, >= 1600 m camera rail, 8-10 co-op puzzles,
    ///   5-6 stealth arenas, 2-3 chases, 1 boss with >= 3 phases,
    ///   >= 5 secrets, >= 80 estimated minutes.
    /// Plus the mandatory Zero-Primitive Check: FAIL if any visible
    /// MeshRenderer uses a Unity default primitive mesh (Sketchfab-only
    /// policy; invisible colliders/triggers as wrappers are fine).
    ///
    /// Estimated playtime formula (minutes):
    ///   railMeters / 40            (exploration pace along the rail)
    ///   + sum(CoopPuzzleController.estimatedMinutes, default 3)
    ///   + sum(StealthArenaZone.estimatedMinutes,     default 2)
    ///   + sum(ChaseSequenceController.estimatedMinutes, default 1.5)
    ///   + sum(BossPhaseController.estimatedMinutes,  default 6)
    ///   + secrets * 1
    /// At minimum quotas: 40 + 24 + 10 + 3 + 6 + 5 = 88 min (>= 80 PASS).
    /// </summary>
    public class PlaytimeAuditor : EditorWindow
    {
        public struct Row
        {
            public string metric;
            public string actual;
            public string quota;
            public bool pass;
        }

        public class Report
        {
            public readonly List<Row> rows = new List<Row>();
            public readonly List<string> primitiveOffenders = new List<string>();
            public int rooms, puzzles, stealth, chases, bosses, secrets;
            public int bossPhases;
            public float railMeters, estimatedMinutes;
            public bool overallPass;

            public string ToTable()
            {
                var sb = new StringBuilder();
                sb.AppendLine("| Metric | Actual | Quota | Result |");
                sb.AppendLine("|---|---|---|---|");
                foreach (var r in rows)
                    sb.AppendLine($"| {r.metric} | {r.actual} | {r.quota} | {(r.pass ? "PASS" : "FAIL")} |");
                if (primitiveOffenders.Count > 0)
                {
                    sb.AppendLine("Zero-Primitive offenders:");
                    foreach (var o in primitiveOffenders) sb.AppendLine("  - " + o);
                }
                sb.AppendLine($"OVERALL: {(overallPass ? "PASS" : "FAIL")}");
                return sb.ToString();
            }
        }

        private static readonly HashSet<string> PrimitiveMeshNames = new HashSet<string>
        {
            "Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad"
        };

        private Report _report;
        private Vector2 _scroll;

        [MenuItem("SPIRAL/Playtime Auditor")]
        public static void Open()
        {
            var w = GetWindow<PlaytimeAuditor>("Playtime Auditor");
            w._report = AuditLoadedScenes();
            w.Show();
        }

        /// <summary>Audit all currently loaded scenes. Also callable headless.</summary>
        public static Report AuditLoadedScenes()
        {
            var report = new Report();
            float puzzleMin = 0f, stealthMin = 0f, chaseMin = 0f, bossMin = 0f;

            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    report.rooms += root.GetComponentsInChildren<RoomZone>(true).Length;

                    foreach (var p in root.GetComponentsInChildren<CoopPuzzleController>(true))
                    { report.puzzles++; puzzleMin += p.estimatedMinutes; }

                    foreach (var a in root.GetComponentsInChildren<StealthArenaZone>(true))
                    { report.stealth++; stealthMin += a.estimatedMinutes; }

                    foreach (var c in root.GetComponentsInChildren<ChaseSequenceController>(true))
                    { report.chases++; chaseMin += c.estimatedMinutes; }

                    foreach (var b in root.GetComponentsInChildren<BossPhaseController>(true))
                    {
                        report.bosses++;
                        report.bossPhases = Mathf.Max(report.bossPhases, b.phaseCount);
                        bossMin += b.estimatedMinutes;
                    }

                    report.secrets += root.GetComponentsInChildren<SecretCollectible>(true).Length;

                    foreach (var sc in root.GetComponentsInChildren<SplineContainer>(true))
                    {
                        foreach (var spline in sc.Splines)
                            report.railMeters += SplineUtility.CalculateLength(
                                spline, sc.transform.localToWorldMatrix);
                    }

                    // Zero-Primitive Check: visible MeshRenderers only.
                    foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr == null || !mr.enabled || !mf.gameObject.activeInHierarchy)
                            continue;
                        var mesh = mf.sharedMesh;
                        if (mesh == null) continue;
                        string path = AssetDatabase.GetAssetPath(mesh);
                        bool isDefaultPrimitive =
                            PrimitiveMeshNames.Contains(mesh.name) &&
                            (string.IsNullOrEmpty(path) ||
                             path.StartsWith("Library/unity default resources") ||
                             path.StartsWith("Resources/unity_builtin_extra"));
                        if (isDefaultPrimitive)
                            report.primitiveOffenders.Add(
                                $"{scene.name}/{GetPath(mf.transform)} uses default '{mesh.name}' mesh");
                    }
                }
            }

            report.estimatedMinutes =
                report.railMeters / 40f + puzzleMin + stealthMin + chaseMin + bossMin
                + report.secrets * 1f;

            void Add(string metric, string actual, string quota, bool pass) =>
                report.rows.Add(new Row { metric = metric, actual = actual, quota = quota, pass = pass });

            Add("Room zones", report.rooms.ToString(), ">= 32", report.rooms >= 32);
            Add("Camera rail", $"{report.railMeters:F1} m", ">= 1600 m", report.railMeters >= 1600f);
            Add("Co-op puzzles", report.puzzles.ToString(), "8-10",
                report.puzzles >= 8 && report.puzzles <= 10);
            Add("Stealth arenas", report.stealth.ToString(), "5-6",
                report.stealth >= 5 && report.stealth <= 6);
            Add("Chases", report.chases.ToString(), "2-3",
                report.chases >= 2 && report.chases <= 3);
            Add("Boss (phases)", $"{report.bosses} ({report.bossPhases})", "1 (>= 3 phases)",
                report.bosses == 1 && report.bossPhases >= 3);
            Add("Secrets", report.secrets.ToString(), ">= 5", report.secrets >= 5);
            Add("Estimated playtime", $"{report.estimatedMinutes:F1} min", ">= 80 min",
                report.estimatedMinutes >= 80f);
            Add("Zero-Primitive Check",
                report.primitiveOffenders.Count == 0 ? "clean" : $"{report.primitiveOffenders.Count} offender(s)",
                "0 visible primitives", report.primitiveOffenders.Count == 0);

            report.overallPass = report.rows.TrueForAll(r => r.pass);
            return report;
        }

        /// <summary>Open every enabled build scene additively, audit, log the table.</summary>
        [MenuItem("SPIRAL/Audit Build Scenes")]
        public static void AuditBuildScenesMenu()
        {
            var report = AuditBuildScenes();
            Debug.Log("[PlaytimeAuditor] Build scenes audit:\n" + report.ToTable());
        }

        public static Report AuditBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            bool first = true;
            foreach (var s in scenes)
            {
                if (!s.enabled) continue;
                EditorSceneManager.OpenScene(s.path,
                    first ? OpenSceneMode.Single : OpenSceneMode.Additive);
                first = false;
            }
            return AuditLoadedScenes();
        }

        private static string GetPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            while (t.parent != null) { t = t.parent; sb.Insert(0, t.name + "/"); }
            return sb.ToString();
        }

        private void OnGUI()
        {
            if (GUILayout.Button("Re-audit loaded scenes"))
                _report = AuditLoadedScenes();
            if (_report == null) { EditorGUILayout.LabelField("No audit yet."); return; }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("Metric", EditorStyles.boldLabel);
            foreach (var r in _report.rows)
            {
                var prev = GUI.color;
                GUI.color = r.pass ? Color.green : Color.red;
                EditorGUILayout.LabelField(
                    $"{(r.pass ? "PASS" : "FAIL")}  {r.metric}: {r.actual}  (quota {r.quota})");
                GUI.color = prev;
            }
            foreach (var o in _report.primitiveOffenders)
                EditorGUILayout.LabelField("  primitive: " + o);
            EditorGUILayout.LabelField(
                $"OVERALL: {(_report.overallPass ? "PASS" : "FAIL")}", EditorStyles.boldLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}
