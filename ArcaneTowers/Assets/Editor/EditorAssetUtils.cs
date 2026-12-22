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
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
                case string text: property.stringValue = text; break;
                case Color color: property.colorValue = color; break;
                case Vector2 v2: property.vector2Value = v2; break;
                case Vector3 v3: property.vector3Value = v3; break;
                case Vector4 v4: property.vector4Value = v4; break;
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
