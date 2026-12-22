using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Світіння для інтерфейсу: м'яка кругла пляма або промені, що розходяться від центру.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiGlow : MaskableGraphic
    {
        [Tooltip("Скільки променів; 0 — суцільна м'яка пляма")]
        [SerializeField] private int rays;

        public void SetRays(int count)
        {
            rays = count;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (rays > 0) Rays(vh, r.center, r.size * 0.5f);
            else Disc(vh, r.center, r.size * 0.5f);
        }

        private Color Tint(float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        /// <summary>Промінь яскравий посередині, а до країв і до кінця плавно згасає.</summary>
        private void Rays(VertexHelper vh, Vector2 center, Vector2 half)
        {
            const int steps = 5;
            for (int i = 0; i < rays; i++)
            {
                float middle = i * Mathf.PI * 2f / rays, width = Mathf.PI / rays * (i % 2 == 0 ? 0.95f : 0.60f);
                int first = vh.currentVertCount;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps, fade = (1f - t) * (1f - t);
                    vh.AddVert(center + Rim(middle - width, half * t), Tint(0f), Vector4.zero);
                    vh.AddVert(center + Rim(middle, half * t), Tint(fade), Vector4.zero);
                    vh.AddVert(center + Rim(middle + width, half * t), Tint(0f), Vector4.zero);
                }
                for (int s = 0; s < steps; s++)
                {
                    int a = first + s * 3, b = a + 3;
                    vh.AddTriangle(a, b, b + 1);
                    vh.AddTriangle(a, b + 1, a + 1);
                    vh.AddTriangle(a + 1, b + 1, b + 2);
                    vh.AddTriangle(a + 1, b + 2, a + 2);
                }
            }
        }

        private void Disc(VertexHelper vh, Vector2 center, Vector2 half)
        {
            const int sides = 40, rings = 5;
            vh.AddVert(center, color, Vector4.zero);
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = ring / (float)rings, fade = (1f - t) * (1f - t);
                for (int i = 0; i < sides; i++) vh.AddVert(center + Rim(i * Mathf.PI * 2f / sides, half * t), Tint(fade), Vector4.zero);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                vh.AddTriangle(0, 1 + i, 1 + next);
                for (int ring = 0; ring < rings - 1; ring++)
                {
                    int a = 1 + ring * sides, b = a + sides;
                    vh.AddTriangle(a + i, b + i, b + next);
                    vh.AddTriangle(a + i, b + next, a + next);
                }
            }
        }

        private static Vector2 Rim(float angle, Vector2 half) => new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);
    }
}
