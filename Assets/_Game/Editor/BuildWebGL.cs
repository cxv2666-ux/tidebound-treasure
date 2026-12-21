#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tidebound.Editor
{
    public static class BuildWebGL
    {
        [MenuItem("Tidebound/Build WebGL")]
        public static void Build()
        {
            var outputDirectory = Environment.GetEnvironmentVariable("TIDEBOUND_WEBGL_OUTPUT");
            if (string.IsNullOrWhiteSpace(outputDirectory))
                outputDirectory = Path.Combine(Directory.GetCurrentDirectory(), "WebGLBuild");

            outputDirectory = Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(outputDirectory);

            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("No enabled scenes are listed in Build Settings.");

            PlayerSettings.productName = "潮汐尋寶：三島遠征";
            PlayerSettings.defaultWebScreenWidth = 1920;
            PlayerSettings.defaultWebScreenHeight = 1080;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDirectory,
                target = BuildTarget.WebGL,
                options = BuildOptions.StrictMode
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"WebGL build ended with {report.summary.result}; errors={report.summary.totalErrors}.");

            File.WriteAllText(
                Path.Combine(outputDirectory, "BUILD_INFO.txt"),
                $"Product: {PlayerSettings.productName}{Environment.NewLine}" +
                $"Unity: {Application.unityVersion}{Environment.NewLine}" +
                $"Scenes: {string.Join(", ", scenes)}{Environment.NewLine}" +
                $"Build size: {report.summary.totalSize / (1024f * 1024f):0.0} MiB{Environment.NewLine}");
            Debug.Log($"WebGL build succeeded: {outputDirectory} ({report.summary.totalSize / (1024f * 1024f):0.0} MiB)");
        }
    }
}
#endif
