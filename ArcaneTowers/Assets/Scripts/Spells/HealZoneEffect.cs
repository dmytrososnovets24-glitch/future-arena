using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Зона ремонту: кожні tickInterval секунд додає HP своїм юнітам (не спорудам) у радіусі.
    /// Вигляд: світне коло з сіткою, невисока енергетична стінка по краю і «плюсики», що здіймаються з підлоги.
    /// </summary>
    public class HealZoneEffect : MonoBehaviour
    {
        [SerializeField] private MeshRenderer field;
        [SerializeField] private MeshRenderer wall;
        [SerializeField] private Color color = new Color(0.25f, 1f, 0.62f);

        private const float GrowTime = 0.28f; // коло розкривається на початку
        private const float FadeTime = 0.35f; // і згасає в кінці
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private HealCardData data;
        private Team team;
        private MaterialPropertyBlock block;
        private float elapsed;
        private float tickTimer;
        private float plusTimer;
        private int ticksDone;

        public static void Spawn(HealCardData data, Team team, Vector2 position)
        {
            HealZoneEffect effect = Instantiate(data.effectPrefab, Field.Point(position), Quaternion.identity);
            effect.data = data;
            effect.team = team;
            effect.block = new MaterialPropertyBlock();
            effect.Show();
            AudioManager.PlayAt(SoundId.Repair, effect.transform.position);
            Fx.Ring(Field.Point(position, 0.05f), effect.color, data.radius * 1.4f, 0.5f);
            Fx.Light(Field.Point(position, 1.5f), effect.color, data.radius * 3f, 7f, 0.5f);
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

            plusTimer -= Time.deltaTime;
            if (plusTimer <= 0f && elapsed < data.duration - FadeTime)
            {
                plusTimer = 0.07f;
                Vector2 point = (Vector2)transform.position + Random.insideUnitCircle * (data.radius * 0.88f);
                Fx.Plus(Field.Point(point, 0.1f), Random.Range(0.18f, 0.34f), color);
            }

            Show();
            if (elapsed >= data.duration) Destroy(gameObject);
        }

        /// <summary>Розкрите поле для портрета карти.</summary>
        public void Preview(float radius)
        {
            block = new MaterialPropertyBlock();
            field.transform.localScale = Vector3.one * (radius * 2f / 0.97f);
            wall.transform.localScale = new Vector3(radius, radius, 1.1f);
            Paint(field, 1f);
            Paint(wall, 0.8f);
        }

        /// <summary>Коло розкривається з легким перескоком і плавно згасає наприкінці.</summary>
        private void Show()
        {
            float grow = Mathf.Clamp01(elapsed / GrowTime);
            float open = Mathf.Sin(grow * Mathf.PI * 0.5f) * (1f + Mathf.Sin(grow * Mathf.PI) * 0.12f);
            float left = Mathf.Clamp01((data.duration - elapsed) / FadeTime);
            float radius = data.radius * Mathf.Max(open, 0.01f);
            field.transform.localScale = Vector3.one * (radius * 2f / 0.97f);
            wall.transform.localScale = new Vector3(radius, radius, 1.1f * open * left);
            Paint(field, left);
            Paint(wall, left * 0.8f);
        }

        private void Paint(Renderer target, float alpha)
        {
            block.SetColor(ColorId, new Color(color.r, color.g, color.b, alpha));
            target.SetPropertyBlock(block);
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
                Fx.Heal(ally.Position, 0.5f + ally.Radius * 1.4f, color);
            }
        }
    }
}
