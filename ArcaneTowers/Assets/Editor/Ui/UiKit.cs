using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.EditorAssetUtils;
using Place = ArcaneTowers.ResponsiveLayout.Place;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// «Конструктор» інтерфейсу: кольори, шрифти й готові деталі (панель, кнопка, текст, смужка, іконка).
    /// З них UiBuilder складає бойовий екран, а MenuBuilder — меню.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Neon = new Color(0.25f, 0.82f, 1f);
        public static readonly Color Red = new Color(1f, 0.36f, 0.38f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.24f);
        public static readonly Color Violet = new Color(0.70f, 0.45f, 1f);
        public static readonly Color Muted = new Color(0.66f, 0.77f, 0.90f);
        public static readonly Color Ink = new Color(0.02f, 0.04f, 0.09f);

        private static Font medium, bold;

        public static void LoadFonts()
        {
            medium = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Resources/Rubik-Medium.ttf");
            bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Resources/Rubik-Bold.ttf");
        }

        // ---------- Місце на екрані ----------

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Прямокутник розміром w×h; (x, y) — від точки прив'язки anchor до такої ж точки самого блока.</summary>
        public static RectTransform At(this RectTransform rect, Vector2 anchor, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        /// <summary>На всю площу батька з відступами.</summary>
        public static RectTransform Stretch(this RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f),
            Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f), TopLeft = new Vector2(0f, 1f), TopRight = Vector2.one,
            BottomLeft = Vector2.zero, BottomRight = new Vector2(1f, 0f);

        /// <summary>Місце блока для ResponsiveLayout.</summary>
        public static Place Spot(Vector2 anchor, float x, float y, float w, float h, float scale = 1f) => new Place
        {
            anchorMin = anchor, anchorMax = anchor, pivot = anchor, position = new Vector2(x, y), size = new Vector2(w, h), scale = scale
        };

        public static readonly Place Hidden = new Place { hidden = true, scale = 1f };

        // ---------- Деталі ----------

        public static readonly Color PanelTop = new Color(0.10f, 0.17f, 0.29f, 0.95f), PanelBottom = new Color(0.04f, 0.07f, 0.14f, 0.95f);

        /// <summary>Панель: cut — зріз двох протилежних кутів (ліворуч угорі й праворуч унизу).</summary>
        public static TechPanel Panel(this RectTransform rect, float cut, Color border, float width = 2f)
        {
            var panel = rect.gameObject.AddComponent<TechPanel>();
            panel.Style(new Vector4(cut, 0f, cut, 0f), PanelTop, PanelBottom, border, width);
            panel.raycastTarget = false;
            return panel;
        }

        public static TechPanel Panel(this RectTransform rect, Vector4 cuts, Color top, Color bottom, Color border, float width)
        {
            var panel = rect.gameObject.AddComponent<TechPanel>();
            panel.Style(cuts, top, bottom, border, width);
            panel.raycastTarget = false;
            return panel;
        }

        public static Text Label(string name, Transform parent, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            bool heavy = true)
        {
            var text = Node(name, parent).gameObject.AddComponent<Text>();
            text.text = value;
            text.font = heavy ? bold : medium;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h, string value, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool heavy = true)
        {
            Text text = Label(name, parent, value, size, color, align, heavy);
            text.rectTransform.At(anchor, x, y, w, h);
            return text;
        }

        /// <summary>Текст, що вміщується у свій прямокутник: переноситься на рядки, а завеликий зменшується.</summary>
        public static Text Fit(this Text text, int minimum)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minimum;
            text.resizeTextMaxSize = text.fontSize;
            return text;
        }

        /// <summary>Темний контур: текст читається поверх яскравої сцени.</summary>
        public static Text Outlined(this Text text, float width = 2f, float alpha = 0.85f)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, alpha);
            outline.effectDistance = new Vector2(width, -width);
            return text;
        }

        public static Image Picture(string name, Transform parent, Sprite sprite)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public static TechIcon Icon(string name, Transform parent, IconShape shape, Color color)
        {
            var icon = Node(name, parent).gameObject.AddComponent<TechIcon>();
            icon.Shape = shape;
            icon.color = color;
            icon.raycastTarget = false;
            return icon;
        }

        public static TechBar Bar(string name, Transform parent, int segments, float gap, float slant, Color from, Color to, float partial = 1f, bool mirrored = false)
        {
            var bar = Node(name, parent).gameObject.AddComponent<TechBar>();
            bar.Style(segments, gap, slant, from, to, partial, mirrored);
            bar.raycastTarget = false;
            return bar;
        }

        /// <summary>Робить панель кнопкою: світлішає під курсором, темнішає при натисканні, має звук.</summary>
        public static Button Clickable(this TechPanel panel, SoundId sound = SoundId.Click)
        {
            panel.raycastTarget = true;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.90f, 0.90f, 0.90f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.90f, 0.90f, 0.90f);
            colors.pressedColor = new Color(0.68f, 0.68f, 0.74f);
            colors.disabledColor = new Color(0.50f, 0.54f, 0.62f, 0.85f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            Set(panel.gameObject.AddComponent<PressEffect>(), "sound", sound);
            return button;
        }

        /// <summary>Велика кнопка дії. accent: золота — головна дія, блакитна — звичайна, червона — небезпечна.</summary>
        public static Button ActionButton(string name, Transform parent, string label, int size, Color accent, out Text text)
        {
            bool gold = accent == Gold;
            Color light = gold ? new Color(1f, 0.83f, 0.30f) : Color.Lerp(accent, Color.black, 0.18f);
            Color dark = gold ? new Color(0.98f, 0.50f, 0.06f) : Color.Lerp(accent, Color.black, 0.55f); // золото темніє в помаранчевий, а не в сірий
            TechPanel panel = Node(name, parent).Panel(new Vector4(14f, 14f, 14f, 14f), light, dark,
                Color.Lerp(accent, Color.white, 0.55f), 2.5f);
            panel.WithGlow(new Color(accent.r, accent.g, accent.b, 0.35f), 16f);
            text = Label("Label", panel.transform, label, size, gold ? new Color(0.20f, 0.10f, 0.02f) : Color.white);
            text.rectTransform.Stretch(16f, 4f, 16f, 4f);
            if (!gold) text.Outlined(1.5f, 0.6f);
            return panel.Clickable();
        }

        public static CanvasGroup Group(this RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        public static void Set(Object target, params object[] pairs)
        {
            for (int i = 0; i < pairs.Length; i += 2)
            {
                var field = (string)pairs[i];
                if (pairs[i + 1] is Object[] list) SetList(target, field, list);
                else SetField(target, field, pairs[i + 1]);
            }
        }
    }
}
