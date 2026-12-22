using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Кольори всієї гри. Палітра — картинка 16×1: по пікселю на кожну «фарбу» (Slot). Синя, червона й нейтральна
    /// палітри відрізняються лише фарбами команди. Маска (одна на всіх) описує матеріал фарби: метал, гладкість,
    /// світіння, видимість світлих ребер.
    /// </summary>
    public static class Palette
    {
        public const string Folder = "Assets/Art/Models/Materials";

        private static readonly Dictionary<Slot, string> Neutral = new Dictionary<Slot, string>
        {
            { Slot.White, "#E9EDF2" }, { Slot.Steel, "#A3AFBF" }, { Slot.SteelDark, "#4B5567" }, { Slot.Rubber, "#232935" },
            { Slot.Gold, "#F0AE32" }, { Slot.Hot, "#FFF1CF" }, { Slot.Orange, "#FF8A2B" },
            { Slot.Extra, "#D9A582" } // шкіра глядачів
        };

        private static readonly Dictionary<Slot, string> Blue = new Dictionary<Slot, string>
        {
            { Slot.Paint, "#3F80E4" }, { Slot.PaintDark, "#2A4B8F" }, { Slot.PaintLight, "#8FC4FF" },
            { Slot.Glow, "#49D6FF" }, { Slot.Glass, "#1D9BE8" },
            { Slot.FloorA, "#46526E" }, { Slot.FloorB, "#3E4963" }, { Slot.FloorC, "#58678A" }
        };

        private static readonly Dictionary<Slot, string> Red = new Dictionary<Slot, string>
        {
            { Slot.Paint, "#E04A48" }, { Slot.PaintDark, "#8E2C38" }, { Slot.PaintLight, "#FFA38F" },
            { Slot.Glow, "#FF6A45" }, { Slot.Glass, "#E8412E" },
            { Slot.FloorA, "#574A60" }, { Slot.FloorB, "#4D4155" }, { Slot.FloorC, "#6F5B74" }
        };

        // Те, що не належить жодній команді: річка, ворота, прожектори.
        private static readonly Dictionary<Slot, string> Gray = new Dictionary<Slot, string>
        {
            { Slot.Paint, "#5D6A84" }, { Slot.PaintDark, "#3A4459" }, { Slot.PaintLight, "#93A1BA" },
            { Slot.Glow, "#A084FF" }, { Slot.Glass, "#7A5BE0" },
            { Slot.FloorA, "#4C5268" }, { Slot.FloorB, "#434960" }, { Slot.FloorC, "#646C86" }, { Slot.Extra, "#8A5BD6" }
        };

        // метал, гладкість, світіння, світлі ребра
        private static readonly Dictionary<Slot, Vector4> Masks = new Dictionary<Slot, Vector4>
        {
            { Slot.Paint, new Vector4(0f, 0.55f, 0f, 1f) }, { Slot.PaintDark, new Vector4(0f, 0.45f, 0f, 0.8f) },
            { Slot.PaintLight, new Vector4(0f, 0.5f, 0f, 0.8f) }, { Slot.White, new Vector4(0f, 0.5f, 0f, 0.5f) },
            { Slot.Steel, new Vector4(0.85f, 0.7f, 0f, 1f) }, { Slot.SteelDark, new Vector4(0.7f, 0.55f, 0f, 1f) },
            { Slot.Rubber, new Vector4(0f, 0.3f, 0f, 0.5f) }, { Slot.Gold, new Vector4(0.85f, 0.7f, 0f, 1f) },
            { Slot.Glow, new Vector4(0f, 0f, 1f, 0f) }, { Slot.Hot, new Vector4(0f, 0f, 1f, 0f) },
            { Slot.Glass, new Vector4(0.3f, 0.95f, 0f, 0.3f) }, { Slot.Orange, new Vector4(0f, 0.45f, 0f, 0.7f) },
            { Slot.FloorA, new Vector4(0f, 0.22f, 0f, 0.35f) }, { Slot.FloorB, new Vector4(0f, 0.22f, 0f, 0.35f) },
            { Slot.FloorC, new Vector4(0f, 0.3f, 0f, 0.5f) }, { Slot.Extra, new Vector4(0f, 0.2f, 0f, 0.4f) }
        };

        public static Material BlueMaterial => Get("Blue", Blue);
        public static Material RedMaterial => Get("Red", Red);
        public static Material GrayMaterial => Get("Gray", Gray);
        public static Material TeamMaterial(Team team) => team == Team.Player ? BlueMaterial : RedMaterial;

        /// <summary>Нейтральна палітра зі своїми головними фарбами: скрині, кубок, значки меню.</summary>
        public static Material Variant(string name, string paint, string dark, string light, string glow) =>
            Get(name, new Dictionary<Slot, string>(Gray) { [Slot.Paint] = paint, [Slot.PaintDark] = dark, [Slot.PaintLight] = light, [Slot.Glow] = glow });

        /// <summary>Приглушений варіант (трибуни, тло): ті самі фарби, але темніші — увага лишається на полі.</summary>
        public static Material Dimmed(Team team, string name, Color tint, float crowd = 0f, float outline = 0f)
        {
            Material source = TeamMaterial(team);
            string path = $"{Folder}/Toon_{(team == Team.Player ? "Blue" : "Red")}_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(source);
            material.SetColor("_Tint", tint);
            material.SetFloat("_Crowd", crowd);
            material.SetFloat("_OutlineWidth", outline);
            material.SetFloat("_Glow", 3.5f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Огранений кристал (реактор фортеці, валюта, іконки).</summary>
        public static Material Crystal(string name, Color deep, Color main, Color light, float power = 1.5f)
        {
            EditorAssetUtils.EnsureFolder(Folder);
            string path = $"{Folder}/Crystal_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Arena/Crystal"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_Deep", deep);
            material.SetColor("_Main", main);
            material.SetColor("_Light", light);
            material.SetFloat("_Power", power);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Матеріал зі своїм шейдером (потік, річка, голограма): створюється раз, властивості — з коду.</summary>
        public static Material Special(string name, string shader, System.Action<Material> setup)
        {
            EditorAssetUtils.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Матеріал світла: адитивний, яскравість більша за 1 сяє через Bloom.</summary>
        public static Material Glow(string name, Texture texture = null, float intensity = 2f, float white = 0.5f, float soft = 0f)
        {
            EditorAssetUtils.EnsureFolder(Folder);
            string path = $"{Folder}/Glow_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Arena/Glow"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_MainTex", texture);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_White", white);
            material.SetFloat("_Soft", soft);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material TeamCrystal(Team team) => team == Team.Player
            ? Crystal("Blue", new Color(0.02f, 0.16f, 0.55f), new Color(0.12f, 0.66f, 1f), new Color(0.8f, 0.97f, 1f))
            : Crystal("Red", new Color(0.45f, 0.02f, 0.06f), new Color(1f, 0.26f, 0.16f), new Color(1f, 0.86f, 0.7f));

        public static Color Color(Slot slot, Team team = Team.Player)
        {
            string hex = (team == Team.Player ? Blue : Red).TryGetValue(slot, out string own) ? own : Neutral[slot];
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        private static Material Get(string name, Dictionary<Slot, string> team)
        {
            EditorAssetUtils.EnsureFolder(Folder);
            string path = $"{Folder}/Toon_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Arena/Toon"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_Palette", Texture($"Palette_{name}", slot =>
            {
                string hex = team.TryGetValue(slot, out string own) ? own : Neutral[slot];
                ColorUtility.TryParseHtmlString(hex, out Color color);
                return color;
            }, true));
            material.SetTexture("_Mask", Texture("PaletteMask", slot => Masks[slot], false));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Texture(string name, System.Func<Slot, Color> pixel, bool srgb)
        {
            string path = $"{Folder}/{name}.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(16, 1, TextureFormat.RGBA32, false, !srgb)
                {
                    name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(texture, path);
            }
            for (int i = 0; i < 16; i++) texture.SetPixel(i, 0, pixel((Slot)i));
            texture.Apply(false, false);
            EditorUtility.SetDirty(texture);
            return texture;
        }
    }
}
