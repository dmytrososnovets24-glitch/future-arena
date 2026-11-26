using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Налаштування імпорту графіки CraftPix (Assets/Art/CraftPix):
    /// • персонажі — точка опори під ногами, по центру фігури (у кадрах фігура стоїть не по центру);
    /// • тайли вулкана — 256 px = 2 одиниці, повторюються без швів (режим Tiled);
    /// • решта (вежі, снаряди, іконки) — точка опори в центрі.
    /// Mip-map'и + трилінійний фільтр: великі детальні спрайти плавно зменшуються без «драбинок».
    /// </summary>
    public class CraftPixImporter : AssetPostprocessor
    {
        private const string Root = "Assets/Art/CraftPix/";

        // Зміна версії змушує Unity переімпортувати текстури з новими налаштуваннями.
        public override uint GetVersion() => 3;

        /// <summary>
        /// Де стоїть фігура в кадрі: x — частка ширини кадру під центром фігури, y — висота ніг від низу кадру.
        /// Виміряно за непрозорими пікселями кадрів «idle».
        /// </summary>
        private static Vector2 CharacterPivot(string path)
        {
            if (path.Contains("/Elves/Archer/")) return new Vector2(0.70f, 0.03f);
            if (path.Contains("/Elves/Treant/")) return new Vector2(0.60f, 0.06f);
            if (path.Contains("/Elves/Swordsman/")) return new Vector2(0.44f, 0.03f);
            if (path.Contains("/Elves/Sorceress/")) return new Vector2(0.52f, 0.04f);
            return new Vector2(0.5f, 0f);
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; // чіткіші зменшені копії
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            bool isTile = assetPath.Contains("/Volcano/Tiles/");
            bool isCharacter = assetPath.Contains("/Elves/") && !assetPath.Contains("/Icons/") && !assetPath.EndsWith("grave.png");

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (isCharacter)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = CharacterPivot(assetPath);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
            }
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = isTile ? 128 : 256;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        }
    }
}
