using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FDSGAME.Editor
{
    /// <summary>
    /// Headless Android build entry point, invoked by CI with
    /// -executeMethod FDSGAME.Editor.BuildScript.BuildAndroid.
    /// Builds the enabled EditorBuildSettings scenes to
    /// build/Android/jp-game.apk (APK, not AAB) with Unity's default
    /// debug signing. Release signing is wired separately, not here.
    /// </summary>
    public static class BuildScript
    {
        public static void BuildAndroid()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException(
                    "BuildAndroid: no enabled scenes in EditorBuildSettings.");
            }

            string outputDir = Path.Combine(
                Directory.GetCurrentDirectory(), "build", "Android");
            Directory.CreateDirectory(outputDir);
            string apkPath = Path.Combine(outputDir, "jp-game.apk");

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log(
                $"[BuildScript] result={summary.result} " +
                $"totalSize={summary.totalSize} totalErrors={summary.totalErrors} " +
                $"output={summary.outputPath}");

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"BuildAndroid failed: result={summary.result}, " +
                    $"errors={summary.totalErrors}. See the build log.");
            }
        }
    }
}
