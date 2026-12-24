using System;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    /// <summary>Editor menu and batch-mode entry points.</summary>
    public static class MercurialzMenu
    {
        [MenuItem("Mercurialz/Setup Project", priority = 1)]
        public static void SetupProject() => ProjectSetup.Run();

        [MenuItem("Mercurialz/Generate MVP Content", priority = 2)]
        public static void GenerateContent()
        {
            ContentGenerator.Run();
            SceneGenerator.Run();
            AssetDatabase.SaveAssets();
            Debug.Log("[Mercurialz] Content generated");
        }

        [MenuItem("Mercurialz/Validate Project", priority = 3)]
        public static void Validate()
        {
            var problems = ProjectValidator.Run();
            foreach (var p in problems) Debug.LogError("[Mercurialz] " + p);
            Debug.Log(problems.Count == 0 ? "[Mercurialz] Validation passed" : "[Mercurialz] Validation failed: " + problems.Count);
            if (problems.Count > 0 && Application.isBatchMode) throw new Exception("[Mercurialz] Validation failed");
        }

        [MenuItem("Mercurialz/Build Windows", priority = 20)]
        public static void BuildWindows() => BuildManager.BuildWindows();

        [MenuItem("Mercurialz/Build WebGL", priority = 21)]
        public static void BuildWebGL() => BuildManager.BuildWebGL();

        [MenuItem("Mercurialz/Build All Platforms", priority = 22)]
        public static void BuildAll() { BuildManager.BuildWindows(); BuildManager.BuildWebGL(); }

        /// <summary>Batch helper: setup, generate and validate in one editor session.</summary>
        public static void SetupAndGenerate() { SetupProject(); GenerateContent(); Validate(); }
    }
}
