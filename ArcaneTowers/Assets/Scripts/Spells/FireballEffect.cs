using System.Linq;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Політ вогняної кулі від своєї сторони до точки і вибух.</summary>
    public class FireballEffect : MonoBehaviour
    {
        private FireballCardData data;
        private Team team;
        private Vector2 start;
        private Vector2 target;
        private float progress;

        public static void Spawn(FireballCardData data, Team team, Vector2 target)
        {
            var go = new GameObject("Fireball");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = data.effectSprite;
            renderer.color = data.effectColor;
            renderer.sortingOrder = 550;
            // Розмір кулі ≈ 1.3 одиниці незалежно від розміру спрайта.
            float spriteSize = data.effectSprite != null
                ? Mathf.Max(data.effectSprite.bounds.size.x, data.effectSprite.bounds.size.y) : 1f;
            go.transform.localScale = Vector3.one * (1.3f / Mathf.Max(0.01f, spriteSize));

            var effect = go.AddComponent<FireballEffect>();
            effect.data = data;
            effect.team = team;
            effect.target = target;
            // Куля вилітає з боку своєї бази.
            effect.start = target - new Vector2(0f, team.ForwardSign() * 7f);
            go.transform.position = effect.start;
        }

        private void Update()
        {
            progress += Time.deltaTime / Mathf.Max(0.01f, data.travelTime);
            transform.position = Vector2.Lerp(start, target, progress);
            transform.Rotate(0f, 0f, 540f * Time.deltaTime); // брила обертається в польоті

            if (progress >= 1f)
                Explode();
        }

        private void Explode()
        {
            // Копія списку: ціль, що гине, видаляється з реєстру під час перебору.
            foreach (Health victim in TargetRegistry.All.ToArray())
            {
                if (victim == null || !victim.IsAlive || victim.Team == team) continue;
                if (victim.EdgeDistanceFrom(target) > data.radius) continue;

                victim.TakeDamage(data.DamageFor(victim));
            }

            GameEvents.RaiseFireballExploded(target, data.radius);

            if (data.explosionFrames != null && data.explosionFrames.Length > 0)
                SpriteSequence.Spawn(data.explosionFrames, target, data.radius * 2.4f, Color.white);
            else
                FadingCircle.Spawn(data.effectSprite, target, data.effectColor, 0.5f, data.radius * 2f, 0.45f);

            Destroy(gameObject);
        }
    }
}
