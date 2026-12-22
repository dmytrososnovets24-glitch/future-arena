using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// «Фарби» моделей: номер комірки в палітрі (16 кольорів). Модель зберігає лише номер, а сам колір бере
    /// матеріал — тому синя й червона команди мають одну й ту саму модель і різні палітри.
    /// </summary>
    public enum Slot
    {
        Paint,      // основна фарба команди
        PaintDark,  // темніша фарба команди
        PaintLight, // світла фарба команди
        White,      // світлі нейтральні панелі
        Steel,      // метал
        SteelDark,  // темний метал
        Rubber,     // гума, шарніри, отвори
        Gold,       // золоті деталі
        Glow,       // світіння кольору команди
        Hot,        // біле розпечене світіння
        Glass,      // темне скло
        Orange,     // попереджувальний помаранчевий
        FloorA,     // плити підлоги
        FloorB,
        FloorC,
        Extra       // вільна комірка (скриня, кубок, глядачі…)
    }

    /// <summary>
    /// Конструктор 3D-деталей. Складає сітку (mesh) з простих форм: коробок, призм, циліндрів, куль, труб —
    /// як з конструктора. Усі гострі грані отримують фаски: світло на них плавно перетікає, і деталь виглядає
    /// литою, а не «кубиком». Push/Pop зсувають і повертають усе, що будується між ними.
    /// </summary>
    public partial class MeshKit
    {
        // Гравіровані лінії й потертості малює шейдер. Для цього кожна вершина знає, як далеко вона від краю своєї
        // грані (uv.y): 0 — на краю, TrimLine — місце лінії, 1 — грань без лінії (труби, кулі).
        private const float TrimLine = 0.022f, TrimRing = 1.8f, NoTrim = 1f;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>(); // r — затінення (AO), g — «ребро» (світліша фаска), a — чи є контур
        private readonly List<int> triangles = new List<int>();

        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        private Matrix4x4 matrix = Matrix4x4.identity;
        private Matrix4x4 normalMatrix = Matrix4x4.identity;
        private int slot;
        private bool trims = true;  // чи креслити лінії на гранях
        private int shadeNumber;
        private float shade = 0.5f; // відтінок поточної деталі: сусідні плити трохи різні
        private float outline = 1f; // 0 — дрібна деталь без темного контуру

        public int VertexCount => vertices.Count;
        public bool IsEmpty => vertices.Count == 0;
        public List<Vector3> Vertices => vertices;
        public List<Vector3> Normals => normals;
        public List<Color> Colors => colors;

        // ---------- Стан ----------

        /// <summary>Якою «фарбою» фарбувати наступні деталі.</summary>
        public MeshKit Use(Slot paint)
        {
            slot = (int)paint;
            return this;
        }

        /// <summary>Увімкнути чи вимкнути гравіровані лінії на наступних деталях.</summary>
        public MeshKit Lines(bool on)
        {
            trims = on;
            return this;
        }

        /// <summary>Початок нової деталі: свій відтінок; size — її розмір, у дрібних немає темного контуру.</summary>
        private void NewPart(float size)
        {
            shade = Mathf.Repeat(++shadeNumber * 0.6180339f, 1f);
            outline = size * matrix.lossyScale.y > 0.075f ? 1f : 0f;
        }

        public MeshKit Push(Vector3 position, Vector3 euler = default, Vector3? scale = null)
        {
            stack.Push(matrix);
            matrix *= Matrix4x4.TRS(position, Quaternion.Euler(euler), scale ?? Vector3.one);
            normalMatrix = matrix.inverse.transpose;
            return this;
        }

        public MeshKit Push(float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f) =>
            Push(new Vector3(x, y, z), new Vector3(rx, ry, rz));

        /// <summary>Дзеркало ліворуч-праворуч: другу руку чи ногу не треба описувати вдруге.</summary>
        public MeshKit PushMirror()
        {
            stack.Push(matrix);
            matrix *= Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
            normalMatrix = matrix.inverse.transpose;
            return this;
        }

        public MeshKit Pop()
        {
            matrix = stack.Pop();
            normalMatrix = matrix.inverse.transpose;
            return this;
        }

        // ---------- Коробки й призми ----------

        /// <summary>Коробка з фасками: центр і розміри.</summary>
        public MeshKit Box(float x, float y, float z, float sizeX, float sizeY, float sizeZ, float bevel = 0.03f)
        {
            float a = sizeX * 0.5f, b = sizeY * 0.5f, c = sizeZ * 0.5f;
            return Hexa(new Vector3(x, y, z), new[]
            {
                new Vector3(-a, -b, -c), new Vector3(a, -b, -c), new Vector3(a, -b, c), new Vector3(-a, -b, c),
                new Vector3(-a, b, -c), new Vector3(a, b, -c), new Vector3(a, b, c), new Vector3(-a, b, c)
            }, bevel);
        }

        /// <summary>
        /// Зрізана піраміда: низ (ширина, глибина) на висоті y, верх (ширина, глибина) — вище на height.
        /// shiftX / shiftZ зсувають верх убік — виходить нахилена бронеплита.
        /// </summary>
        public MeshKit Block(float x, float y, float z, float bottomX, float bottomZ, float topX, float topZ, float height,
            float bevel = 0.03f, float shiftX = 0f, float shiftZ = 0f)
        {
            float a = bottomX * 0.5f, c = bottomZ * 0.5f, a2 = topX * 0.5f, c2 = topZ * 0.5f;
            return Hexa(new Vector3(x, y, z), new[]
            {
                new Vector3(-a, 0f, -c), new Vector3(a, 0f, -c), new Vector3(a, 0f, c), new Vector3(-a, 0f, c),
                new Vector3(-a2 + shiftX, height, -c2 + shiftZ), new Vector3(a2 + shiftX, height, -c2 + shiftZ),
                new Vector3(a2 + shiftX, height, c2 + shiftZ), new Vector3(-a2 + shiftX, height, c2 + shiftZ)
            }, bevel);
        }

        private MeshKit Hexa(Vector3 offset, Vector3[] corners, float bevel)
        {
            for (int i = 0; i < corners.Length; i++) corners[i] += offset;
            Solid(corners, new[]
            {
                new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, // низ і верх
                new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 }
            }, bevel);
            return this;
        }

        /// <summary>
        /// Призма: плоский контур (x, y), витягнутий уздовж Z на depth (по центру). Контур може бути й увігнутим —
        /// так робляться наплічники, крила, леза. taper звужує передній бік (0.8 — на 20 % менший).
        /// </summary>
        public MeshKit Prism(Vector2[] profile, float depth, float bevel = 0.02f, float taper = 1f)
        {
            int n = profile.Length;
            var corners = new Vector3[n * 2];
            Vector2 center = Vector2.zero;
            foreach (Vector2 p in profile) center += p / n;
            for (int i = 0; i < n; i++)
            {
                Vector2 near = center + (profile[i] - center) * taper;
                corners[i] = new Vector3(profile[i].x, profile[i].y, -depth * 0.5f);
                corners[i + n] = new Vector3(near.x, near.y, depth * 0.5f);
            }

            var faces = new int[n + 2][];
            faces[0] = new int[n];
            faces[1] = new int[n];
            for (int i = 0; i < n; i++)
            {
                faces[0][i] = i;
                faces[1][i] = n + i;
                int next = (i + 1) % n;
                faces[i + 2] = new[] { i, next, n + next, n + i };
            }
            Solid(corners, faces, bevel);
            return this;
        }

        /// <summary>Багатокутна призма навколо осі Y (шестикутна плита, гайка, основа вежі): радіуси до вершин.</summary>
        public MeshKit Ngon(int sides, float radiusBottom, float radiusTop, float height, float bevel = 0.03f, float turn = 0f,
            float y = 0f)
        {
            var corners = new Vector3[sides * 2];
            var faces = new int[sides + 2][];
            faces[0] = new int[sides];
            faces[1] = new int[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = (turn + 360f * i / sides) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                corners[i] = dir * radiusBottom + Vector3.up * y;
                corners[i + sides] = dir * radiusTop + Vector3.up * (y + height);
                faces[0][i] = i;
                faces[1][i] = sides + i;
                int next = (i + 1) % sides;
                faces[i + 2] = new[] { i, next, sides + next, sides + i };
            }
            Solid(corners, faces, bevel);
            return this;
        }

        /// <summary>Плита довільної опуклої форми (вигляд згори: x, z) товщиною height від висоти y угору.</summary>
        public MeshKit Slab(Vector2[] shape, float y, float height, float bevel = 0.02f)
        {
            int n = shape.Length;
            var corners = new Vector3[n * 2];
            var faces = new int[n + 2][];
            faces[0] = new int[n];
            faces[1] = new int[n];
            for (int i = 0; i < n; i++)
            {
                corners[i] = new Vector3(shape[i].x, y, shape[i].y);
                corners[i + n] = new Vector3(shape[i].x, y + height, shape[i].y);
                faces[0][i] = i;
                faces[1][i] = n + i;
                int next = (i + 1) % n;
                faces[i + 2] = new[] { i, next, n + next, n + i };
            }
            Solid(corners, faces, bevel);
            return this;
        }

        /// <summary>Записати число 0..1 у всі вершини, додані від first (глядачам — ритм стрибків).</summary>
        public MeshKit Mark(int first, float value)
        {
            for (int i = first; i < colors.Count; i++) colors[i] = new Color(colors[i].r, colors[i].g, value, colors[i].a);
            return this;
        }

        /// <summary>
        /// Будь-яке тіло з плоскими гранями + фаска: кожну грань зменшуємо на bevel, а проміжки між гранями
        /// закриваємо вузькими смужками. Нормалі смужок беруться від сусідніх граней — тому перехід гладенький.
        /// </summary>
        public void Solid(Vector3[] corners, int[][] faces, float bevel)
        {
            var center = Vector3.zero;
            foreach (Vector3 c in corners) center += c / corners.Length;
            Vector3 min = corners[0], max = corners[0];
            foreach (Vector3 c in corners)
            {
                min = Vector3.Min(min, c);
                max = Vector3.Max(max, c);
            }
            Vector3 size = max - min;
            NewPart(size.x + size.y + size.z - Mathf.Max(size.x, size.y, size.z) - Mathf.Min(size.x, size.y, size.z)); // середній вимір

            // Фаска не може бути більшою за найкоротше ребро.
            float shortest = float.MaxValue;
            foreach (int[] face in faces)
                for (int i = 0; i < face.Length; i++)
                    shortest = Mathf.Min(shortest, Vector3.Distance(corners[face[i]], corners[face[(i + 1) % face.Length]]));
            bevel = Mathf.Clamp(bevel, 0f, shortest * 0.42f);

            var inset = new Vector3[faces.Length][];
            var faceNormals = new Vector3[faces.Length];
            for (int f = 0; f < faces.Length; f++)
            {
                int[] face = faces[f];
                // Нормаль грані (сума по всіх кутах — працює і для увігнутих контурів).
                Vector3 normal = Vector3.zero, middle = Vector3.zero;
                for (int i = 0; i < face.Length; i++)
                {
                    Vector3 a = corners[face[i]], b = corners[face[(i + 1) % face.Length]];
                    normal += Vector3.Cross(a, b);
                    middle += a / face.Length;
                }
                normal.Normalize();
                bool flipped = Vector3.Dot(normal, middle - center) < 0f;
                if (flipped)
                {
                    normal = -normal;
                    System.Array.Reverse(face);
                }
                faceNormals[f] = normal;

                var outline = new Vector3[face.Length];
                for (int i = 0; i < face.Length; i++) outline[i] = corners[face[i]];
                inset[f] = Shrink(outline, normal, bevel);
                AddFace(inset[f], normal);
            }
            if (bevel <= 0f) return;

            // Смужки вздовж ребер.
            for (int f = 0; f < faces.Length; f++)
            {
                int[] face = faces[f];
                for (int i = 0; i < face.Length; i++)
                {
                    int a = face[i], b = face[(i + 1) % face.Length];
                    for (int g = f + 1; g < faces.Length; g++)
                    {
                        int ga = System.Array.IndexOf(faces[g], a), gb = System.Array.IndexOf(faces[g], b);
                        if (ga < 0 || gb < 0) continue;
                        int n = faces[g].Length;
                        if ((ga + 1) % n != gb && (gb + 1) % n != ga) continue; // не спільне ребро
                        int v0 = AddVertex(inset[f][i], faceNormals[f], 1f);
                        int v1 = AddVertex(inset[f][(i + 1) % face.Length], faceNormals[f], 1f);
                        int v2 = AddVertex(inset[g][gb], faceNormals[g], 1f);
                        int v3 = AddVertex(inset[g][ga], faceNormals[g], 1f);
                        AddTriangle(v0, v1, v2);
                        AddTriangle(v0, v2, v3);
                    }
                }
            }

            // Кути, де сходяться три й більше граней.
            for (int c = 0; c < corners.Length; c++)
            {
                var points = new List<(Vector3 position, Vector3 normal)>();
                Vector3 axis = Vector3.zero;
                for (int f = 0; f < faces.Length; f++)
                {
                    int i = System.Array.IndexOf(faces[f], c);
                    if (i < 0) continue;
                    points.Add((inset[f][i], faceNormals[f]));
                    axis += faceNormals[f];
                }
                if (points.Count < 3) continue;
                axis.Normalize();
                Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 other = Vector3.Cross(axis, side);
                Vector3 mid = Vector3.zero;
                foreach (var p in points) mid += p.position / points.Count;
                points.Sort((p, q) =>
                    Mathf.Atan2(Vector3.Dot(p.position - mid, other), Vector3.Dot(p.position - mid, side))
                        .CompareTo(Mathf.Atan2(Vector3.Dot(q.position - mid, other), Vector3.Dot(q.position - mid, side))));
                int first = AddVertex(points[0].position, points[0].normal, 1f), previous = -1;
                for (int i = 1; i < points.Count; i++)
                {
                    int current = AddVertex(points[i].position, points[i].normal, 1f);
                    if (previous >= 0) AddTriangle(first, previous, current);
                    previous = current;
                }
            }
        }

        /// <summary>Зменшити контур: кожна сторона зсувається всередину на width.</summary>
        private static Vector3[] Shrink(Vector3[] points, Vector3 normal, float width)
        {
            int n = points.Length;
            var result = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i], toPrev = (points[(i + n - 1) % n] - p).normalized, toNext = (points[(i + 1) % n] - p).normalized;
                float sin = Vector3.Dot(Vector3.Cross(toNext, toPrev), normal); // від'ємний у ввігнутому куті
                Vector3 shift = Mathf.Abs(sin) < 0.05f ? Vector3.Cross(normal, toNext) * width : (toPrev + toNext) * (width / sin);
                result[i] = p + Vector3.ClampMagnitude(shift, width * 4f); // у дуже гострому куті інакше виросла б голка
            }
            return result;
        }

        /// <summary>
        /// Плоска грань із «рамкою» вздовж краю: за нею шейдер малює гравіровану лінію й потертості.
        /// На великих гранях лінія далі від краю й товща; на дрібних її немає.
        /// </summary>
        private void AddFace(Vector3[] points, Vector3 normal)
        {
            float shortest = float.MaxValue;
            for (int i = 0; i < points.Length; i++) shortest = Mathf.Min(shortest, Vector3.Distance(points[i], points[(i + 1) % points.Length]));
            if (shortest < 0.03f)
            {
                AddPolygon(points, normal);
                return;
            }
            bool line = trims && shortest > 0.12f;
            float lineAt = Mathf.Clamp(shortest * 0.10f, 0.014f, 0.09f);
            float width = line ? lineAt * TrimRing : Mathf.Min(shortest * 0.28f, 0.016f), value = line ? TrimLine * TrimRing : width;
            Vector3[] inner = Shrink(points, normal, width);
            for (int i = 0; i < points.Length; i++)
            {
                int next = (i + 1) % points.Length;
                AddQuad(AddVertex(points[i], normal, 0f, 0f), AddVertex(points[next], normal, 0f, 0f), AddVertex(inner[next], normal, 0f, value), AddVertex(inner[i], normal, 0f, value));
            }
            AddPolygon(inner, normal, value);
        }

        // ---------- Тіла обертання ----------

        /// <summary>Циліндр або конус уздовж Y (низ у точці y) з фаскою на краях.</summary>
        public MeshKit Cylinder(float radiusBottom, float radiusTop, float height, int sides = 20, float bevel = 0.02f, float y = 0f)
        {
            float b = Mathf.Min(bevel, height * 0.45f, Mathf.Max(0.0001f, Mathf.Min(radiusBottom, radiusTop)) * 0.8f);
            return Lathe(new[]
            {
                new Vector2(0f, y), new Vector2(Mathf.Max(0f, radiusBottom - b), y), new Vector2(radiusBottom, y + b),
                new Vector2(radiusTop, y + height - b), new Vector2(Mathf.Max(0f, radiusTop - b), y + height), new Vector2(0f, y + height)
            }, sides);
        }

        /// <summary>Порожня труба (дуло, сопло): зовнішній і внутрішній радіуси, глибина отвору.</summary>
        public MeshKit Pipe(float outer, float inner, float height, int sides = 20, float bevel = 0.015f, float depth = -1f)
        {
            if (depth < 0f) depth = height * 0.8f;
            return Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(outer - bevel, 0f), new Vector2(outer, bevel),
                new Vector2(outer, height - bevel), new Vector2(outer - bevel, height),
                new Vector2(inner, height), new Vector2(inner, height - depth), new Vector2(0f, height - depth)
            }, sides);
        }

        public MeshKit Ball(float radius, int sides = 20, int rings = 10, float from = -90f, float to = 90f)
        {
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)rings) * Mathf.Deg2Rad;
                profile[i] = new Vector2(Mathf.Max(0f, Mathf.Cos(a) * radius), Mathf.Sin(a) * radius);
            }
            return Lathe(profile, sides);
        }

        /// <summary>
        /// Тіло обертання навколо Y: контур (радіус, висота) знизу вгору. Довгі відрізки контуру — грані,
        /// короткі між ними — фаски (нормалі беруться від довших сусідів), майже прямі злами згладжуються.
        /// </summary>
        public MeshKit Lathe(Vector2[] profile, int sides = 20)
        {
            float widest = 0f;
            foreach (Vector2 p in profile) widest = Mathf.Max(widest, p.x);
            NewPart(widest * 2f);
            int segments = profile.Length - 1;
            var segNormal = new Vector2[segments];
            var segLength = new float[segments];
            for (int i = 0; i < segments; i++)
            {
                Vector2 d = profile[i + 1] - profile[i];
                segLength[i] = d.magnitude;
                segNormal[i] = new Vector2(d.y, -d.x).normalized;
            }

            for (int i = 0; i < segments; i++)
            {
                if (segLength[i] < 1e-6f) continue;
                Vector2 startNormal = JointNormal(segNormal, segLength, i - 1, i, i);
                Vector2 endNormal = JointNormal(segNormal, segLength, i, i + 1, i);
                bool edge = i > 0 && i < segments - 1
                            && segLength[i] * 2.5f < Mathf.Max(segLength[i - 1], segLength[i + 1])
                            && Vector2.Angle(segNormal[i - 1], segNormal[i + 1]) > 50f;

                var ringA = new int[sides + 1];
                var ringB = new int[sides + 1];
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                    ringA[s] = AddVertex(new Vector3(sin * profile[i].x, profile[i].y, cos * profile[i].x),
                        new Vector3(sin * startNormal.x, startNormal.y, cos * startNormal.x), edge ? 1f : 0f);
                    ringB[s] = AddVertex(new Vector3(sin * profile[i + 1].x, profile[i + 1].y, cos * profile[i + 1].x),
                        new Vector3(sin * endNormal.x, endNormal.y, cos * endNormal.x), edge ? 1f : 0f);
                }
                for (int s = 0; s < sides; s++)
                {
                    AddTriangle(ringA[s], ringA[s + 1], ringB[s + 1]);
                    AddTriangle(ringA[s], ringB[s + 1], ringB[s]);
                }
            }
            return this;
        }

        private static Vector2 JointNormal(Vector2[] n, float[] length, int before, int after, int own)
        {
            if (before < 0) return n[after];
            if (after >= n.Length) return n[before];
            if (length[before] < 1e-6f) return n[after];
            if (length[after] < 1e-6f) return n[before];
            if (Vector2.Angle(n[before], n[after]) < 32f) return (n[before] + n[after]).normalized;
            if (length[before] > length[after] * 2.5f) return n[before];
            if (length[after] > length[before] * 2.5f) return n[after];
            return n[own];
        }

        /// <summary>Кільце («бублик») навколо осі Y.</summary>
        public MeshKit Torus(float radius, float thickness, int segments = 28, int sides = 8, float arc = 360f, float flatten = 1f)
        {
            NewPart(thickness * 2f);
            int count = segments + 1;
            var grid = new int[count, sides + 1];
            for (int i = 0; i < count; i++)
            {
                float a = arc * i / segments * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                for (int s = 0; s <= sides; s++)
                {
                    float b = s * Mathf.PI * 2f / sides;
                    Vector3 normal = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    var offset = dir * (Mathf.Cos(b) * thickness) + Vector3.up * (Mathf.Sin(b) * thickness * flatten);
                    grid[i, s] = AddVertex(dir * radius + offset, normal, 0f);
                }
            }
            for (int i = 0; i < segments; i++)
                for (int s = 0; s < sides; s++)
                {
                    AddTriangle(grid[i, s], grid[i + 1, s], grid[i + 1, s + 1]);
                    AddTriangle(grid[i, s], grid[i + 1, s + 1], grid[i, s + 1]);
                }
            return this;
        }

        /// <summary>Трубка вздовж плавної кривої через задані точки (кабелі, шланги, ремені).</summary>
        public MeshKit Tube(float radius, int sides, params Vector3[] points) => Tube(radius, sides, 0f, 6, points);

        /// <summary>Те саме з «гофрою»: ribs — глибина складок, perSegment — кілець між сусідніми точками.</summary>
        public MeshKit Tube(float radius, int sides, float ribs, int perSegment, params Vector3[] points)
        {
            NewPart(radius * 2f);
            bool closed = points[0] == points[points.Length - 1]; // перша точка = остання: замкнена петля
            int last = points.Length - 1;
            var path = new List<Vector3>();
            for (int i = 0; i < last; i++)
            {
                Vector3 p0 = points[i > 0 ? i - 1 : closed ? last - 1 : 0], p1 = points[i], p2 = points[i + 1];
                Vector3 p3 = points[i + 2 <= last ? i + 2 : closed ? 1 : last];
                for (int k = 0; k < perSegment; k++) path.Add(CatmullRom(p0, p1, p2, p3, k / (float)perSegment));
            }
            path.Add(points[points.Length - 1]);

            Vector3 tangent = (path[1] - path[0]).normalized;
            Vector3 side = Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var grid = new int[path.Count, sides + 1];
            for (int i = 0; i < path.Count; i++)
            {
                int end = path.Count - 1;
                tangent = (path[i < end ? i + 1 : closed ? 1 : end] - path[i > 0 ? i - 1 : closed ? end - 1 : 0]).normalized;
                side = Vector3.ProjectOnPlane(side, tangent).normalized;
                Vector3 up = Vector3.Cross(tangent, side);
                float thickness = radius + (i % 2 == 0 ? ribs : -ribs);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 normal = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    grid[i, s] = AddVertex(path[i] + normal * thickness, normal, 0f);
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    AddTriangle(grid[i, s], grid[i + 1, s], grid[i + 1, s + 1]);
                    AddTriangle(grid[i, s], grid[i + 1, s + 1], grid[i, s + 1]);
                }
            return this;
        }

        private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        // ---------- Дрібні деталі ----------

        /// <summary>Болт: шестикутна голівка вздовж осі Y поточного положення.</summary>
        public MeshKit Bolt(float x, float y, float z, float radius = 0.025f, float height = 0.016f)
        {
            Push(new Vector3(x, y, z));
            Ngon(6, radius, radius * 0.85f, height, radius * 0.2f);
            return Pop();
        }

        /// <summary>Решітка: кілька паралельних планок уздовж X, розкладених по Y (площина решітки — XY).</summary>
        public MeshKit Vent(float x, float y, float z, float width, float height, int count, float depth = 0.03f, float tilt = 25f)
        {
            float step = height / count;
            for (int i = 0; i < count; i++)
            {
                Push(new Vector3(x, y - height * 0.5f + step * (i + 0.5f), z), new Vector3(tilt, 0f, 0f));
                Box(0f, 0f, 0f, width, step * 0.55f, depth, step * 0.1f);
                Pop();
            }
            return this;
        }

        /// <summary>Цифри трафаретом (7 сегментів) у площині XY, лицем до +Z — номер на броні. Хто дивиться назустріч, у того +X ліворуч.</summary>
        public MeshKit Digits(string text, float x, float y, float z, float size, float depth = 0.01f)
        {
            // Сегменти: верх, верх-праворуч, низ-праворуч, низ, низ-ліворуч, верх-ліворуч, середина.
            string[] map = { "1111110", "0110000", "1101101", "1111001", "0110011", "1011011", "1011111", "1110000", "1111111", "1111011" };
            float w = size * 0.5f, h = size, t = size * 0.16f, gap = size * 0.16f;
            float at = x + (text.Length * w + (text.Length - 1) * gap) * 0.5f - w * 0.5f, side = w * 0.5f - t * 0.5f;
            foreach (char ch in text)
            {
                if (ch >= '0' && ch <= '9')
                {
                    string on = map[ch - '0'];
                    if (on[0] == '1') Box(at, y + h * 0.5f - t * 0.5f, z, w, t, depth, 0f);
                    if (on[1] == '1') Box(at - side, y + h * 0.25f, z, t, h * 0.5f, depth, 0f);
                    if (on[2] == '1') Box(at - side, y - h * 0.25f, z, t, h * 0.5f, depth, 0f);
                    if (on[3] == '1') Box(at, y - h * 0.5f + t * 0.5f, z, w, t, depth, 0f);
                    if (on[4] == '1') Box(at + side, y - h * 0.25f, z, t, h * 0.5f, depth, 0f);
                    if (on[5] == '1') Box(at + side, y + h * 0.25f, z, t, h * 0.5f, depth, 0f);
                    if (on[6] == '1') Box(at, y, z, w, t, depth, 0f);
                }
                at -= w + gap;
            }
            return this;
        }

        // ---------- Низький рівень ----------

        /// <summary>uv.x — номер фарби (дробова частина — відтінок плити), uv.y — відстань до краю грані.</summary>
        private int AddVertex(Vector3 position, Vector3 normal, float edge, float trim = NoTrim)
        {
            vertices.Add(matrix.MultiplyPoint3x4(position));
            normals.Add(normalMatrix.MultiplyVector(normal).normalized);
            uvs.Add(new Vector2((slot + 0.15f + 0.7f * shade) / 16f, trim));
            colors.Add(new Color(1f, edge, 0f, outline));
            return vertices.Count - 1;
        }

        private void AddQuad(int a, int b, int c, int d)
        {
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        /// <summary>Трикутник завжди дивиться туди, куди його нормалі, — порядок вершин виправляється сам.</summary>
        private void AddTriangle(int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            bool flip = Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f;
            triangles.Add(a);
            triangles.Add(flip ? c : b);
            triangles.Add(flip ? b : c);
        }

        /// <summary>Плоский багатокутник (зокрема ввігнутий): відрізаємо трикутники-«вуха», поки не лишиться останній.</summary>
        private void AddPolygon(Vector3[] points, Vector3 normal, float trim = NoTrim)
        {
            var index = new List<int>();
            foreach (Vector3 p in points) index.Add(AddVertex(p, normal, 0f, trim));
            if (points.Length == 4)
            {
                AddTriangle(index[0], index[1], index[2]);
                AddTriangle(index[0], index[2], index[3]);
                return;
            }

            var left = new List<int>();
            for (int i = 0; i < points.Length; i++) left.Add(i);
            int guard = 0;
            while (left.Count > 3 && guard++ < 1000)
            {
                bool cut = false;
                for (int i = 0; i < left.Count; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[b]), normal) <= 1e-9f) continue;
                    bool empty = true;
                    foreach (int k in left)
                        if (k != a && k != b && k != c && Inside(points[k], points[a], points[b], points[c], normal)) empty = false;
                    if (!empty) continue;
                    AddTriangle(index[a], index[b], index[c]);
                    left.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut) break;
            }
            if (left.Count == 3) AddTriangle(index[left[0]], index[left[1]], index[left[2]]);
        }

        private static bool Inside(Vector3 p, Vector3 a, Vector3 b, Vector3 c, Vector3 normal) =>
            Vector3.Dot(Vector3.Cross(b - a, p - a), normal) >= 0f &&
            Vector3.Dot(Vector3.Cross(c - b, p - b), normal) >= 0f &&
            Vector3.Dot(Vector3.Cross(a - c, p - c), normal) >= 0f;

        /// <summary>
        /// Вершина для відеокарти: 32 байти замість звичайних 64. Напрямам і кольорам досить малих цілих чисел —
        /// на око різниці немає, а гра вантажиться й малює швидше.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Packed
        {
            public Vector3 position;
            public short nx, ny, nz, nw;
            public sbyte sx, sy, sz, sw;
            public Color32 color;
            public ushort u, v;
        }

        private static readonly VertexAttributeDescriptor[] PackedLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2)
        };

        private static short Short(float x) => (short)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 32767f);
        private static sbyte Byte(float x) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 127f);

        /// <summary>
        /// Готова сітка. У tangent лежить згладжена нормаль — нею малюється контур без розривів на кутах.
        /// packed = false — звичайний формат (його потребує система частинок).
        /// </summary>
        public Mesh ToMesh(string name, bool packed = true)
        {
            var sums = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3Int key = Key(vertices[i]);
                sums.TryGetValue(key, out Vector3 sum);
                sums[key] = sum + normals[i];
            }
            var smooth = new List<Vector4>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 n = sums[Key(vertices[i])].normalized;
                if (n == Vector3.zero) n = normals[i];
                smooth.Add(new Vector4(n.x, n.y, n.z, 1f));
            }

            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            if (packed)
            {
                var data = new Packed[vertices.Count];
                for (int i = 0; i < data.Length; i++)
                    data[i] = new Packed
                    {
                        position = vertices[i], nx = Short(normals[i].x), ny = Short(normals[i].y), nz = Short(normals[i].z),
                        sx = Byte(smooth[i].x), sy = Byte(smooth[i].y), sz = Byte(smooth[i].z), sw = 127,
                        color = colors[i], u = Mathf.FloatToHalf(uvs[i].x), v = Mathf.FloatToHalf(uvs[i].y)
                    };
                mesh.SetVertexBufferParams(data.Length, PackedLayout);
                mesh.SetVertexBufferData(data, 0, 0, data.Length);
            }
            else
            {
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTangents(smooth);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
            }
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3Int Key(Vector3 p) =>
            new Vector3Int(Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f));
    }
}
