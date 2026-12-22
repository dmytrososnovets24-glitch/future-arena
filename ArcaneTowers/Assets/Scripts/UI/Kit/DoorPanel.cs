using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Половина броньованої стулки між меню й боєм: плити з фасками й болтами, жолоби зі світлом, смуга застереження
    /// вздовж краю та половина шестикутного замка. Дві половини сходяться в цілий замок.
    /// Точки задаються парами (u, v): u — відстань від лінії змикання, v — від середини екрана.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DoorPanel : MaskableGraphic
    {
        [SerializeField] private bool leftSide;
        [SerializeField] private Color accent = new Color(0.25f, 0.82f, 1f);
        [SerializeField] private Color plateLight = new Color(0.20f, 0.33f, 0.58f);
        [SerializeField] private Color plateDark = new Color(0.08f, 0.13f, 0.27f);

        private static readonly Color Void = new Color(0.020f, 0.030f, 0.060f), Steel = new Color(0.36f, 0.42f, 0.53f),
            Hazard = new Color(0.98f, 0.70f, 0.16f);

        private VertexHelper mesh;
        private Rect area;
        private float aa;

        public void Setup(bool left, Color newAccent, Color light, Color dark)
        {
            leftSide = left;
            accent = newAccent;
            plateLight = light;
            plateDark = dark;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            area = rectTransform.rect;
            aa = UiShape.Pixel(this);
            Draw(area.width, area.height * 0.5f);
            mesh = null;
        }

        private void Draw(float width, float half)
        {
            Fill(Void, Void, 0f, half, width, half, width, -half, 0f, -half);

            // Три ряди плит; середній вищий, у ньому замок.
            float middle = half * 0.42f;
            Row(middle + 9f, half + 40f, width, 1);
            Row(-half - 40f, -middle - 9f, width, -1);
            Armor(196f, -middle + 9f, 196f + 330f, middle - 9f, 92f, 0f, 1f);
            Armor(196f + 348f, -middle + 9f, width + 40f, middle - 9f, 0f, 0f, 0.86f);
            Vents(196f + 400f, 0f, 170f, middle * 1.05f);

            // Жолоби зі світлом між рядами.
            foreach (float v in new[] { middle, -middle })
            {
                Fill(Tone(accent, 0.55f), Tone(accent, 0.55f), 70f, v + 1.6f, width, v + 1.6f, width, v - 1.6f, 70f, v - 1.6f);
                for (float u = 150f; u < width; u += 260f)
                    Fill(accent, accent, u, v + 3.5f, u + 74f, v + 3.5f, u + 74f, v - 3.5f, u, v - 3.5f);
            }

            Stripes(half);
            Lock();

            // Світний край: яскрава лінія й сяйво за нею.
            for (int i = 0; i < 4; i++)
            {
                float a = i * 9f, b = a + 9f;
                Shade(Alpha(accent, 0.36f * (1f - i / 4f)), Alpha(accent, 0.36f * (1f - (i + 1) / 4f)), a, b, half);
            }
            Fill(Color.Lerp(accent, Color.white, 0.55f), Color.Lerp(accent, Color.white, 0.55f), 0f, half, 4.5f, half, 4.5f, -half, 0f, -half);
        }

        /// <summary>Верхній або нижній ряд: дві плити зі скошеним стиком.</summary>
        private void Row(float from, float to, float width, int side)
        {
            float lean = 90f * side;
            Plate(1f, 74f, to, 420f + lean, to, 420f - lean, from, 74f, from);
            Plate(0.86f, 440f + lean, to, width + 40f, to, width + 40f, from, 440f - lean, from);
            float v = (from + to) * 0.5f;
            // Заглиблення з трьома вогниками.
            Fill(Tone(plateDark, 0.45f), Tone(plateDark, 0.8f), 128f, v + 26f, 292f, v + 26f, 268f, v - 26f, 128f, v - 26f);
            for (int i = 0; i < 3; i++)
                Fill(Tone(accent, 0.95f - i * 0.28f), Tone(accent, 0.95f - i * 0.28f), 146f + i * 38f, v + 9f, 172f + i * 38f, v + 9f, 166f + i * 38f, v - 9f, 140f + i * 38f, v - 9f);
        }

        /// <summary>Плита зі зрізаними кутами з боку замка (cut) і з протилежного (far).</summary>
        private void Armor(float u0, float v0, float u1, float v1, float cut, float far, float tone)
        {
            var points = new List<float>();
            void Add(float u, float v) { points.Add(u); points.Add(v); }
            if (cut > 0f) Add(u0, v1 - cut);
            Add(u0 + cut, v1);
            Add(u1 - far, v1);
            if (far > 0f) { Add(u1, v1 - far); Add(u1, v0 + far); }
            Add(u1 - far, v0);
            Add(u0 + cut, v0);
            if (cut > 0f) Add(u0, v0 + cut);
            Plate(tone, points.ToArray());
        }

        /// <summary>Бронеплита: тінь, корпус, фаска (зверху світла, знизу темна), заглиблена середина й болти.</summary>
        private void Plate(float tone, params float[] uv)
        {
            List<Vector2> shape = Points(uv);
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector2 p in shape) { min = Mathf.Min(min, p.y); max = Mathf.Max(max, p.y); }
            Color light = Tone(plateLight, tone), dark = Tone(plateDark, tone);

            UiShape.Soft(mesh, shape, Tone(dark, 0.35f), Color.Lerp(light, Color.white, 0.45f), min, max, aa);
            List<Vector2> face = UiShape.Inset(shape, 5f);
            UiShape.Soft(mesh, face, dark, light, min, max, aa);
            List<Vector2> rim = UiShape.Inset(shape, 24f), inner = UiShape.Inset(shape, 28f);
            UiShape.Soft(mesh, rim, Color.Lerp(dark, light, 0.75f), Tone(dark, 0.45f), min, max, aa);
            UiShape.Soft(mesh, inner, Color.Lerp(dark, light, 0.12f), Color.Lerp(dark, light, 0.62f), min, max, aa);

            foreach (Vector2 p in UiShape.Inset(shape, 14.5f))
            {
                Disc(p, 5.5f, Tone(dark, 0.4f));
                Disc(p + new Vector2(0f, 0.8f), 3.8f, Color.Lerp(light, Color.white, 0.35f));
            }
        }

        private void Vents(float u, float v, float width, float height)
        {
            int count = Mathf.FloorToInt(height / 34f);
            for (int i = 0; i < count; i++)
            {
                float y = v + (i - (count - 1) * 0.5f) * 34f;
                Fill(Tone(plateDark, 0.35f), Tone(plateDark, 0.35f), u, y + 9f, u + width, y + 9f, u + width - 12f, y - 9f, u - 12f, y - 9f);
                Fill(Tone(plateLight, 1.25f), Tone(plateLight, 1.25f), u - 12f, y - 9f, u + width - 12f, y - 9f, u + width - 13f, y - 12f, u - 13f, y - 12f);
            }
        }

        /// <summary>Жовто-чорні смуги вздовж краю стулки.</summary>
        private void Stripes(float half)
        {
            Fill(Tone(Void, 1.6f), Tone(Void, 1.6f), 16f, half, 56f, half, 56f, -half, 16f, -half);
            const float step = 54f;
            for (float v = -Mathf.Ceil(half / step) * step; v < half; v += step)
                Fill(Tone(Hazard, 0.72f), Hazard, 18f, v + 27f, 54f, v + 63f, 54f, v + 36f, 18f, v);
        }

        private void Lock()
        {
            Hex(206f, Void, Void);
            Hex(194f, Tone(Steel, 0.45f), Color.Lerp(Steel, Color.white, 0.35f));
            Hex(186f, Tone(Steel, 0.55f), Steel);
            Hex(150f, Tone(Void, 1.4f), Tone(Void, 1.4f));
            Hex(142f, accent, Color.Lerp(accent, Color.white, 0.5f));
            Hex(128f, Tone(accent, 0.10f), Tone(accent, 0.24f));
            Hex(84f, Tone(Steel, 0.35f), Tone(Steel, 0.8f));
            Hex(76f, Tone(plateDark, 0.8f), plateLight);
            Hex(46f, Color.Lerp(accent, Color.white, 0.25f), Color.Lerp(accent, Color.white, 0.75f));
            Hex(32f, Tone(accent, 0.30f), Tone(accent, 0.55f));
            // Болти по кільцю замка.
            foreach (float angle in new[] { 25f, 60f, 95f, 120f, 155f })
            {
                float a = angle * Mathf.Deg2Rad;
                Vector2 p = At(Mathf.Sin(a) * 158f, Mathf.Cos(a) * 158f);
                Disc(p, 8f, Tone(Steel, 0.35f));
                Disc(p + new Vector2(0f, 1f), 5.5f, Color.Lerp(Steel, Color.white, 0.45f));
            }
        }

        /// <summary>Права половина шестикутника з вершинами вгорі й унизу.</summary>
        private void Hex(float radius, Color bottom, Color top) =>
            Fill(bottom, top, 0f, radius, radius * 0.866f, radius * 0.5f, radius * 0.866f, -radius * 0.5f, 0f, -radius);

        // ---------- Малювання ----------

        private Vector2 At(float u, float v) => new Vector2(leftSide ? area.xMax - u : area.xMin + u, area.center.y + v);

        private List<Vector2> Points(float[] uv)
        {
            var points = new List<Vector2>(uv.Length / 2);
            for (int i = 0; i < uv.Length; i += 2) points.Add(At(uv[i], uv[i + 1]));
            if (leftSide) points.Reverse(); // дзеркальна фігура обходиться навпаки
            return points;
        }

        private void Fill(Color bottom, Color top, params float[] uv)
        {
            List<Vector2> shape = Points(uv);
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector2 p in shape) { min = Mathf.Min(min, p.y); max = Mathf.Max(max, p.y); }
            UiShape.Soft(mesh, shape, bottom * color, top * color, min, max, aa);
        }

        /// <summary>Вертикальна смуга з переходом кольору від краю стулки вглиб.</summary>
        private void Shade(Color from, Color to, float u0, float u1, float half)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(At(u0, half), from, Vector4.zero);
            mesh.AddVert(At(u1, half), to, Vector4.zero);
            mesh.AddVert(At(u1, -half), to, Vector4.zero);
            mesh.AddVert(At(u0, -half), from, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Disc(Vector2 center, float radius, Color tone)
        {
            var points = new List<Vector2>(10);
            for (int i = 0; i < 10; i++) points.Add(center + Field.Direction(i * 36f) * radius);
            UiShape.Soft(mesh, points, tone, tone, center.y - radius, center.y + radius, aa);
        }

        private static Color Tone(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
