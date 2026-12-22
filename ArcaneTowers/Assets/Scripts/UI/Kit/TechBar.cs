using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Смужка з похилих поділок: енергія, HP фортеці, досвід, прогрес завдань.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TechBar : MaskableGraphic
    {
        [SerializeField, Min(1)] private int segments = 10;
        [SerializeField] private float gap = 4f;
        [SerializeField] private float slant = 8f;
        [SerializeField] private Color from = new Color(0.12f, 0.55f, 1f);
        [SerializeField] private Color to = new Color(0.35f, 0.95f, 1f);
        [SerializeField] private Color back = new Color(0.03f, 0.05f, 0.10f, 0.9f);
        [Tooltip("Неповна поділка тьмяніша: видно, що одиниця ще не набралася")]
        [SerializeField, Range(0f, 1f)] private float partial = 0.55f;
        [Tooltip("Заповнюється справа наліво")]
        [SerializeField] private bool mirrored;
        [SerializeField, Range(0f, 1f)] private float value = 1f;

        /// <summary>Частка заповнення 0..1.</summary>
        public float Value
        {
            get => value;
            set
            {
                float v = Mathf.Clamp01(value);
                if (Mathf.Abs(v - this.value) < 0.0005f) return;
                this.value = v;
                SetVerticesDirty();
            }
        }

        public void Style(int newSegments, float newGap, float newSlant, Color newFrom, Color newTo, float newPartial, bool newMirrored = false)
        {
            segments = newSegments;
            gap = newGap;
            slant = newSlant;
            from = newFrom;
            to = newTo;
            partial = newPartial;
            mirrored = newMirrored;
            SetVerticesDirty();
        }

        public void SetColors(Color newFrom, Color newTo)
        {
            if (from == newFrom && to == newTo) return;
            from = newFrom;
            to = newTo;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float aa = UiShape.Pixel(this);
            float width = (r.width - gap * (segments - 1)) / segments;
            if (width <= 0f) return;

            for (int i = 0; i < segments; i++)
            {
                float left = r.xMin + i * (width + gap);
                UiShape.Soft(vh, Cell(r, left, left + width), back * color, back * color, r.yMin, r.yMax, aa);

                int order = mirrored ? segments - 1 - i : i;
                float fill = Mathf.Clamp01(value * segments - order);
                if (fill <= 0.001f) continue;
                Color tint = Color.Lerp(from, to, segments > 1 ? order / (segments - 1f) : value) * color;
                if (fill < 0.999f) tint *= new Color(partial, partial, partial, 1f);
                float a = mirrored ? left + width * (1f - fill) : left, b = mirrored ? left + width : left + width * fill;
                Color low = tint * new Color(0.72f, 0.72f, 0.80f, 1f), high = Color.Lerp(tint, new Color(1f, 1f, 1f, tint.a), 0.22f);
                UiShape.Soft(vh, Cell(r, a, b), low, high, r.yMin, r.yMax, aa);

                // Відблиск уздовж верхнього краю.
                var shine = new Rect(r.x, r.yMax - r.height * 0.34f, r.width, r.height * 0.16f);
                var light = new Color(1f, 1f, 1f, 0.42f * tint.a);
                if (b - a > 6f) UiShape.Fill(vh, Cell(shine, a + 2f, b - 2f, r), light, light, shine.yMin, shine.yMax);
            }
        }

        private List<Vector2> Cell(Rect r, float a, float b) => Cell(r, a, b, r);

        /// <summary>Похила поділка; нахил рахується від повної висоти смужки whole.</summary>
        private List<Vector2> Cell(Rect r, float a, float b, Rect whole)
        {
            float up = slant * ((r.yMax - whole.yMin) / whole.height - 0.5f), down = slant * ((r.yMin - whole.yMin) / whole.height - 0.5f);
            return new List<Vector2> { new Vector2(a + up, r.yMax), new Vector2(b + up, r.yMax), new Vector2(b + down, r.yMin), new Vector2(a + down, r.yMin) };
        }
    }
}
