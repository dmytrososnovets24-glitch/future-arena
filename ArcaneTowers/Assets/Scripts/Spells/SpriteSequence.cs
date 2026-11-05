using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Одноразова кадрова анімація (вибух, хмара пилу): показує кадри по черзі й зникає.
    /// </summary>
    public class SpriteSequence : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Sprite[] frames;
        private float framesPerSecond;
        private float time;

        public static void Spawn(Sprite[] frames, Vector2 position, float size, Color color,
            float framesPerSecond = 18f, int sortingOrder = 520)
        {
            if (frames == null || frames.Length == 0) return;

            var go = new GameObject("SpriteSequence");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            // Масштаб так, щоб кадр мав діаметр size одиниць.
            float spriteSize = Mathf.Max(frames[0].bounds.size.x, frames[0].bounds.size.y);
            go.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, spriteSize));

            var sequence = go.AddComponent<SpriteSequence>();
            sequence.spriteRenderer = renderer;
            sequence.frames = frames;
            sequence.framesPerSecond = framesPerSecond;
        }

        private void Update()
        {
            time += Time.deltaTime;
            int frame = Mathf.FloorToInt(time * framesPerSecond);
            if (frame >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            spriteRenderer.sprite = frames[frame];
        }
    }
}
