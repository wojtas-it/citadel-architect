#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CitadelArchitect.EditorTools
{
    /// <summary>
    /// Budowanie gry do .exe (Windows 64-bit) jednym klikiem z edytora — bez zamykania Unity.
    /// Tools > Citadel > Build Windows (.exe). Output: Builds/Windows/CitadelArchitect.exe (obok folderu Assets).
    /// Sceny brane z Build Settings (wlaczone, w kolejnosci). Po sukcesie otwiera folder z buildem.
    ///
    /// Batch-mode (gdy Unity ZAMKNIETE), z terminala:
    ///   Unity.exe -batchmode -quit -projectPath "&lt;projekt&gt;" -executeMethod CitadelArchitect.EditorTools.BuildGame.BuildWindows
    /// </summary>
    public static class BuildGame
    {
        const string BuildSubdir = "Builds/Windows";
        const string ExeName = "CitadelArchitect.exe";

        [MenuItem("Tools/Citadel/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("BuildGame: brak włączonych scen w Build Settings (File > Build Settings).");
                return;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(projectRoot, BuildSubdir);
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, ExeName);

            Debug.Log($"BuildGame: buduję {ExeName} ({scenes.Length} scen) -> {outPath}");

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"BUILD OK: {outPath}  ({mb:F1} MB, czas {summary.totalTime}). Sceny: {string.Join(", ", scenes)}");
                EditorUtility.RevealInFinder(outPath);
            }
            else
            {
                Debug.LogError($"BUILD FAIL: {summary.result}, błędów: {summary.totalErrors}. Szczegóły w Console powyżej.");
            }
        }
    }
}
#endif
