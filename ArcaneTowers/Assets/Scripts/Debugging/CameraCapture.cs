using System.IO;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Зберігає зображення з камери у PNG (для перевірки вигляду сцени і скріншотів).</summary>
    public static class CameraCapture
    {
        public static void SavePng(Camera camera, string path, int width = 720, int height = 1280)
        {
            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;

            // Розкладка під розмір знімка (вертикальний / широкий), а після знімка — назад під екран.
            ResponsiveLayout layout = ResponsiveLayout.Instance;
            if (layout != null) layout.Apply(width / (float)height);
            Canvas.ForceUpdateCanvases();

            camera.targetTexture = renderTexture;
            camera.Render();

            if (layout != null && Screen.height > 0) layout.Apply(Screen.width / (float)Screen.height);

            RenderTexture.active = renderTexture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, image.EncodeToPNG());

            Object.DestroyImmediate(image);
            renderTexture.Release();
            Object.DestroyImmediate(renderTexture);
        }
    }
}
