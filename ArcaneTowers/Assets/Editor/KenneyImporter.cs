using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Автоматичні налаштування імпорту для графіки з Assets/Art/Kenney:
    /// усе — спрайти зі стисненням і mip-map'ами (плавне зменшення). Плитки можна «замощувати» (режим Tiled).
    /// </summary>
    public class KenneyImporter : AssetPostprocessor
    {
        private const string Root = "Assets/Art/Kenney/";

        // Зміна версії змушує Unity переімпортувати текстури з новими налаштуваннями.
        public override uint GetVersion() => 3;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; // плавне зменшення без «драбинок»
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ; // якісне стиснення: менший розмір збірки

            // FullRect потрібен для режиму Tiled (плитки) і дешевший для частинок.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            bool isTile = assetPath.Contains("/Tile/");
            // Плитка 128 px = 2 одиниці світу і повторюється без швів;
            // решта: 128 px = 1 одиниця (юніти, споруди), частинки 512 px = 4 одиниці.
            importer.spritePixelsPerUnit = isTile ? 64 : 128;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            // Кнопки UI Pack — 9-slice: кути не розтягуються при зміні розміру кнопки.
            if (assetPath.Contains("/UI/") && !assetPath.Contains("icon_"))
                importer.spriteBorder = new Vector4(16f, 20f, 16f, 16f);
        }
    }
}
