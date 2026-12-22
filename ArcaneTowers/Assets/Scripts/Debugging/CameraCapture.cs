using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArcaneTowers
{
    /// <summary>Зберігає те, що бачить камера (разом з інтерфейсом), у PNG — для перевірки вигляду й скріншотів.</summary>
    public static class CameraCapture
    {
        public static void SavePng(Camera camera, string path, int width, int height, bool applyLayout = true)
        {
            Texture2D image = Take(camera, width, height, applyLayout);
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }

        private static Texture2D Take(Camera camera, int width, int height, bool applyLayout)
        {
            RenderTexture active = RenderTexture.active;

            // Рендер у HDR-текстуру (інакше зникне сяйво) з тим самим згладжуванням, що й на екрані, потім — у звичайні 8 біт.
            var hdr = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 4 };
            RenderTexture ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

            // Камера інтерфейсу малює в ту саму текстуру.
            var cameras = new List<Camera> { camera };
            cameras.AddRange(camera.GetUniversalAdditionalCameraData().cameraStack);
            foreach (Camera c in cameras) c.targetTexture = hdr;

            // Розкладка під розмір знімка, а після нього — назад під екран.
            ResponsiveLayout layout = applyLayout ? ResponsiveLayout.Instance : null;
            if (layout != null) layout.Apply(width / (float)height);
            Canvas.ForceUpdateCanvases();
            RenderPipelineManager.beginCameraRendering += DrawInterface;
            camera.Render();
            RenderPipelineManager.beginCameraRendering -= DrawInterface;
            Graphics.Blit(hdr, ldr);

            RenderTexture.active = ldr;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = active;

            foreach (Camera c in cameras) c.targetTexture = null;
            if (layout != null) layout.Apply(layout.CurrentAspect);
            RenderTexture.ReleaseTemporary(ldr);
            hdr.Release();
            Object.DestroyImmediate(hdr);
            return image;
        }

        /// <summary>Поза звичайним кадром Unity сама не додає інтерфейс у камеру поверх сцени — просимо явно.</summary>
        private static void DrawInterface(ScriptableRenderContext _, Camera camera)
        {
            if (camera.GetUniversalAdditionalCameraData().renderType == CameraRenderType.Overlay)
                ScriptableRenderContext.EmitGeometryForCamera(camera);
        }
    }
}
