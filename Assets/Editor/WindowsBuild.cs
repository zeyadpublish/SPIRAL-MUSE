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
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => s.path).ToArray();
            string outDir = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(outDir);
            Debug.Log("WINDOWS_BUILD scenes=" + string.Join(",", scenes));
            try
            {
                System.Type t = null;
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    t = asm.GetType("Unity.Burst.Editor.BurstPlatformAotSettings");
                    if (t != null) break;
                }
                if (t != null)
                {
                    var bf = System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Static |
                        System.Reflection.BindingFlags.Instance;
                    var get = t.GetMethods(bf).First(m => m.Name == "GetOrCreateSettings");
                    object settings = null;
                    foreach (var args in new object[][] {
                        new object[] { (BuildTarget?)BuildTarget.StandaloneWindows64, true },
                        new object[] { (BuildTarget?)BuildTarget.StandaloneWindows64, false },
                        new object[] { null, true }, new object[] { null, false } })
                    {
                        try { settings = get.Invoke(null, args); } catch { }
                        Debug.Log("WINDOWS_BUILD burst settings=" +
                            (settings == null ? "null" : settings.ToString()));
                        if (settings != null) break;
                    }
                    if (settings == null)
                        settings = ScriptableObject.CreateInstance(t);
                    var fld = t.GetField("EnableBurstCompilation", bf);
                    Debug.Log("WINDOWS_BUILD burst field=" +
                        (fld == null ? "null" : fld.Name));
                    fld.SetValue(settings, false);
                    t.GetMethods(bf).First(m => m.Name == "Save").Invoke(settings,
                        new object[] { (BuildTarget?)BuildTarget.StandaloneWindows64 });
                    Debug.Log("WINDOWS_BUILD burst AOT disabled");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("burst disable failed: " + e.Message);
            }
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SetManagedStrippingLevel(
                BuildTargetGroup.Standalone, ManagedStrippingLevel.Disabled);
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
            EditorApplication.Exit(
                report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
