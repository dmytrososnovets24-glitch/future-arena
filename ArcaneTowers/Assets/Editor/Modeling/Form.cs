using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Плавна «скульптурна» форма: тулуб, шолом, гомілка, корпус дрона. Описується кількома перерізами на різній
    /// висоті, між якими поверхня м'яко перетікає. Переріз — овал (Power = 2) або заокруглений прямокутник (4 і більше).
    /// Місце на поверхні задають напрям u навколо осі (0 — перед, 0.25 — праворуч, 0.5 — спина, 0.75 — ліворуч)
    /// і висота y. На форму лягають вигнуті бронеплити (MeshKit.Plate) і дрібні деталі (MeshKit.PushOn).
    /// </summary>
    public class Form
    {
        public struct Ring
        {
            public float Y, X, Front, Back, Power, ShiftZ, ShiftX;
        }

        private readonly Ring[] rings;

        public Form(params Ring[] rings)
        {
            this.rings = rings;
        }

        /// <summary>Переріз: висота, півширина, глибина вперед і назад, квадратність, зсув уперед і вбік.</summary>
        public static Ring At(float y, float x, float front, float back, float power = 2.3f, float shiftZ = 0f, float shiftX = 0f) =>
            new Ring { Y = y, X = x, Front = front, Back = back, Power = power, ShiftZ = shiftZ, ShiftX = shiftX };

        /// <summary>Яйцеподібна форма (шолом, наплічник, купол): півосі в різні боки й межі по широті, градусів.</summary>
        public static Form Egg(Vector3 center, float x, float up, float down, float front, float back, float power = 2.2f, float from = -90f, float to = 90f)
        {
            const int count = 13;
            var rings = new Ring[count];
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(from, to, i / (count - 1f)) * Mathf.Deg2Rad;
                float k = Mathf.Max(0.0001f, Mathf.Cos(a));
                rings[i] = At(center.y + Mathf.Sin(a) * (a > 0f ? up : down), x * k, front * k, back * k, power, center.z, center.x);
            }
            return new Form(rings);
        }

        public int Segments => rings.Length - 1;
        public float Bottom => rings[0].Y;
        public float Top => rings[rings.Length - 1].Y;

        /// <summary>Точка поверхні: t — «номер» перерізу (може бути дробовим), out-аналог висоти.</summary>
        public Vector3 Point(float u, float t)
        {
            Ring r = Sample(t);
            float a = u * Mathf.PI * 2f, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            float depth = cos >= 0f ? r.Front : r.Back;
            // Радіус «суперовалу» в цьому напрямку: що більша квадратність, то ближче форма до прямокутника.
            float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(sin) / Mathf.Max(r.X, 1e-4f), r.Power) + Mathf.Pow(Mathf.Abs(cos) / Mathf.Max(depth, 1e-4f), r.Power), -1f / r.Power);
            return new Vector3(sin * k + r.ShiftX, r.Y, cos * k + r.ShiftZ);
        }

        public Vector3 Normal(float u, float t)
        {
            const float du = 0.004f, dt = 0.03f;
            Vector3 along = Point(u + du, t) - Point(u - du, t);
            Vector3 up = Point(u, Mathf.Min(t + dt, Segments)) - Point(u, Mathf.Max(t - dt, 0f));
            Vector3 normal = Vector3.Cross(along * 1000f, up * 1000f); // біля верхівки вектори крихітні — збільшуємо
            return normal.magnitude < 0.01f ? (t > Segments * 0.5f ? Vector3.up : Vector3.down) : normal.normalized;
        }

        /// <summary>Напрям «угору вздовж поверхні» — для деталей, що стоять на формі.</summary>
        public Vector3 Upward(float u, float t) => Point(u, Mathf.Min(t + 0.05f, Segments)) - Point(u, Mathf.Max(t - 0.05f, 0f));

        /// <summary>Номер перерізу за висотою (поділ навпіл: висота зростає разом з номером).</summary>
        public float At(float y)
        {
            float a = 0f, b = Segments;
            for (int i = 0; i < 24; i++)
            {
                float middle = (a + b) * 0.5f;
                if (Sample(middle).Y < y) a = middle; else b = middle;
            }
            return (a + b) * 0.5f;
        }

        private Ring Sample(float t)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(t), 0, rings.Length - 2);
            float f = Mathf.Clamp01(t - i);
            Ring a = rings[Mathf.Max(i - 1, 0)], b = rings[i], c = rings[i + 1], d = rings[Mathf.Min(i + 2, rings.Length - 1)];
            return new Ring
            {
                Y = Smooth(a.Y, b.Y, c.Y, d.Y, f), X = Smooth(a.X, b.X, c.X, d.X, f),
                Front = Smooth(a.Front, b.Front, c.Front, d.Front, f), Back = Smooth(a.Back, b.Back, c.Back, d.Back, f),
                Power = Mathf.Lerp(b.Power, c.Power, f), ShiftZ = Smooth(a.ShiftZ, b.ShiftZ, c.ShiftZ, d.ShiftZ, f), ShiftX = Smooth(a.ShiftX, b.ShiftX, c.ShiftX, d.ShiftX, f)
            };
        }

        /// <summary>Плавна крива через чотири числа, що не «перелітає» за сусідні значення.</summary>
        private static float Smooth(float a, float b, float c, float d, float t)
        {
            float middle = c - b, start = Slope(b - a, middle), end = Slope(middle, d - c);
            if (a == b) start = middle;
            if (c == d) end = middle;
            float t2 = t * t, t3 = t2 * t;
            return b * (2f * t3 - 3f * t2 + 1f) + start * (t3 - 2f * t2 + t) + c * (3f * t2 - 2f * t3) + end * (t3 - t2);
        }

        private static float Slope(float before, float after)
        {
            if (before * after <= 0f) return 0f;
            float limit = 3f * Mathf.Min(Mathf.Abs(before), Mathf.Abs(after));
            return Mathf.Clamp((before + after) * 0.5f, -limit, limit);
        }
    }
}
