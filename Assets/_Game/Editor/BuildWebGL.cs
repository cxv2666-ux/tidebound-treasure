#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
            if (Resources.Load<Font>("Fonts/NotoSansTC") == null)
                throw new InvalidOperationException("The bundled Traditional Chinese UI font was not found in Resources/Fonts.");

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

            MakeResponsiveWebPlayer(outputDirectory);

            File.WriteAllText(
                Path.Combine(outputDirectory, "BUILD_INFO.txt"),
                $"Product: {PlayerSettings.productName}{Environment.NewLine}" +
                $"Unity: {Application.unityVersion}{Environment.NewLine}" +
                $"Scenes: {string.Join(", ", scenes)}{Environment.NewLine}" +
                $"Display: responsive 16:9, 1920 x 1080 reference{Environment.NewLine}" +
                $"Build size: {report.summary.totalSize / (1024f * 1024f):0.0} MiB{Environment.NewLine}");
            Debug.Log($"WebGL build succeeded: {outputDirectory} ({report.summary.totalSize / (1024f * 1024f):0.0} MiB)");
        }

        static void MakeResponsiveWebPlayer(string outputDirectory)
        {
            var htmlPath = Path.Combine(outputDirectory, "index.html");
            var html = File.ReadAllText(htmlPath);
            html = html.Replace(
                "<meta charset=\"utf-8\">",
                "<meta charset=\"utf-8\">\n    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0, viewport-fit=cover\">");

            const string desktopSizePattern = @"fullscreenContainer\.style\.width\s*=\s*""\d+px"";\s*fullscreenContainer\.style\.height\s*=\s*""\d+px"";";
            const string responsiveDesktopSize = @"function fitWebPlayer() {
          const scale = Math.min(window.innerWidth / 1920, window.innerHeight / 1080);
          fullscreenContainer.style.width = Math.floor(1920 * scale) + ""px"";
          fullscreenContainer.style.height = Math.floor(1080 * scale) + ""px"";
        }
        fitWebPlayer();
        window.addEventListener(""resize"", fitWebPlayer);";
            if (!Regex.IsMatch(html, desktopSizePattern))
                throw new InvalidOperationException("Could not find Unity's desktop canvas sizing block in index.html.");
            html = new Regex(desktopSizePattern).Replace(html, responsiveDesktopSize, 1);
            File.WriteAllText(htmlPath, html);

            var cssPath = Path.Combine(outputDirectory, "TemplateData", "style.css");
            File.AppendAllText(cssPath, @"

html, body {
  width: 100%;
  height: 100%;
  margin: 0;
  overflow: hidden;
  background: #143d43;
}
#unity-container.unity-desktop {
  position: fixed;
  left: 50%;
  top: 50%;
  transform: translate(-50%, -50%);
}
#unity-fullscreen-container { flex: none; }
#unity-canvas { display: block; }
#unity-footer { display: none; }
");
        }
    }
}
#endif
