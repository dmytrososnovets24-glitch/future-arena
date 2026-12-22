using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public enum IconShape
    {
        Pause, Close, Check, Lock, Plus, Play, Door, Restart, Gear, Bolt, Tower, Fortress, Shield, Swords, Star, Hexagon, Arrow, Trash
    }

    /// <summary>Плаский значок із трикутників (пауза, замок, вежа…). Малюється в квадраті 100×100 і масштабується.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TechIcon : MaskableGraphic
    {
        [SerializeField] private IconShape shape;

        private VertexHelper mesh;
        private Rect area;
        private float aa;

        public IconShape Shape
        {
            get => shape;
            set
            {
                if (shape == value) return;
                shape = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float side = Mathf.Min(r.width, r.height);
            area = new Rect(r.center.x - side * 0.5f, r.center.y - side * 0.5f, side, side);
            aa = UiShape.Pixel(this);
            mesh = vh;
            Draw();
            mesh = null;
        }

        private Vector2 At(float x, float y) => new Vector2(area.x + area.width * x / 100f, area.y + area.height * y / 100f);

        /// <summary>Опуклий багатокутник, точки за годинниковою стрілкою.</summary>
        private void Poly(params float[] xy)
        {
            var points = new List<Vector2>(xy.Length / 2);
            for (int i = 0; i < xy.Length; i += 2) points.Add(At(xy[i], xy[i + 1]));
            UiShape.Soft(mesh, points, color, color, area.yMin, area.yMax, aa);
        }

        private void Box(float x0, float y0, float x1, float y1) => Poly(x0, y1, x1, y1, x1, y0, x0, y0);

        /// <summary>Відрізок завтовшки width.</summary>
        private void Line(float x0, float y0, float x1, float y1, float width)
        {
            Vector2 d = new Vector2(x1 - x0, y1 - y0).normalized * (width * 0.5f), n = new Vector2(-d.y, d.x);
            Poly(x0 + n.x, y0 + n.y, x1 + n.x, y1 + n.y, x1 - n.x, y1 - n.y, x0 - n.x, y0 - n.y);
        }

        /// <summary>Дуга кільця: кути в градусах за годинниковою стрілкою від верху.</summary>
        private void Arc(float cx, float cy, float radius, float width, float start, float end)
        {
            int steps = Mathf.CeilToInt(Mathf.Abs(end - start) / 12f);
            for (int i = 0; i < steps; i++)
            {
                Vector2 a = Field.Direction(Mathf.Lerp(start, end, i / (float)steps)), b = Field.Direction(Mathf.Lerp(start, end, (i + 1f) / steps));
                float inner = radius - width * 0.5f, outer = radius + width * 0.5f;
                Poly(cx + a.x * outer, cy + a.y * outer, cx + b.x * outer, cy + b.y * outer, cx + b.x * inner, cy + b.y * inner, cx + a.x * inner, cy + a.y * inner);
            }
        }

        private void Draw()
        {
            switch (shape)
            {
                case IconShape.Pause:
                    Box(24f, 16f, 42f, 84f);
                    Box(58f, 16f, 76f, 84f);
                    break;
                case IconShape.Close:
                    Line(22f, 22f, 78f, 78f, 15f);
                    Line(22f, 78f, 78f, 22f, 15f);
                    break;
                case IconShape.Check:
                    Line(14f, 52f, 40f, 24f, 15f);
                    Line(34f, 24f, 86f, 78f, 15f);
                    break;
                case IconShape.Lock:
                    Poly(18f, 54f, 24f, 60f, 76f, 60f, 82f, 54f, 82f, 14f, 76f, 8f, 24f, 8f, 18f, 14f);
                    Arc(50f, 62f, 21f, 11f, -90f, 90f);
                    Box(23.5f, 56f, 34.5f, 64f);
                    Box(65.5f, 56f, 76.5f, 64f);
                    break;
                case IconShape.Plus:
                    Box(42f, 14f, 58f, 86f);
                    Box(14f, 42f, 42f, 58f);
                    Box(58f, 42f, 86f, 58f);
                    break;
                case IconShape.Play:
                    Poly(24f, 88f, 84f, 50f, 24f, 12f);
                    break;
                case IconShape.Door:
                    Box(14f, 10f, 22f, 90f);
                    Box(22f, 82f, 56f, 90f);
                    Box(22f, 10f, 56f, 18f);
                    Box(36f, 43f, 66f, 57f);
                    Poly(64f, 72f, 90f, 50f, 64f, 28f);
                    break;
                case IconShape.Restart:
                    Arc(50f, 48f, 30f, 13f, 40f, 330f);
                    Poly(42f, 96f, 74f, 78f, 44f, 58f);
                    break;
                case IconShape.Gear:
                    Arc(50f, 50f, 24f, 16f, 0f, 360f);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 d = Field.Direction(i * 45f + 22.5f);
                        Line(50f + d.x * 28f, 50f + d.y * 28f, 50f + d.x * 45f, 50f + d.y * 45f, 15f);
                    }
                    break;
                case IconShape.Bolt:
                    Poly(58f, 97f, 63f, 57f, 40f, 45f, 18f, 45f);
                    Poly(82f, 57f, 42f, 3f, 37f, 45f, 58f, 57f);
                    break;
                case IconShape.Tower:
                    Poly(20f, 34f, 80f, 34f, 88f, 8f, 12f, 8f);
                    Poly(30f, 40f, 70f, 40f, 70f, 38f, 30f, 38f);
                    Poly(28f, 72f, 36f, 80f, 64f, 80f, 72f, 72f, 72f, 44f, 28f, 44f);
                    Box(74f, 58f, 98f, 70f);
                    break;
                case IconShape.Fortress:
                    Poly(8f, 40f, 92f, 40f, 98f, 6f, 2f, 6f);
                    Box(8f, 46f, 26f, 62f);
                    Box(74f, 46f, 92f, 62f);
                    Poly(50f, 98f, 66f, 74f, 50f, 46f, 34f, 74f);
                    break;
                case IconShape.Shield:
                    Poly(50f, 96f, 88f, 82f, 86f, 44f, 72f, 20f, 50f, 4f, 28f, 20f, 14f, 44f, 12f, 82f);
                    break;
                case IconShape.Swords:
                    Line(12f, 90f, 72f, 30f, 11f);
                    Line(88f, 90f, 28f, 30f, 11f);
                    Line(62f, 20f, 84f, 42f, 8f);
                    Line(38f, 20f, 16f, 42f, 8f);
                    Line(76f, 28f, 92f, 10f, 11f);
                    Line(24f, 28f, 8f, 10f, 11f);
                    break;
                case IconShape.Star:
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 tip = Field.Direction(i * 72f), a = Field.Direction(i * 72f - 36f), b = Field.Direction(i * 72f + 36f);
                        Poly(50f + tip.x * 48f, 50f + tip.y * 48f, 50f + b.x * 20f, 50f + b.y * 20f, 50f, 50f, 50f + a.x * 20f, 50f + a.y * 20f);
                    }
                    break;
                case IconShape.Hexagon:
                    Poly(50f, 98f, 92f, 74f, 92f, 26f, 50f, 2f, 8f, 26f, 8f, 74f);
                    break;
                case IconShape.Arrow:
                    Line(26f, 86f, 66f, 50f, 15f);
                    Line(26f, 14f, 66f, 50f, 15f);
                    break;
                case IconShape.Trash:
                    Poly(20f, 70f, 80f, 70f, 72f, 6f, 28f, 6f);
                    Box(12f, 76f, 88f, 85f);
                    Box(38f, 85f, 62f, 94f);
                    break;
            }
        }
    }
}
