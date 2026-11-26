using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Налаштування імпорту графіки CraftPix (Assets/Art/CraftPix):
    /// • персонажі — точка опори внизу по центру (біля ніг), 256 px = 1 одиниця;
    /// • тайли вулкана — 256 px = 2 одиниці, повторюються без швів (режим Tiled);
    /// • решта (вежі, снаряди, ефекти) — точка опори в центрі, 256 px = 1 одиниця.
    /// </summary>
    public class CraftPixImporter : AssetPostprocessor
    {
        private const string Root = "Assets/Art/CraftPix/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            bool isTile = assetPath.Contains("/Volcano/Tiles/");
            bool isCharacter = assetPath.Contains("/Elves/") && !assetPath.Contains("/Effects/");

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)(isCharacter ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = isTile ? 128 : 256;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        }
    }
}
