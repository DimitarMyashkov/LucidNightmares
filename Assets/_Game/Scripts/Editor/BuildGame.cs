using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LucidNightmares.EditorTools
{
    /// <summary>Makes a game that runs without Unity, in the Builds folder. Test scenes are left out.</summary>
    public static class BuildGame
    {
        [MenuItem("Lucid Nightmares/Build for Linux")]
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/LucidNightmares.x86_64");

        [MenuItem("Lucid Nightmares/Build for Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/LucidNightmares.exe");

        private static void Build(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new System.InvalidOperationException(
                    $"Unity cannot build for {target} yet. Add its Build Support module in Unity Hub.");

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(SceneBuilder.GameScenes, path, target, BuildOptions.None);
            var summary = report.summary;
            Debug.Log($"BUILD {summary.result}: {summary.totalSize / (1024 * 1024)} MB at {path}, " +
                      $"{summary.totalErrors} errors");
            if (summary.result != BuildResult.Succeeded) throw new System.InvalidOperationException("The build failed.");
        }
    }
}
