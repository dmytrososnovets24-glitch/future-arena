using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>Доступ до ефектів Kenney (частинки й дим) за назвами файлів.</summary>
    public static class ArtLibrary
    {
        private const string Particles = "Assets/Art/Kenney/Particles";
        private const string Smoke = "Assets/Art/Kenney/Smoke";

        public static Sprite Particle(string name) => Load($"{Particles}/{name}.png");

        /// <summary>Кадри анімації з папки Smoke (наприклад, WhitePuff/whitePuff00..08).</summary>
        public static Sprite[] SmokeFrames(string folder, string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                frames[i] = Load($"{Smoke}/{folder}/{prefix}{i:00}.png");
            return frames;
        }

        private static Sprite Load(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError("[Arcane Towers] Не знайдено спрайт: " + path);
            return sprite;
        }
    }
}
