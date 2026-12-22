using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Орбітальний удар (у коді — «вогняна куля» з розділу 6 завдання: та сама механіка й ті самі дані).
    /// Поки триває travelTime, на землі звужується приціл, а промінь із неба набирає силу; потім удар:
    /// шкода всім ворогам у радіусі (по спорудах — частка buildingDamageFactor).
    /// </summary>
    public class FireballEffect : MonoBehaviour
    {
        [SerializeField] private MeshRenderer mark;
        [SerializeField] private MeshRenderer beam;

        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private FireballCardData data;
        private Team team;
        private Color color;
        private float progress;
        private MaterialPropertyBlock block;

        public static void Spawn(FireballCardData data, Team team, Vector2 target)
        {
            FireballEffect effect = Instantiate(data.effectPrefab, Field.Point(target), Quaternion.identity);
            effect.data = data;
            effect.team = team;
            effect.color = TeamColors.Get(team);
            effect.block = new MaterialPropertyBlock();
            effect.Show(0f);
            AudioManager.PlayAt(SoundId.StrikeCharge, effect.transform.position);
        }

        private void Update()
        {
            progress += Time.deltaTime / Mathf.Max(0.01f, data.travelTime);
            if (progress >= 1f) Explode();
            else Show(progress);
        }

        /// <summary>Приціл звужується до радіуса удару й блимає, промінь товщає.</summary>
        private void Show(float p)
        {
            float blink = 0.7f + 0.3f * Mathf.Sin(Time.time * 34f);
            mark.transform.localScale = Vector3.one * (data.radius * 2f / 0.97f * Mathf.Lerp(1.7f, 1f, p));
            Paint(mark, Mathf.Lerp(0.35f, 1f, p) * blink);

            float width = Mathf.Lerp(0.10f, 0.9f, p * p);
            beam.transform.localScale = new Vector3(width, width, 30f);
            Paint(beam, Mathf.Lerp(0.25f, 1f, p));
        }

        /// <summary>Застигла мить удару для портрета карти.</summary>
        public void Preview(Color tint, float radius, float width)
        {
            color = tint;
            block = new MaterialPropertyBlock();
            mark.transform.localScale = Vector3.one * (radius * 2f);
            beam.transform.localScale = new Vector3(width, width, 30f);
            Paint(mark, 1f);
            Paint(beam, 1f);
        }

        private void Paint(Renderer target, float alpha)
        {
            block.SetColor(ColorId, new Color(color.r, color.g, color.b, alpha));
            target.SetPropertyBlock(block);
        }

        private void Explode()
        {
            Vector2 center = transform.position;
            // Копія списку: ціль, що гине, видаляється з реєстру під час перебору.
            foreach (Health victim in TargetRegistry.All.ToArray())
            {
                if (victim == null || !victim.IsAlive || victim.Team == team) continue;
                if (victim.EdgeDistanceFrom(center) > data.radius) continue;

                victim.TakeDamage(data.DamageFor(victim), center);
            }

            Fx.Strike(center, color, data.radius);
            GameEvents.RaiseFireballExploded(center, data.radius);
            Destroy(gameObject);
        }
    }
}
