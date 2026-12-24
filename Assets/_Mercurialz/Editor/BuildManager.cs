using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    /// <summary>Release builds. Set MERCURIALZ_BROTLI=1 for a smaller WebGL build that needs server headers.</summary>
    public static class BuildManager
    {
        public const string WindowsDir = "Builds/Windows", WebDir = "Builds/WebGL", Exe = "CosplayRescue.exe";

        public static void BuildWindows()
        {
            Check(BuildTarget.StandaloneWindows64);
            Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, WindowsDir, WindowsDir + "/" + Exe);
            // Debug symbol folders are not part of a release.
            foreach (var d in Directory.GetDirectories(WindowsDir, "*_DoNotShip").Concat(Directory.GetDirectories(WindowsDir, "*DontShipItWithYourGame*"))) Directory.Delete(d, true);
        }

        public static void BuildWebGL()
        {
            Check(BuildTarget.WebGL);
            bool brotli = Environment.GetEnvironmentVariable("MERCURIALZ_BROTLI") == "1";
            PlayerSettings.WebGL.compressionFormat = brotli ? WebGLCompressionFormat.Brotli : WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = !brotli;
            Build(BuildTarget.WebGL, BuildTargetGroup.WebGL, WebDir, WebDir);
        }

        static void Check(BuildTarget t)
        {
            var problems = ProjectValidator.Run(t);
            if (problems.Count == 0) return;
            foreach (var p in problems) Debug.LogError("[Mercurialz] " + p);
            throw new Exception("[Mercurialz] Build stopped: validation found " + problems.Count + " problem(s)");
        }

        static void Build(BuildTarget target, BuildTargetGroup group, string dir, string location)
        {
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = GameManager.AllScenes.Select(s => Paths.Scenes + s + ".unity").ToArray(),
                locationPathName = location, target = target, targetGroup = group, options = BuildOptions.None
            });
            var s2 = report.summary;
            long disk = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            Debug.Log($"[Mercurialz] Build {target}: {s2.result}, errors {s2.totalErrors}, warnings {s2.totalWarnings}, time {s2.totalTime.TotalSeconds:F0}s, on disk {disk / 1048576f:F1} MB");
            if (s2.result != BuildResult.Succeeded) throw new Exception("[Mercurialz] Build failed for " + target);
        }
    }
}
