using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Панель у стилі гри: зрізані кути, градієнт, тонка світна рамка, яскраві «скоби» на зрізах і сяйво довкола.
    /// Нею намальовано все: картки, кнопки, вікна, плашки.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TechPanel : MaskableGraphic
    {
        [Tooltip("Зрізи кутів: ліворуч угорі, праворуч угорі, праворуч унизу, ліворуч унизу")]
        [SerializeField] private Vector4 cuts = new Vector4(16f, 0f, 16f, 0f);
        [Tooltip("Нахил боків: верхній край зсунуто праворуч на стільки одиниць")]
        [SerializeField] private float slant;
        [SerializeField] private Color top = new Color(0.10f, 0.17f, 0.29f, 0.96f);
        [SerializeField] private Color bottom = new Color(0.04f, 0.07f, 0.14f, 0.96f);
        [SerializeField] private Color border = new Color(0.25f, 0.82f, 1f, 0.75f);
        [SerializeField] private float borderWidth = 2f;
        [Tooltip("Колір скоб на зрізаних кутах (прозорий — без скоб)")]
        [SerializeField] private Color bracket = Color.clear;
        [SerializeField] private Color glow = Color.clear;
        [SerializeField] private float glowSize;

        public void Style(Vector4 newCuts, Color newTop, Color newBottom, Color newBorder, float newWidth)
        {
            cuts = newCuts;
            top = newTop;
            bottom = newBottom;
            border = newBorder;
            borderWidth = newWidth;
            SetVerticesDirty();
        }

        public TechPanel WithGlow(Color newGlow, float size)
        {
            glow = newGlow;
            glowSize = size;
            SetVerticesDirty();
            return this;
        }

        public TechPanel WithBrackets(Color newBracket)
        {
            bracket = newBracket;
            SetVerticesDirty();
            return this;
        }

        public TechPanel WithSlant(float value)
        {
            slant = value;
            SetVerticesDirty();
            return this;
        }

        public void SetFill(Color newTop, Color newBottom)
        {
            if (top == newTop && bottom == newBottom) return;
            top = newTop;
            bottom = newBottom;
            SetVerticesDirty();
        }

        public void SetBorder(Color newBorder)
        {
            if (border == newBorder) return;
            border = newBorder;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width < 1f || r.height < 1f) return;
            List<Vector2> shape = Outline(r);
            float aa = UiShape.Pixel(this);

            if (glowSize > 0f && glow.a > 0f) UiShape.Glow(vh, shape, glowSize, glow * color);

            UiShape.Soft(vh, borderWidth > 0f ? UiShape.Inset(shape, borderWidth * 0.5f) : shape, bottom * color, top * color, r.yMin, r.yMax, borderWidth > 0f ? 0.01f : aa);
            if (borderWidth > 0f && border.a > 0f)
            {
                Color line = border * color;
                List<Vector2> inner = UiShape.Inset(shape, borderWidth);
                UiShape.Ring(vh, UiShape.Inset(shape, -aa), shape, UiShape.Clear(line), line);
                UiShape.Ring(vh, shape, inner, line, line);
                UiShape.Ring(vh, inner, UiShape.Inset(shape, borderWidth + aa), line, UiShape.Clear(line));
            }
            if (bracket.a > 0f) Brackets(vh, shape);
        }

        private float Shift(Rect r, float y) => slant * ((y - r.yMin) / r.height - 0.5f);

        /// <summary>Контур за годинниковою стрілкою від лівого верхнього кута; де зріз нульовий — одна точка.</summary>
        private List<Vector2> Outline(Rect r)
        {
            var p = new List<Vector2>(8);
            float limit = Mathf.Min(r.width, r.height) * 0.5f;
            float tl = Mathf.Min(cuts.x, limit), tr = Mathf.Min(cuts.y, limit), br = Mathf.Min(cuts.z, limit), bl = Mathf.Min(cuts.w, limit);
            void Add(float x, float y) => p.Add(new Vector2(x + Shift(r, y), y));

            if (tl > 0f) Add(r.xMin, r.yMax - tl);
            Add(r.xMin + tl, r.yMax);
            Add(r.xMax - tr, r.yMax);
            if (tr > 0f) Add(r.xMax, r.yMax - tr);
            Add(r.xMax, r.yMin + br);
            if (br > 0f) Add(r.xMax - br, r.yMin);
            Add(r.xMin + bl, r.yMin);
            if (bl > 0f) Add(r.xMin, r.yMin + bl);
            return p;
        }

        /// <summary>Яскраві скоби: зріз кута й короткі ділянки сусідніх країв.</summary>
        private void Brackets(VertexHelper vh, List<Vector2> shape)
        {
            float width = borderWidth + 1.5f;
            List<Vector2> inner = UiShape.Inset(shape, width);
            Color line = bracket * color;
            int n = shape.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % n], d = b - a;
                if (Mathf.Abs(d.x) < 1f || Mathf.Abs(d.y) < 1f || d.magnitude > Mathf.Max(cuts.x, cuts.y, cuts.z, cuts.w) * 1.6f) continue; // лише зрізи
                Vector2 before = shape[(i + n - 1) % n], after = shape[(i + 2) % n];
                float reach = d.magnitude * 1.1f;
                Vector2 da = Vector2.ClampMagnitude(before - a, reach), db = Vector2.ClampMagnitude(after - b, reach);
                Vector2 ia = inner[i], ib = inner[(i + 1) % n];
                Quad(vh, a + da, a, ia, ia + da, UiShape.Clear(line), line);
                Quad(vh, a, b, ib, ia, line, line);
                Quad(vh, b, b + db, ib + db, ib, line, UiShape.Clear(line));
            }
        }

        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color from, Color to)
        {
            int first = vh.currentVertCount;
            vh.AddVert(a, from, Vector4.zero);
            vh.AddVert(b, to, Vector4.zero);
            vh.AddVert(c, to, Vector4.zero);
            vh.AddVert(d, from, Vector4.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
