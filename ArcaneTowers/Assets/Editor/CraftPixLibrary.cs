using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Доступ до графіки CraftPix і генерація червоних версій для ворога.
    /// Оригінальні ельфи й прапори зелені — це колір гравця; для ворога зелені й бірюзові
    /// відтінки автоматично перефарбовуються в червоні (шкіра, волосся, метал не змінюються).
    /// </summary>
    public static class CraftPixLibrary
    {
        public const string Root = "Assets/Art/CraftPix";
        private const string Generated = Root + "/Generated";

        public static readonly string[] Animations = { "idle", "walk", "attack", "hurt" };

        public static Sprite Load(string relativePath)
        {
            string path = $"{Root}/{relativePath}";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError("[Arcane Towers] Не знайдено спрайт: " + path);
            return sprite;
        }

        public static Sprite Tile(int number) => Load($"Volcano/Tiles/{number}.png");
        public static Sprite Layer(string name) => Load($"Volcano/Layers/{name}.png");
        public static Sprite Castle(int number) => Load($"Castle/castle_{number}.png");
        public static Sprite Stone(int number) => Load($"StoneTower/stone_{number}.png");

        /// <summary>Кадри анімації персонажа (idle / walk / attack / hurt).</summary>
        public static Sprite[] Frames(string character, string animation, bool enemy)
        {
            var frames = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                string relative = $"Elves/{character}/{animation}/{animation}_{i:00}.png";
                if (!File.Exists($"{Root}/{relative}")) break;
                frames.Add(enemy ? EnemyVersion(relative) : Load(relative));
            }
            return frames.ToArray();
        }

        public static Sprite Grave(string character, bool enemy)
        {
            string relative = $"Elves/{character}/grave.png";
            return enemy ? EnemyVersion(relative) : Load(relative);
        }

        /// <summary>Червона (ворожа) копія спрайта; створюється один раз у папці Generated.</summary>
        public static Sprite EnemyVersion(string relativePath)
        {
            string source = $"{Root}/{relativePath}";
            string target = $"{Generated}/{relativePath}";
            if (!File.Exists(target))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(File.ReadAllBytes(source));
                RecolorGreenToRed(texture);
                File.WriteAllBytes(target, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(target);
            if (sprite == null) Debug.LogError("[Arcane Towers] Не вдалося створити ворожу версію: " + target);
            return sprite;
        }

        /// <summary>Зелені й бірюзові пікселі → червоні того ж відтінку яскравості (тіні зберігаються).</summary>
        public static void RecolorGreenToRed(Texture2D texture)
        {
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.a == 0) continue;

                Color.RGBToHSV(p, out float h, out float s, out float v);
                bool greenish = h > 0.17f && h < 0.56f && s > 0.22f && v > 0.12f;
                if (!greenish) continue;

                // Зберігаємо невелику різницю відтінків, щоб не втратити об'єм.
                float newHue = Mathf.Repeat(0.99f + (h - 0.36f) * 0.15f, 1f);
                Color red = Color.HSVToRGB(newHue, Mathf.Min(1f, s * 1.05f), v);
                pixels[i] = new Color32((byte)(red.r * 255f), (byte)(red.g * 255f), (byte)(red.b * 255f), p.a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
        }
    }
}
