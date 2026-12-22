using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Тканина шарфа: ланцюжок точок, зв'язаних відстанню (метод Верле). Перша точка прикріплена до шиї, решту тягнуть
    /// рух, тяжіння й вітер. Поверх точок натягується плавна сітка зі складками, що біжать до кінця, білою смугою
    /// й роздвоєним кінцем.
    /// </summary>
    public class Scarf : MonoBehaviour
    {
        private const int Columns = 7;      // точок упоперек тканини
        private const int Smooth = 3;       // рядків сітки між сусідніми точками ланцюжка
        private const float Paint = 0.5f / 16f, White = 3.5f / 16f; // комірки палітри команди

        [SerializeField] private Material material;
        [SerializeField] private int points = 8;
        [SerializeField] private float length = 0.75f;
        [SerializeField] private float width = 0.11f;
        [SerializeField] private float phase;

        private Vector3[] position, previous;
        private Mesh mesh;
        private GameObject ribbon;
        private Vector3[] row;                  // точки сітки: рядки × стовпці
        private Vector3[] vertices, normals;
        private float time;

        private float Scale => transform.lossyScale.y;
        private int Rows => (points - 1) * Smooth + 1;

        private void Create()
        {
            position = new Vector3[points];
            previous = new Vector3[points];
            Vector3 back = -transform.root.forward;
            for (int i = 0; i < points; i++)
                position[i] = previous[i] = transform.position + (back * 0.8f - Field.Up * 0.6f).normalized * (length * Scale * i / (points - 1));

            // Кожна смужка між двома рядками має власні вершини: інакше колір білої смуги розтікався б на сусідні.
            int strips = Rows - 1, perStrip = Columns * 4;
            row = new Vector3[Rows * Columns];
            vertices = new Vector3[strips * perStrip];
            normals = new Vector3[strips * perStrip];
            var uv = new Vector2[strips * perStrip];
            var colors = new Color[strips * perStrip];
            var triangles = new int[strips * (Columns - 1) * 12];
            int t = 0;
            for (int s = 0; s < strips; s++)
            {
                float along = (s + 0.5f) / strips;
                bool white = along > 0.80f && along < 0.90f;
                for (int c = 0; c < Columns; c++)
                    for (int end = 0; end < 2; end++)
                    {
                        float across = c / (Columns - 1f) * 2f - 1f;
                        int v = s * perStrip + (c * 2 + end) * 2;
                        // uv.y — відстань до краю тканини: шейдер малює вздовж неї шов.
                        uv[v] = uv[v + 1] = new Vector2(white ? White : Paint, (1f - Mathf.Abs(across)) * width * 0.5f);
                        colors[v] = colors[v + 1] = new Color(Mathf.Lerp(0.5f, 1f, along * 1.5f), 0f, 0f, 0f);
                    }
                for (int c = 0; c < Columns - 1; c++)
                {
                    int a = s * perStrip + c * 4, b = a + 2, d = a + 4, e = a + 6; // a, d — початок смужки; b, e — кінець
                    foreach (int i in new[] { a, e, d, a, b, e }) triangles[t++] = i;                     // лице
                    foreach (int i in new[] { a + 1, d + 1, e + 1, a + 1, e + 1, b + 1 }) triangles[t++] = i; // виворіт
                }
            }

            mesh = new Mesh { name = "Scarf" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;

            ribbon = new GameObject("Scarf");
            ribbon.AddComponent<MeshFilter>().sharedMesh = mesh;
            ribbon.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Tick(float dt)
        {
            if (ribbon == null) Create();
            if (dt <= 0f) return;
            time += dt;
            Simulate(dt);
            BuildSurface();
        }

        // ---------- Рух ----------

        private void Simulate(float dt)
        {
            float segment = length * Scale / (points - 1);
            Vector3 body = transform.root.position + Field.Up * (0.75f * Scale);

            for (int i = 1; i < points; i++)
            {
                // Рухається за інерцією + тяжіння + поривчастий вітер упоперек.
                Vector3 velocity = (position[i] - previous[i]) * Mathf.Pow(0.90f, dt * 60f);
                previous[i] = position[i];
                float flutter = Mathf.Sin(time * 7.5f + i * 0.9f + phase) * 1.6f + Mathf.Sin(time * 12.3f + i * 1.7f + phase) * 0.8f;
                Vector3 force = -Field.Up * 3.2f + transform.root.right * flutter - transform.root.forward * 1.4f;
                position[i] += velocity + force * (dt * dt * Scale);
            }
            position[0] = transform.position;
            for (int pass = 0; pass < 5; pass++)
            {
                for (int i = 1; i < points; i++)
                {
                    Vector3 delta = position[i] - position[i - 1];
                    float distance = Mathf.Max(delta.magnitude, 0.0001f);
                    Vector3 correction = delta * ((distance - segment) / distance);
                    if (i == 1) position[i] -= correction;
                    else { position[i] -= correction * 0.5f; position[i - 1] += correction * 0.5f; }
                    // Не проходити крізь спину.
                    Vector3 from = position[i] - body;
                    float radius = 0.24f * Scale;
                    if (from.magnitude < radius) position[i] = body + from.normalized * radius;
                    if (Field.Height(position[i]) < 0.03f) position[i].z = -0.03f;
                }
                position[0] = transform.position;
            }
        }

        // ---------- Тканина ----------

        private void BuildSurface()
        {
            int rows = Rows;
            Vector3 side = transform.right;
            for (int r = 0; r < rows; r++)
            {
                float t = r / (rows - 1f);
                Vector3 center = Curve(r / (float)Smooth);
                Vector3 along = (Curve((r + 1f) / Smooth) - Curve((r - 1f) / Smooth)).normalized;
                Vector3 across = Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 normal = Vector3.Cross(along, across);
                float half = width * Scale * 0.5f * Mathf.Lerp(0.50f, 1.15f, Mathf.Sqrt(t));
                float fold = half * Mathf.Lerp(0.45f, 0.24f, t); // біля вузла тканина зібрана густіше
                for (int c = 0; c < Columns; c++)
                {
                    float u = c / (Columns - 1f) * 2f - 1f;
                    float wave = Mathf.Cos(u * 4.4f + phase + Mathf.Sin(t * 5f - time * 5f) * 0.9f);
                    float notch = Mathf.SmoothStep(0f, 1f, (t - 0.86f) / 0.14f) * (1f - Mathf.Abs(u)) * half * 1.7f; // роздвоєний кінець
                    row[r * Columns + c] = center + across * (half * u) + normal * (fold * wave) - along * notch;
                }
            }

            int v = 0;
            for (int s = 0; s < rows - 1; s++)
                for (int c = 0; c < Columns; c++)
                    for (int end = 0; end < 2; end++)
                    {
                        int r = s + end;
                        vertices[v] = vertices[v + 1] = row[r * Columns + c];
                        Vector3 down = row[Mathf.Min(r + 1, rows - 1) * Columns + c] - row[Mathf.Max(r - 1, 0) * Columns + c];
                        Vector3 right = row[r * Columns + Mathf.Min(c + 1, Columns - 1)] - row[r * Columns + Mathf.Max(c - 1, 0)];
                        Vector3 normal = Vector3.Cross(down, right).normalized;
                        // Тонка тканина просвічує, тому виворіт не чорний: обидві нормалі трохи підняті вгору.
                        normals[v] = (normal + Field.Up * 0.6f).normalized;
                        normals[v + 1] = (Field.Up * 0.6f - normal).normalized;
                        v += 2;
                    }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        /// <summary>Плавна крива через точки ланцюжка (сплайн Кетмулла — Рома).</summary>
        private Vector3 Curve(float at)
        {
            at = Mathf.Clamp(at, 0f, points - 1.001f);
            int i = (int)at;
            float t = at - i;
            Vector3 a = position[Mathf.Max(i - 1, 0)], b = position[i], c = position[i + 1], d = position[Mathf.Min(i + 2, points - 1)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        /// <summary>Відпустити: шарф зникає разом із власником.</summary>
        private void OnDestroy()
        {
            if (ribbon == null) return;
            if (Application.isPlaying) { Destroy(ribbon); Destroy(mesh); }
            else { DestroyImmediate(ribbon); DestroyImmediate(mesh); }
        }
    }
}
