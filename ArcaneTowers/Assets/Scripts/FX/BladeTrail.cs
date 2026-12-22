using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Світний слід за лезом: запам'ятовує, де були основа й вістря леза в останні миті, і натягує між цими точками
    /// стрічку. Між кадрами точки згладжуються кривою, тому слід швидкого удару — плавна дуга, а не ламана.
    /// </summary>
    public class BladeTrail : MonoBehaviour
    {
        [SerializeField] private Transform bladeBase;
        [SerializeField] private Transform bladeTip;
        [SerializeField] private Material material;
        [SerializeField] private float lifetime = 0.16f;

        private struct Sample
        {
            public Vector3 Base, Tip;
            public float Age;
        }

        private readonly List<Sample> samples = new List<Sample>();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private Mesh mesh;
        private GameObject ribbon;

        public bool Emitting { get; set; }
        public Color Color { get; set; } = Color.cyan;

        private void Create()
        {
            mesh = new Mesh { name = "BladeTrail" };
            mesh.MarkDynamic();
            ribbon = new GameObject("BladeTrail");
            ribbon.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = ribbon.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Tick(float dt)
        {
            for (int i = samples.Count - 1; i >= 0; i--)
            {
                Sample s = samples[i];
                s.Age += dt;
                if (s.Age > lifetime) samples.RemoveAt(i);
                else samples[i] = s;
            }
            if (Emitting) samples.Add(new Sample { Base = bladeBase.position, Tip = bladeTip.position });
            Rebuild();
        }

        private void Rebuild()
        {
            if (samples.Count < 2)
            {
                if (ribbon != null) ribbon.SetActive(false);
                return;
            }
            if (ribbon == null) Create();
            ribbon.SetActive(true);

            vertices.Clear(); colors.Clear(); uvs.Clear(); triangles.Clear();
            const int smooth = 6;
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Sample a = samples[Mathf.Max(0, i - 1)], b = samples[i], c = samples[i + 1], d = samples[Mathf.Min(samples.Count - 1, i + 2)];
                for (int k = 0; k <= (i == samples.Count - 2 ? smooth : smooth - 1); k++)
                {
                    float t = k / (float)smooth;
                    float life = 1f - Mathf.Lerp(b.Age, c.Age, t) / lifetime;
                    Vector3 tip = Curve(a.Tip, b.Tip, c.Tip, d.Tip, t), root = Curve(a.Base, b.Base, c.Base, d.Base, t);
                    // До хвоста слід звужується до вістря.
                    root = Vector3.Lerp(tip, root, Mathf.Pow(life, 0.7f));
                    float alpha = life * life;
                    vertices.Add(root);
                    vertices.Add(tip);
                    colors.Add(new Color(Color.r, Color.g, Color.b, alpha * 0.6f));
                    colors.Add(new Color(Color.r, Color.g, Color.b, alpha));
                    uvs.Add(new Vector2(life, 0f));
                    uvs.Add(new Vector2(life, 1f));
                }
            }
            for (int i = 0; i < vertices.Count / 2 - 1; i++)
            {
                int v = i * 2;
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 3);
                triangles.Add(v); triangles.Add(v + 3); triangles.Add(v + 2);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        private void OnDestroy()
        {
            if (ribbon == null) return;
            if (Application.isPlaying) { Destroy(ribbon); Destroy(mesh); }
            else { DestroyImmediate(ribbon); DestroyImmediate(mesh); }
        }
    }
}
