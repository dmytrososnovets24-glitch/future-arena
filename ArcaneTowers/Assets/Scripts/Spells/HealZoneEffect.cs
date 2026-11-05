using System.Linq;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Зона лікування: кожні tickInterval секунд додає HP своїм юнітам (не спорудам) у радіусі.</summary>
    public class HealZoneEffect : MonoBehaviour
    {
        private HealCardData data;
        private Team team;
        private SpriteRenderer spriteRenderer;
        private float elapsed;
        private float tickTimer;
        private int ticksDone;

        public static void Spawn(HealCardData data, Team team, Vector2 position)
        {
            var go = new GameObject("HealZone");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * data.radius * 2f;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = data.effectSprite;
            renderer.color = data.effectColor;
            renderer.sortingOrder = -4; // під юнітами, над землею

            var effect = go.AddComponent<HealZoneEffect>();
            effect.data = data;
            effect.team = team;
            effect.spriteRenderer = renderer;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            tickTimer -= Time.deltaTime;

            // Рівно duration / tickInterval тіків, тож сумарне лікування = totalHeal.
            int totalTicks = Mathf.RoundToInt(data.duration / data.tickInterval);
            if (tickTimer <= 0f && ticksDone < totalTicks)
            {
                tickTimer += data.tickInterval;
                ticksDone++;
                HealAlliesInside();
            }

            // Плавне згасання в останні 0.3 с.
            float fade = Mathf.Clamp01((data.duration - elapsed) / 0.3f);
            Color c = data.effectColor;
            spriteRenderer.color = new Color(c.r, c.g, c.b, c.a * fade);

            if (elapsed >= data.duration) Destroy(gameObject);
        }

        private void HealAlliesInside()
        {
            Vector2 center = transform.position;
            foreach (Health ally in TargetRegistry.All.ToArray())
            {
                if (ally == null || !ally.IsAlive || ally.Team != team) continue;
                if (ally.Layer == UnitLayer.Building) continue;
                if (ally.EdgeDistanceFrom(center) > data.radius) continue;

                ally.Heal(data.HealPerTick);
            }
        }
    }
}
