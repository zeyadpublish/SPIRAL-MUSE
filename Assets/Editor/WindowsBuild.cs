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
            PlayerSettings.productName = "SPIRAL";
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
