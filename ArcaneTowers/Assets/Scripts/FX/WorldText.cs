using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Текст у світі гри (числа HP і шкоди). TextMesh не має обведення, тому під основним текстом
    /// кладемо чотири темні копії, трохи зсунуті в різні боки, — виходить контур.
    /// </summary>
    public static class WorldText
    {
        private const int FontSize = 64; // великий розмір шрифту — чіткі літери
        private const string BoldFontName = "Rubik-Bold"; // Assets/Fonts/Resources/Rubik-Bold.ttf

        private static Font boldFont;

        public static TextMesh Create(Transform parent, string name, Vector3 localPosition, float height,
            Color color, int sortingOrder, bool bold)
        {
            // Жирний текст — шрифтом Rubik Bold; якщо його немає — вбудованим шрифтом з «домальованою» жирністю.
            if (bold && boldFont == null) boldFont = Resources.Load<Font>(BoldFontName);
            bool realBold = bold && boldFont != null;
            Font font = realBold ? boldFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontStyle style = bold && !realBold ? FontStyle.Bold : FontStyle.Normal;
            return Create(parent, name, localPosition, height, color, sortingOrder, font, style);
        }

        private static TextMesh Create(Transform parent, string name, Vector3 localPosition, float height,
            Color color, int sortingOrder, Font font, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = FontSize;
            text.fontStyle = style;
            text.characterSize = height * 10f / FontSize; // висота рядка ≈ height одиниць
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = sortingOrder;
            return text;
        }

        /// <summary>Чотири темні копії під текстом (контур). Повертає їх, щоб оновлювати разом з текстом.</summary>
        public static TextMesh[] AddOutline(TextMesh main, Color color, float offset)
        {
            var offsets = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) };
            var copies = new TextMesh[offsets.Length];
            int order = main.GetComponent<MeshRenderer>().sortingOrder - 1;
            for (int i = 0; i < offsets.Length; i++)
            {
                float height = main.characterSize * main.fontSize / 10f;
                TextMesh copy = Create(main.transform, "Outline", offsets[i] * offset, height, color, order,
                    main.font, main.fontStyle);
                copy.text = main.text;
                copy.transform.localScale = Vector3.one;
                copies[i] = copy;
            }
            return copies;
        }

        public static void SetText(TextMesh main, TextMesh[] outline, string value)
        {
            main.text = value;
            if (outline == null) return;
            foreach (TextMesh copy in outline)
                if (copy != null) copy.text = value;
        }

        public static void SetAlpha(TextMesh main, TextMesh[] outline, float alpha)
        {
            Color c = main.color;
            main.color = new Color(c.r, c.g, c.b, alpha);
            if (outline == null) return;
            foreach (TextMesh copy in outline)
            {
                Color o = copy.color;
                copy.color = new Color(o.r, o.g, o.b, alpha * 0.9f);
            }
        }
    }
}
