using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збірка гри для Windows: меню Tools → Arcane Towers → Build Windows (.exe)
    /// або з командного рядка: -executeMethod ArcaneTowers.EditorTools.BuildTools.BuildWindows
    /// Результат: Builds/Windows/ArcaneTowers.exe (папка Builds не потрапляє в git).
    /// </summary>
    public static class BuildTools
    {
        private const string OutputPath = "Builds/Windows/ArcaneTowers.exe";

        [MenuItem("Tools/Arcane Towers/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = "Dmytro Sosnovets";
            PlayerSettings.productName = "Arcane Towers";

            // Вертикальне вікно, як у мобільних тактичних іграх; розмір можна змінювати мишею.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[Arcane Towers] Збірка: {summary.result}, {summary.totalSize / (1024 * 1024)} МБ, " +
                      $"помилок {summary.totalErrors}, файл {OutputPath}");

            if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
