using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System.Linq;

namespace Spiral.Editor
{
    public static class WindowsBuild
    {
        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Debug.Log("WINDOWS_BUILD scenes=" + string.Join(",", scenes));
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Windows"));
            Directory.CreateDirectory(outDir);
            // Burst AOT OOM-killed on this VM (exit 137); Mono player runs
            // jobs uncompiled fine for a test build.
            try
            {
                var t = System.Type.GetType("Unity.Burst.Editor.BurstPlatformAotSettings, Unity.Burst.Editor");
                var get = t.GetMethod("GetOrCreateSettings", new[] { typeof(BuildTargetGroup) });
                var settings = get.Invoke(null, new object[] { BuildTargetGroup.Standalone });
                t.GetProperty("EnableBurstCompilation").SetValue(settings, false);
                t.GetMethod("Save", System.Type.EmptyTypes).Invoke(settings, null);
                Debug.Log("WINDOWS_BUILD burst AOT disabled");
            }
            catch (System.Exception e) { Debug.LogWarning("burst disable failed: " + e.Message); }
            PlayerSettings.stripEngineCode=false; PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone,ManagedStrippingLevel.Disabled); PlayerSettings.productName = "SPIRAL";
            PlayerSettings.companyName = "Little Color Club";
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outDir, "SPIRAL.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("WINDOWS_BUILD result=" + report.summary.result +
                      " size=" + report.summary.totalSize +
                      " errors=" + report.summary.totalErrors +
                      " warnings=" + report.summary.totalWarnings +
                      " time=" + report.summary.totalTime);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
