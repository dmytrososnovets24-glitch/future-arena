using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Тимчасовий візуальний ефект: коло розширюється і зникає (вибух, спалах).</summary>
    public class FadingCircle : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private float spriteSize = 1f;
        private float duration;
        private float startSize;
        private float endSize;
        private Color color;
        private float time;

        /// <summary>startSize / endSize — діаметр у світових одиницях (незалежно від розміру спрайта).</summary>
        public static void Spawn(Sprite sprite, Vector2 position, Color color, float startSize, float endSize,
            float duration, int sortingOrder = 450)
        {
            if (sprite == null) return;

            var go = new GameObject("FadingCircle");
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;

            var effect = go.AddComponent<FadingCircle>();
            effect.spriteRenderer = renderer;
            effect.spriteSize = Mathf.Max(0.01f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            effect.color = color;
            effect.startSize = startSize;
            effect.endSize = endSize;
            effect.duration = duration;
            effect.Apply(0f);
        }

        private void Update()
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            Apply(t);
            if (t >= 1f) Destroy(gameObject);
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t); // швидко на початку, повільно в кінці
            transform.localScale = Vector3.one * (Mathf.Lerp(startSize, endSize, eased) / spriteSize);
            spriteRenderer.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
        }
    }
}
