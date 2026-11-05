using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Доступ до графіки Kenney за номерами/назвами файлів і генерація синіх версій споруд для гравця.
    /// </summary>
    public static class ArtLibrary
    {
        private const string Medieval = "Assets/Art/Kenney/MedievalRTS";
        private const string Particles = "Assets/Art/Kenney/Particles";
        private const string Smoke = "Assets/Art/Kenney/Smoke";
        private const string Generated = "Assets/Art/Kenney/Generated";

        public static Sprite Tile(int number) => Load($"{Medieval}/Tile/medievalTile_{number:00}.png");
        public static Sprite Unit(int number) => Load($"{Medieval}/Unit/medievalUnit_{number:00}.png");
        public static Sprite Structure(int number) => Load($"{Medieval}/Structure/medievalStructure_{number:00}.png");
        public static Sprite Environment(int number) => Load($"{Medieval}/Environment/medievalEnvironment_{number:00}.png");
        public static Sprite Particle(string name) => Load($"{Particles}/{name}.png");

        /// <summary>Кадри анімації з папки Smoke (наприклад, Explosion/explosion00..08).</summary>
        public static Sprite[] SmokeFrames(string folder, string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                frames[i] = Load($"{Smoke}/{folder}/{prefix}{i:00}.png");
            return frames;
        }

        /// <summary>
        /// Синя версія споруди: червоні/помаранчеві дахи й прапори перефарбовуються в синій.
        /// Файл створюється в Assets/Art/Kenney/Generated один раз і далі береться готовим.
        /// </summary>
        public static Sprite BlueStructure(int number)
        {
            string source = $"{Medieval}/Structure/medievalStructure_{number:00}.png";
            string target = $"{Generated}/medievalStructure_{number:00}_blue.png";
            if (!File.Exists(target))
            {
                EditorAssetUtils.EnsureFolder(Generated);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(File.ReadAllBytes(source));
                RecolorToBlue(texture);
                File.WriteAllBytes(target, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            }
            return Load(target);
        }

        /// <summary>Замінює червоно-помаранчеві відтінки синіми, зберігаючи яскравість і тіні.</summary>
        public static void RecolorToBlue(Texture2D texture)
        {
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.a == 0) continue;

                Color.RGBToHSV(p, out float h, out float s, out float v);
                bool reddish = (h < 0.06f || h > 0.94f) && s > 0.35f && v > 0.25f;
                if (!reddish) continue;

                Color blue = Color.HSVToRGB(0.6f, Mathf.Min(1f, s * 0.95f), v);
                pixels[i] = new Color32((byte)(blue.r * 255f), (byte)(blue.g * 255f), (byte)(blue.b * 255f), p.a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private static Sprite Load(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError("[Arcane Towers] Не знайдено спрайт: " + path);
            return sprite;
        }
    }
}
