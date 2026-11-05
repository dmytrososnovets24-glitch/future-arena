using System;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Знімок сцени Main у PNG з командного рядка:
    /// Unity.exe -batchmode -quit -projectPath ... -executeMethod ArcaneTowers.EditorTools.SceneCapture.CaptureMain -captureOut D:/shot.png
    /// </summary>
    public static class SceneCapture
    {
        public static void CaptureMain()
        {
            string output = GetArgument("-captureOut") ?? "Temp/scene.png";
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            CameraCapture.SavePng(Camera.main, output);
            Debug.Log("[Arcane Towers] Знімок сцени: " + output);
        }

        private static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
