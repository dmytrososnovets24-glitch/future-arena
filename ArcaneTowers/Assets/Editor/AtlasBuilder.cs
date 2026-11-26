using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Пакує спрайти в атласи (Sprite Atlas V2).
    /// Навіщо: кадри персонажів мають довільні розміри (наприклад, 484×536), і такі текстури
    /// з mip-map'ами Unity не стискає. В атласі (розмір — степінь двійки) вони стискаються,
    /// а mip-map'и дають плавне зменшення без «драбинок». Збірка стає в кілька разів меншою.
    /// Тайли арени в атлас не беремо: режим Tiled потребує окремих текстур.
    /// </summary>
    public static class AtlasBuilder
    {
        private const string AtlasFolder = "Assets/Art/Atlases";
        private const string CraftPix = CraftPixLibrary.Root;

        public static void BuildAll()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            EditorAssetUtils.EnsureFolder(AtlasFolder);

            foreach (string character in new[] { "Swordsman", "Archer", "Sorceress", "Treant" })
            {
                CreateAtlas($"Elves_{character}_Player", $"{CraftPix}/Elves/{character}");
                CreateAtlas($"Elves_{character}_Enemy", $"{CraftPix}/Generated/Elves/{character}");
            }

            CreateAtlas("Buildings", $"{CraftPix}/Castle", $"{CraftPix}/Generated/Castle");
            CreateAtlas("Props", $"{CraftPix}/StoneTower", $"{CraftPix}/Volcano/Layers", $"{CraftPix}/Generated/Icons");

            AssetDatabase.SaveAssets();
        }

        private static void CreateAtlas(string atlasName, params string[] folders)
        {
            string path = $"{AtlasFolder}/{atlasName}.spriteatlasv2";

            var atlas = new SpriteAtlasAsset();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                atlas.Add(new[] { AssetDatabase.LoadAssetAtPath<Object>(folder) });
            }
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false, // спрайти мають сітку FullRect
                enableAlphaDilation = true, // без темних обідків по краях
                padding = 4
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                generateMipMaps = true,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                sRGB = true,
                readable = false
            };
            importer.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                maxTextureSize = 4096,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.CompressedHQ,
                crunchedCompression = false
            });
            importer.includeInBuild = true;
            importer.SaveAndReimport();
        }
    }
}
