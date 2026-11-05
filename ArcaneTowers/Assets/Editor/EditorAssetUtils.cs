using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ArcaneTowers.EditorTools
{
    /// <summary>Допоміжні методи для створення ассетів і заповнення приватних [SerializeField] полів.</summary>
    public static class EditorAssetUtils
    {
        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;

            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        /// <summary>
        /// Завантажує ассет, а якщо його немає — створює і заповнює початковими значеннями.
        /// Існуючі ассети НЕ перезаписуються, щоб не втратити ручні зміни балансу.
        /// </summary>
        public static T LoadOrCreate<T>(string path, Action<T> initialize) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            initialize(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Записує PNG і імпортує його як спрайт.</summary>
        public static Sprite SaveSprite(string path, Texture2D texture, float pixelsPerUnit)
        {
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Texture2D MakeSquareTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        public static Texture2D MakeCircleTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = size * 0.5f;
            var center = new Vector2(radius, radius);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(radius - distance); // згладжений край в 1 піксель
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply();
            return texture;
        }

        /// <summary>Трикутник вершиною вгору (тимчасовий спрайт лучника).</summary>
        public static Texture2D MakeTriangleTexture(int size)
        {
            return MakeShapeTexture(size, (u, v) =>
            {
                // v: 0 — низ, 1 — верх; ширина трикутника лінійно зменшується догори.
                float halfWidth = (1f - v) * 0.5f;
                return v >= 0.05f && v <= 0.95f && Mathf.Abs(u - 0.5f) <= halfWidth * 0.95f;
            });
        }

        /// <summary>Ромб (тимчасовий спрайт дрона).</summary>
        public static Texture2D MakeDiamondTexture(int size)
        {
            return MakeShapeTexture(size, (u, v) => Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f) <= 0.48f);
        }

        /// <summary>Фігура за функцією inside(u, v), де u, v ∈ [0, 1]; згладжування 4×4 семпли на піксель.</summary>
        private static Texture2D MakeShapeTexture(int size, Func<float, float, bool> inside)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            const int samples = 4;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                {
                    float u = (x + (sx + 0.5f) / samples) / size;
                    float v = (y + (sy + 0.5f) / samples) / size;
                    if (inside(u, v)) hits++;
                }
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, hits / (float)(samples * samples)));
            }
            texture.Apply();
            return texture;
        }

        /// <summary>Записує значення в приватне серіалізоване поле компонента.</summary>
        public static void SetField(Object target, string fieldName, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
                throw new ArgumentException($"Поле '{fieldName}' не знайдено в {target.GetType().Name}");

            switch (value)
            {
                case Object reference: property.objectReferenceValue = reference; break;
                case float f: property.floatValue = f; break;
                case int i: property.intValue = i; break;
                case bool b: property.boolValue = b; break;
                case Enum e: property.enumValueIndex = Array.IndexOf(Enum.GetValues(e.GetType()), e); break;
                default: throw new ArgumentException($"Непідтримуваний тип для поля '{fieldName}'");
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Заповнює серіалізований список посилань.</summary>
        public static void SetList(Object target, string fieldName, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
