using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Друга частина конструктора деталей — «ліплення» й механіка: плавні форми, вигнуті бронеплити, суглоби,
    /// поршні, гофровані шланги, решітки приладів. З цих деталей складаються юніти й споруди.
    /// </summary>
    public partial class MeshKit
    {
        // ---------- Плавні форми ----------

        /// <summary>Поверхня форми цілком або між висотами from…to. sides — граней навколо, rows — рядів на кожен переріз.</summary>
        public MeshKit Loft(Form form, int sides = 24, int rows = 3, bool caps = true, float from = float.MinValue, float to = float.MaxValue)
        {
            NewPart(1f);
            float start = from <= form.Bottom ? 0f : form.At(from), end = to >= form.Top ? form.Segments : form.At(to);
            int count = Mathf.Max(2, Mathf.CeilToInt((end - start) * rows));
            var grid = new int[count + 1, sides + 1];
            for (int j = 0; j <= count; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float u = i / (float)sides, t = Mathf.Lerp(start, end, j / (float)count);
                    grid[j, i] = AddVertex(form.Point(u, t), form.Normal(u, t), 0f);
                }
            for (int j = 0; j < count; j++)
                for (int i = 0; i < sides; i++) AddQuad(grid[j, i], grid[j, i + 1], grid[j + 1, i + 1], grid[j + 1, i]);
            if (!caps) return this;
            foreach (bool top in new[] { false, true })
            {
                float t = top ? end : start;
                Vector3 middle = (form.Point(0f, t) + form.Point(0.5f, t)) * 0.5f, normal = top ? Vector3.up : Vector3.down;
                if ((form.Point(0f, t) - middle).magnitude < 0.004f) continue;
                int center = AddVertex(middle, normal, 0f);
                int before = AddVertex(form.Point(0f, t), normal, 0f);
                for (int i = 1; i <= sides; i++)
                {
                    int next = AddVertex(form.Point(i / (float)sides, t), normal, 0f);
                    AddTriangle(center, before, next);
                    before = next;
                }
            }
            return this;
        }

        /// <summary>
        /// Бронеплита, вигнута по формі: від u0 до u1 навколо й від y0 до y1 по висоті, товщиною thickness.
        /// cut — зрізані кути (частка меншої сторони), tipBottom/tipTop — середина нижнього/верхнього краю виступає
        /// клином (метри, мінус — виріз), lift — піднести плиту над формою (для другого шару броні).
        /// </summary>
        public MeshKit Plate(Form form, float u0, float u1, float y0, float y1, float thickness = 0.02f, float cut = 0.18f,
            float tipBottom = 0f, float tipTop = 0f, float lift = 0f, float bevel = 0.007f)
        {
            float t0 = form.At(y0), t1 = form.At(y1);
            float width = 0f, height = 0f;
            for (int i = 0; i < 8; i++)
            {
                width += Vector3.Distance(form.Point(Mathf.Lerp(u0, u1, i / 8f), (t0 + t1) * 0.5f), form.Point(Mathf.Lerp(u0, u1, (i + 1) / 8f), (t0 + t1) * 0.5f));
                height += Vector3.Distance(form.Point((u0 + u1) * 0.5f, Mathf.Lerp(t0, t1, i / 8f)), form.Point((u0 + u1) * 0.5f, Mathf.Lerp(t0, t1, (i + 1) / 8f)));
            }
            float small = Mathf.Min(width, height);
            NewPart(small);
            bevel = Mathf.Min(bevel, thickness * 0.6f, small * 0.12f);
            float corner = Mathf.Min(cut * small, small * 0.48f), cutS = corner / width, cutT = Mathf.Max(corner / height, 1e-4f);
            float rowsPerMeter = Mathf.Abs(t1 - t0) / Mathf.Max(height, 1e-4f);

            // Місце на плиті: s — упоперек, t — угору (обидва 0…1). Біля верху й низу плита вужча — виходять зрізані кути.
            Vector2 Place(float s, float t)
            {
                float inset = cutS * Mathf.Clamp01(1f - Mathf.Min(t, 1f - t) / cutT);
                float across = Mathf.Lerp(inset, 1f - inset, s), tent = 1f - Mathf.Abs(2f * across - 1f);
                return new Vector2(Mathf.Lerp(u0, u1, across),
                    Mathf.Lerp(t0 - tipBottom * tent * rowsPerMeter, t1 + tipTop * tent * rowsPerMeter, t));
            }

            // Гравірована лінія вздовж краю: що більша плита, то далі від краю й товща.
            bool line = trims && small > 0.10f;
            float lineAt = Mathf.Clamp(small * 0.10f, 0.014f, 0.07f), ring = lineAt * TrimRing;
            float[] columns = Lines(width, ring, 0f), rowLines = Lines(height, ring, corner);
            int nx = columns.Length, ny = rowLines.Length;

            var inner = new Vector3[nx, ny];
            var outer = new Vector3[nx, ny];
            var normals2 = new Vector3[nx, ny];
            var body = new int[nx, ny];
            float bs = bevel / width, bt = bevel / height;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float s = columns[i], t = rowLines[j];
                    Vector2 a = Place(Mathf.Lerp(bs, 1f - bs, s), Mathf.Lerp(bt, 1f - bt, t)), b = Place(s, t);
                    Vector3 normal = form.Normal(a.x, a.y);
                    inner[i, j] = form.Point(a.x, a.y) + normal * (lift + thickness);
                    outer[i, j] = form.Point(b.x, b.y) + form.Normal(b.x, b.y) * (lift + thickness - bevel);
                    normals2[i, j] = normal;
                    float distance = Mathf.Min(Mathf.Min(s, 1f - s) * width, Mathf.Min(t, 1f - t) * height);
                    body[i, j] = AddVertex(inner[i, j], normal, 0f, line ? Mathf.Min(distance / lineAt * TrimLine, 0.2f) : Mathf.Min(distance, 0.016f));
                }
            for (int j = 0; j < ny - 1; j++)
                for (int i = 0; i < nx - 1; i++) AddQuad(body[i, j], body[i + 1, j], body[i + 1, j + 1], body[i, j + 1]);

            // Обхід краю: фаска й бічна стінка, що йде трохи вглиб форми.
            var border = new List<Vector2Int>();
            for (int i = 0; i < nx; i++) border.Add(new Vector2Int(i, 0));
            for (int j = 1; j < ny; j++) border.Add(new Vector2Int(nx - 1, j));
            for (int i = nx - 2; i >= 0; i--) border.Add(new Vector2Int(i, ny - 1));
            for (int j = ny - 2; j > 0; j--) border.Add(new Vector2Int(0, j));
            int[] first = null, last = null;
            for (int k = 0; k <= border.Count; k++)
            {
                int[] now = first;
                if (k < border.Count)
                {
                    Vector2Int p = border[k];
                    Vector3 normal = normals2[p.x, p.y], edge = outer[p.x, p.y];
                    Vector3 outward = Vector3.ProjectOnPlane(edge - inner[p.x, p.y], normal).normalized;
                    now = new[]
                    {
                        AddVertex(inner[p.x, p.y], normal, 1f, 0f), AddVertex(edge, (normal * 0.55f + outward).normalized, 1f, 0f),
                        AddVertex(edge, outward, 0f, 0f), AddVertex(edge - normal * (lift + thickness + 0.004f), outward, 0f)
                    };
                    if (k == 0) first = now;
                }
                if (last != null)
                {
                    AddQuad(last[0], now[0], now[1], last[1]);
                    AddQuad(last[2], now[2], now[3], last[3]);
                }
                last = now;
            }
            return this;
        }

        /// <summary>Дві однакові плити — праворуч (u0…u1) і дзеркально ліворуч.</summary>
        public MeshKit Twin(Form form, float u0, float u1, float y0, float y1, float thickness = 0.02f, float cut = 0.18f,
            float tipBottom = 0f, float tipTop = 0f, float lift = 0f, float bevel = 0.007f) =>
            Plate(form, u0, u1, y0, y1, thickness, cut, tipBottom, tipTop, lift, bevel).Plate(form, -u1, -u0, y0, y1, thickness, cut, tipBottom, tipTop, lift, bevel);

        /// <summary>Поділки вздовж сторони плити: край, межа гравірованої лінії, зрізаний кут і рівні проміжки між ними.</summary>
        private static float[] Lines(float length, float ring, float corner)
        {
            var anchors = new List<float> { 0f, 1f };
            foreach (float a in new[] { ring / length, corner / length })
                if (a > 0.004f && a < 0.46f) { anchors.Add(a); anchors.Add(1f - a); }
            anchors.Sort();
            float step = Mathf.Clamp(length * 0.16f, 0.022f, 0.09f);
            var lines = new List<float>();
            for (int i = 0; i < anchors.Count - 1; i++)
            {
                float a = anchors[i], b = anchors[i + 1];
                if (b - a < 0.003f) continue;
                int parts = Mathf.Max(1, Mathf.RoundToInt((b - a) * length / step));
                for (int k = 0; k < parts; k++) lines.Add(Mathf.Lerp(a, b, k / (float)parts));
            }
            lines.Add(1f);
            return lines.ToArray();
        }

        /// <summary>Стати на поверхню форми: далі Z — назовні, Y — угору вздовж неї. Деталі ставляться, як на стіну.</summary>
        public MeshKit PushOn(Form form, float u, float y, float lift = 0f, float roll = 0f)
        {
            float t = form.At(y);
            Vector3 normal = form.Normal(u, t), up = Vector3.ProjectOnPlane(form.Upward(u, t), normal);
            if (up.sqrMagnitude < 1e-10f) up = Vector3.ProjectOnPlane(Vector3.forward, normal);
            stack.Push(matrix);
            matrix *= Matrix4x4.TRS(form.Point(u, t) + normal * lift, Quaternion.LookRotation(normal, up) * Quaternion.Euler(0f, 0f, roll), Vector3.one);
            normalMatrix = matrix.inverse.transpose;
            return this;
        }

        /// <summary>
        /// Гранована скляна кабіна: зрізана піраміда на площині XZ (Y — назовні) з металевими перемичками по ребрах.
        /// shift — на скільки «ніс» зсунуто вперед (+Z), middle — чи ділити переднє скло стійкою.
        /// </summary>
        public MeshKit Canopy(float bottomX, float bottomZ, float topX, float topZ, float height, float shift, float strut, Slot frame = Slot.Steel, bool middle = true)
        {
            Use(Slot.Glass).Block(0f, 0f, 0f, bottomX, bottomZ, topX, topZ, height, strut * 0.8f, 0f, shift);
            float a = bottomX * 0.5f, c = bottomZ * 0.5f, a2 = topX * 0.5f, c2 = topZ * 0.5f;
            var low = new[] { new Vector3(-a, 0f, -c), new Vector3(a, 0f, -c), new Vector3(a, 0f, c), new Vector3(-a, 0f, c) };
            var high = new[] { new Vector3(-a2, height, -c2 + shift), new Vector3(a2, height, -c2 + shift), new Vector3(a2, height, c2 + shift), new Vector3(-a2, height, c2 + shift) };
            Use(frame);
            for (int i = 0; i < 4; i++)
            {
                Strut(low[i], high[i], strut);
                Strut(high[i], high[(i + 1) % 4], strut);
                Push(high[i]).Ball(strut * 0.72f, 8, 5).Pop();
            }
            if (!middle) return this;
            Strut((low[2] + low[3]) * 0.5f, (high[2] + high[3]) * 0.5f, strut * 0.8f);
            Strut((high[0] + high[1]) * 0.5f, (high[2] + high[3]) * 0.5f, strut * 0.8f);
            return this;
        }

        /// <summary>
        /// Деталь за бічним контуром: пари чисел «вперед, угору», витягнуті вбік на width. Так ліпляться ступні,
        /// зброя, кілі — усе, що впізнають у профіль.
        /// </summary>
        public MeshKit Side(float width, float bevel, params float[] contour)
        {
            var points = new Vector2[contour.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(contour[i * 2], contour[i * 2 + 1]);
            Push(Vector3.zero, new Vector3(0f, -90f, 0f));
            Prism(points, width, bevel);
            return Pop();
        }

        /// <summary>Легка п'ятигранна трубка між двома точками — руки й ноги глядачів, яких сотні.</summary>
        public MeshKit Limb(Vector3 from, Vector3 to, float radius)
        {
            Push(from, Quaternion.FromToRotation(Vector3.up, to - from).eulerAngles);
            Cylinder(radius, radius * 0.9f, (to - from).magnitude, 5, 0f);
            return Pop();
        }

        /// <summary>Прямий брусок між двома точками.</summary>
        public MeshKit Strut(Vector3 from, Vector3 to, float thickness)
        {
            Vector3 d = to - from;
            Push(from, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
            Box(0f, d.magnitude * 0.5f, 0f, thickness, d.magnitude, thickness, thickness * 0.2f);
            return Pop();
        }

        /// <summary>Замкнена трубка-рамка: point(0…1) описує петлю (обідок кабіни, ущільнення люка).</summary>
        public MeshKit Loop(float radius, int sides, int count, System.Func<float, Vector3> point)
        {
            var points = new Vector3[count + 1];
            for (int i = 0; i < count; i++) points[i] = point(i / (float)count);
            points[count] = points[0];
            return Tube(radius, sides, 0f, 3, points);
        }

        /// <summary>Ремінь або шов уздовж форми на висоті y: пласка смуга шириною width між напрямками u0 і u1.</summary>
        public MeshKit Band(Form form, float y, float width, float thickness = 0.012f, float u0 = 0f, float u1 = 1f, float lift = 0f)
        {
            int parts = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) * 4f)); // смуга навколо всього тіла — з чотирьох частин
            for (int i = 0; i < parts; i++)
                Plate(form, Mathf.Lerp(u0, u1, i / (float)parts), Mathf.Lerp(u0, u1, (i + 1f) / parts), y - width * 0.5f, y + width * 0.5f, thickness, 0f, 0f, 0f, lift, 0.003f);
            return this;
        }

        // ---------- Механіка ----------

        /// <summary>Болт, що дивиться вперед (+Z): для плит, які стоять вертикально.</summary>
        public MeshKit Stud(float x, float y, float z, float radius = 0.012f, float height = 0.008f)
        {
            Push(x, y, z, 90f);
            Ngon(6, radius, radius * 0.8f, height, radius * 0.25f);
            return Pop();
        }

        /// <summary>Чотири болти по кутах прямокутника.</summary>
        public MeshKit Studs(float x, float y, float z, float width, float height, float radius = 0.012f)
        {
            foreach (float sx in new[] { -0.5f, 0.5f })
                foreach (float sy in new[] { -0.5f, 0.5f }) Stud(x + sx * width, y + sy * height, z, radius, radius * 0.7f);
            return this;
        }

        /// <summary>
        /// Суглоб уздовж осі Y: циліндр, з обох торців обідок, кільце болтів і ковпак; lamp — світна точка в центрі.
        /// </summary>
        public MeshKit Hub(float radius, float width, Slot rim = Slot.Steel, Slot cap = Slot.PaintDark, bool lamp = false, int bolts = 6)
        {
            float half = width * 0.5f, rise = Mathf.Min(radius * 0.16f, width * 0.2f);
            Use(Slot.SteelDark).Cylinder(radius, radius, width, 24, rise * 0.6f, -half);
            Use(Slot.Rubber).Cylinder(radius * 1.015f, radius * 1.015f, width * 0.22f, 24, 0.002f, -width * 0.11f);
            foreach (float side in new[] { 0f, 180f })
            {
                Push(0f, side > 0f ? -half : half, 0f, side);
                Use(rim).Lathe(new[]
                {
                    new Vector2(radius * 0.93f, -0.002f), new Vector2(radius * 0.90f, rise), new Vector2(radius * 0.80f, rise), new Vector2(radius * 0.76f, 0.001f)
                }, 24);
                for (int i = 0; i < bolts; i++)
                {
                    float a = i * Mathf.PI * 2f / bolts;
                    Use(Slot.Steel).Bolt(Mathf.Sin(a) * radius * 0.66f, 0f, Mathf.Cos(a) * radius * 0.66f, radius * 0.085f, rise * 0.8f);
                }
                Use(cap).Cylinder(radius * 0.50f, radius * 0.42f, rise * 1.7f, 20, rise * 0.5f);
                if (lamp) Use(Slot.Glow).Cylinder(radius * 0.20f, radius * 0.17f, rise * 2.0f, 14, rise * 0.2f);
                else Use(Slot.SteelDark).Bolt(0f, rise * 1.7f, 0f, radius * 0.16f, rise * 0.4f);
                Pop();
            }
            return this;
        }

        /// <summary>Гідравлічний поршень між двома точками: циліндр, шток, ущільнення й провушини.</summary>
        public MeshKit Piston(Vector3 from, Vector3 to, float radius, Slot body = Slot.Steel, float ratio = 0.56f)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            Push(from, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
            Use(Slot.SteelDark).Ball(radius * 1.15f, 12, 7);
            Use(body).Cylinder(radius, radius, length * ratio, 14, radius * 0.25f);
            Use(Slot.SteelDark).Cylinder(radius * 1.18f, radius * 1.18f, radius * 0.7f, 14, radius * 0.2f, length * ratio - radius * 0.6f);
            Use(Slot.Gold).Cylinder(radius * 1.08f, radius * 1.08f, radius * 0.35f, 14, radius * 0.08f, length * ratio * 0.30f);
            Use(Slot.White).Cylinder(radius * 0.52f, radius * 0.52f, length * (1f - ratio) + radius, 12, 0.001f, length * ratio - radius * 0.5f);
            Push(0f, length, 0f).Use(Slot.SteelDark).Ball(radius * 1.0f, 12, 7).Pop();
            return Pop();
        }

        /// <summary>Гофрований шланг через задані точки, з металевими муфтами на кінцях.</summary>
        public MeshKit Hose(float radius, Slot slot, params Vector3[] points)
        {
            Use(slot).Tube(radius, 9, radius * 0.16f, 14, points);
            Collar(points[0], points[1], radius);
            Collar(points[points.Length - 1], points[points.Length - 2], radius);
            return this;
        }

        private void Collar(Vector3 at, Vector3 toward, float radius)
        {
            Push(at, Quaternion.FromToRotation(Vector3.up, toward - at).eulerAngles);
            Use(Slot.Steel).Cylinder(radius * 1.45f, radius * 1.35f, radius * 1.5f, 12, radius * 0.3f, -radius * 0.4f);
            Pop();
        }

        /// <summary>Гумова «гармошка» вздовж Y (шия, талія, лікоть).</summary>
        public MeshKit Bellows(float radiusBottom, float radiusTop, float y, float height, int folds, float depth = 0.12f, int sides = 20)
        {
            var profile = new Vector2[folds * 2 + 1];
            for (int i = 0; i < profile.Length; i++)
            {
                float k = i / (profile.Length - 1f);
                profile[i] = new Vector2(Mathf.Lerp(radiusBottom, radiusTop, k) * (i % 2 == 0 ? 1f - depth : 1f), y + height * k);
            }
            return Lathe(profile, sides);
        }

        /// <summary>Похилі попереджувальні смуги (помаранчеве на темному) у площині XY, лицем до +Z.</summary>
        public MeshKit Hazard(float x, float y, float z, float width, float height, int count, float depth = 0.008f)
        {
            Use(Slot.Rubber).Box(x, y, z, width, height, depth, 0.002f);
            float step = width / count, lean = Mathf.Min(height * 0.6f, step * 0.8f);
            Use(Slot.Orange);
            for (int i = 0; i < count; i++)
            {
                float left = x - width * 0.5f + step * (i + 0.5f), half = step * 0.24f, h = height * 0.46f;
                Push(0f, 0f, z + depth * 0.5f);
                Prism(new[] { new Vector2(left - half - lean * 0.5f, y - h), new Vector2(left + half - lean * 0.5f, y - h), new Vector2(left + half + lean * 0.5f, y + h), new Vector2(left - half + lean * 0.5f, y + h) }, 0.004f, 0f);
                Pop();
            }
            return this;
        }

        /// <summary>
        /// Ділянка «нутрощів» у площині XY, лицем до +Z: прямокутник ділиться на випадкові комірки, і в кожну
        /// лягає коробка, решітка, циліндр, трубка або болти. Однаковий seed — однаковий малюнок.
        /// </summary>
        public MeshKit Greeble(float x, float y, float z, float width, float height, int seed, float cell = 0.08f, float depth = 0.035f)
        {
            bool before = trims;
            trims = false;
            Push(new Vector3(x, y, z));
            Fill(new System.Random(seed), -width * 0.5f, -height * 0.5f, width, height, cell, depth);
            Pop();
            trims = before;
            return this;
        }

        private static readonly Slot[] InnerSlots = { Slot.SteelDark, Slot.Steel, Slot.SteelDark, Slot.Rubber, Slot.PaintDark, Slot.SteelDark, Slot.Steel };

        private void Fill(System.Random random, float x, float y, float width, float height, float cell, float depth)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            if (Mathf.Max(width, height) > cell * 1.7f)
            {
                float k = R(0.34f, 0.66f);
                if (width > height)
                {
                    Fill(random, x, y, width * k, height, cell, depth);
                    Fill(random, x + width * k, y, width * (1f - k), height, cell, depth);
                }
                else
                {
                    Fill(random, x, y, width, height * k, cell, depth);
                    Fill(random, x, y + height * k, width, height * (1f - k), cell, depth);
                }
                return;
            }

            float gap = cell * 0.07f, w = width - gap * 2f, h = height - gap * 2f, cx = x + width * 0.5f, cy = y + height * 0.5f;
            if (w < 0.008f || h < 0.008f) return;
            float rise = depth * R(0.35f, 1f), small = Mathf.Min(w, h);
            Use(InnerSlots[random.Next(InnerSlots.Length)]);
            double kind = random.NextDouble();
            if (kind < 0.30)
            {
                Box(cx, cy, rise * 0.5f, w, h, rise, small * 0.10f);
            }
            else if (kind < 0.50)
            {
                Box(cx, cy, rise * 0.3f, w, h, rise * 0.6f, small * 0.08f);
                Use(Slot.Steel).Box(cx + w * R(-0.12f, 0.12f), cy + h * R(-0.12f, 0.12f), rise * 0.75f, w * R(0.35f, 0.6f), h * R(0.35f, 0.6f), rise * 0.6f, small * 0.06f);
            }
            else if (kind < 0.68)
            {
                Use(Slot.Rubber).Box(cx, cy, rise * 0.15f, w, h, rise * 0.3f, 0f);
                Use(Slot.SteelDark);
                int slats = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(w, h) / (cell * 0.22f)), 2, 6);
                for (int i = 0; i < slats; i++)
                {
                    float at = (i + 0.5f) / slats - 0.5f;
                    if (h > w) Box(cx, cy + at * h, rise * 0.5f, w * 0.88f, h / slats * 0.5f, rise * 0.5f, 0f);
                    else Box(cx + at * w, cy, rise * 0.5f, w / slats * 0.5f, h * 0.88f, rise * 0.5f, 0f);
                }
            }
            else if (kind < 0.80)
            {
                Push(cx, cy, 0f, 90f);
                Cylinder(small * 0.46f, small * 0.40f, rise, 12, small * 0.06f);
                Use(Slot.Rubber).Cylinder(small * 0.22f, small * 0.20f, rise * 1.15f, 10, 0.001f);
                Pop();
            }
            else if (kind < 0.90)
            {
                bool tall = h > w;
                Push(tall ? new Vector3(cx, y + gap, 0f) : new Vector3(x + gap, cy, 0f), tall ? Vector3.zero : new Vector3(0f, 0f, -90f));
                Cylinder(small * 0.30f, small * 0.30f, tall ? h : w, 10, small * 0.08f);
                Pop();
            }
            else if (kind < 0.95)
            {
                Box(cx, cy, rise * 0.25f, w, h, rise * 0.5f, small * 0.08f);
                Use(random.NextDouble() < 0.5 ? Slot.Glow : Slot.Orange).Box(cx, cy, rise * 0.5f, w * 0.5f, h * 0.35f, rise * 0.3f, 0.001f);
            }
            else
            {
                Box(cx, cy, rise * 0.2f, w, h, rise * 0.4f, small * 0.08f);
                Use(Slot.Steel).Studs(cx, cy, rise * 0.4f, w * 0.6f, h * 0.6f, small * 0.10f);
            }
        }

        /// <summary>Кулак у рукавиці: долоня, чотири зігнуті пальці, великий палець, накладки на кісточках.</summary>
        public MeshKit Fist(float size, Slot glove, Slot plate)
        {
            bool before = trims;
            trims = false;
            Push(Vector3.zero, Vector3.zero, Vector3.one * size);
            Use(glove).Block(0f, -0.62f, 0.02f, 0.72f, 0.42f, 0.62f, 0.40f, 0.62f, 0.08f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.285f + i * 0.19f;
                Use(glove).Box(x, -0.72f, 0.12f, 0.165f, 0.30f, 0.24f, 0.05f);
                Box(x, -0.80f, 0.33f, 0.160f, 0.20f, 0.26f, 0.05f);
                Box(x, -0.64f, 0.44f, 0.150f, 0.26f, 0.16f, 0.045f);
                Use(plate).Box(x, -0.86f, 0.10f, 0.13f, 0.07f, 0.20f, 0.02f);
            }
            Use(glove).Push(-0.40f, -0.42f, 0.24f, 18f, 24f, 8f).Box(0f, 0f, 0f, 0.17f, 0.20f, 0.38f, 0.05f).Pop();
            Use(plate).Box(0f, -0.30f, -0.19f, 0.52f, 0.40f, 0.06f, 0.02f);
            Pop();
            trims = before;
            return this;
        }
    }
}
