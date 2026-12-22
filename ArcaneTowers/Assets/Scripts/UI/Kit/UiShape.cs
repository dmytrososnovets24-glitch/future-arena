using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Геометрія інтерфейсу: опуклі фігури, рамки й сяйво будуються трикутниками, без картинок.
    /// Тому панелі чіткі на будь-якому екрані, а розмір, колір і зріз кутів змінюються на льоту.
    /// </summary>
    public static class UiShape
    {
        /// <summary>Фігура, стиснута на distance (мінус — розширена). Точки йдуть за годинниковою стрілкою.</summary>
        public static List<Vector2> Inset(List<Vector2> shape, float distance)
        {
            int n = shape.Count;
            var result = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 before = Normal(shape[(i + n - 1) % n], shape[i]), after = Normal(shape[i], shape[(i + 1) % n]);
                result.Add(shape[i] + (before + after) * (distance / Mathf.Max(0.2f, 1f + Vector2.Dot(before, after))));
            }
            return result;
        }

        /// <summary>Нормаль ребра, спрямована всередину фігури.</summary>
        private static Vector2 Normal(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized;
            return new Vector2(d.y, -d.x);
        }

        /// <summary>Заливка з вертикальним градієнтом.</summary>
        public static void Fill(VertexHelper vh, List<Vector2> shape, Color bottom, Color top, float yMin, float yMax)
        {
            int first = vh.currentVertCount;
            foreach (Vector2 p in shape) vh.AddVert(p, Color.Lerp(bottom, top, Mathf.InverseLerp(yMin, yMax, p.y)), Vector4.zero);
            for (int i = 1; i + 1 < shape.Count; i++) vh.AddTriangle(first, first + i, first + i + 1);
        }

        /// <summary>Смуга між двома фігурами з однаковою кількістю точок (рамка, сяйво, м'який край).</summary>
        public static void Ring(VertexHelper vh, List<Vector2> outer, List<Vector2> inner, Color outerColor, Color innerColor)
        {
            int first = vh.currentVertCount, n = outer.Count;
            for (int i = 0; i < n; i++)
            {
                vh.AddVert(outer[i], outerColor, Vector4.zero);
                vh.AddVert(inner[i], innerColor, Vector4.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }

        /// <summary>Заливка з м'яким краєм завширшки feather (згладжування «сходинок»).</summary>
        public static void Soft(VertexHelper vh, List<Vector2> shape, Color bottom, Color top, float yMin, float yMax, float feather)
        {
            Fill(vh, shape, bottom, top, yMin, yMax);
            List<Vector2> outer = Inset(shape, -feather);
            int first = vh.currentVertCount, n = shape.Count;
            for (int i = 0; i < n; i++)
            {
                Color edge = Color.Lerp(bottom, top, Mathf.InverseLerp(yMin, yMax, shape[i].y)); // колір градієнта саме тут
                vh.AddVert(outer[i], Clear(edge), Vector4.zero);
                vh.AddVert(shape[i], edge, Vector4.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }

        /// <summary>Сяйво навколо фігури: спадає плавно, за квадратичним законом.</summary>
        public static void Glow(VertexHelper vh, List<Vector2> shape, float size, Color color)
        {
            const int steps = 5;
            List<Vector2> inner = shape;
            Color innerColor = color;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                List<Vector2> outer = Inset(shape, -size * t);
                var outerColor = new Color(color.r, color.g, color.b, color.a * (1f - t) * (1f - t));
                Ring(vh, outer, inner, outerColor, innerColor);
                inner = outer;
                innerColor = outerColor;
            }
        }

        public static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);

        /// <summary>Розмір одного пікселя екрана в одиницях інтерфейсу.</summary>
        public static float Pixel(Graphic graphic)
        {
            Canvas canvas = graphic.canvas;
            return canvas != null && canvas.scaleFactor > 0f ? 1f / (canvas.scaleFactor * Mathf.Max(0.01f, Mathf.Abs(graphic.rectTransform.lossyScale.x / canvas.transform.lossyScale.x))) : 1f;
        }
    }
}
