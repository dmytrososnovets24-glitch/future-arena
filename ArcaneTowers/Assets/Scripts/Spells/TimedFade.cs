using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Спрайт, який стоїть деякий час і плавно зникає (наприклад, надгробок загиблого юніта).</summary>
    public class TimedFade : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private float holdTime;
        private float fadeTime;
        private float time;
        private Color color;

        public static void Spawn(Sprite sprite, Vector2 position, float height, float hold, float fade, int sortingOrder)
        {
            if (sprite == null) return;

            var go = new GameObject("TimedFade");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, sprite.bounds.size.y));

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;

            var fadeComponent = go.AddComponent<TimedFade>();
            fadeComponent.spriteRenderer = renderer;
            fadeComponent.holdTime = hold;
            fadeComponent.fadeTime = fade;
            fadeComponent.color = renderer.color;
        }

        private void Update()
        {
            time += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01((time - holdTime) / Mathf.Max(0.01f, fadeTime));
            spriteRenderer.color = new Color(color.r, color.g, color.b, alpha);
            if (alpha <= 0f) Destroy(gameObject);
        }
    }
}
