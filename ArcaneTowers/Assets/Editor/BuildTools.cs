using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збірка гри для Windows: меню Tools → Arcane Towers → Build Windows (.exe)
    /// або з командного рядка: -executeMethod ArcaneTowers.EditorTools.BuildTools.BuildWindows
    /// Результат: Builds/Windows/FutureArena.exe (папка Builds не потрапляє в git).
    /// </summary>
    public static class BuildTools
    {
        private const string OutputPath = "Builds/Windows/FutureArena.exe";

        [MenuItem("Tools/Arcane Towers/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = "Dmytro Sosnovets";
            PlayerSettings.productName = "Future Arena"; // нова назва гри (код лишився в просторі імен ArcaneTowers)

            // Вікно 16:9; розмір можна змінювати мишею — інтерфейс перебудується навіть під вертикальний екран.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.show = false;
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icons/AppIcon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); // один для всіх розмірів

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
