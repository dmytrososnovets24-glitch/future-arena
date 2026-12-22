using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Смужка HP над юнітом або спорудою. Завжди повернута до камери. Це один прямокутник: підкладку, заповнення,
    /// білу «смужку втрати» й поділки малює шейдер Arena/Bar за числами, які йому дає цей скрипт.
    /// Після удару заповнення одразу коротшає, а біла смужка ще мить показує, скільки HP втрачено.
    /// У юнітів смужка з'являється після першої шкоди, у споруд видна завжди (з числом HP).
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private MeshRenderer bar;
        [SerializeField] private Vector2 size = new Vector2(1.2f, 0.2f);
        [Tooltip("Скільки HP в одній поділці")]
        [SerializeField] private float hpPerSegment = 200f;
        [SerializeField] private bool alwaysVisible;
        [Tooltip("Необов'язково: число HP (для споруд)")]
        [SerializeField] private TextMesh label;
        [SerializeField] private TextMesh[] labelOutline;

        /// <summary>На скільки смужка юніта вище (вгору екрана) за верхівку його моделі.</summary>
        public const float Gap = 0.6f;

        private const float ChipDelay = 0.3f;  // скільки біла смужка стоїть після удару
        private const float ChipSpeed = 0.8f;  // як швидко вона наздоганяє заповнення (частка за секунду)
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape"); // ширина, висота, частка HP, частка «втрати»
        private static readonly int SegmentsId = Shader.PropertyToID("_Segments");

        private MaterialPropertyBlock block;
        private float chip = 1f;
        private float chipTimer;
        private float pop; // смужка на мить більшає від удару
        private bool follow; // юніт: смужка тримається над верхівкою моделі

        /// <summary>
        /// Смужка юніта: над головою і ще трохи вгору екрана. Камера дивиться згори, тому інакше смужка лягала б
        /// просто на модель.
        /// </summary>
        public void Follow(float width)
        {
            follow = true;
            size.x = width;
            if (health.Max > 1500f) hpPerSegment = 500f; // у Меха поділок було б забагато
        }

        private void Start()
        {
            block = new MaterialPropertyBlock();
            health.Changed += OnHealthChanged;
            chip = health.Fraction;
            Refresh();
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= OnHealthChanged;
        }

        private void OnHealthChanged(Health _)
        {
            if (health.Fraction < chip)
            {
                chipTimer = ChipDelay; // шкода: біла смужка на мить лишається
                pop = 1f;
            }
            else
            {
                chip = health.Fraction; // лікування: одразу до нового значення
            }
            Refresh();
        }

        private void LateUpdate()
        {
            CameraRig rig = CameraRig.Instance;
            if (rig != null)
            {
                transform.rotation = rig.transform.rotation;
                if (follow) transform.position = health.transform.position + Field.Up * health.Top + rig.transform.up * Gap;
            }

            pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 6f);
            transform.localScale = Vector3.one * (1f + pop * 0.12f);

            if (chip <= health.Fraction) return;
            if (chipTimer > 0f) chipTimer -= Time.deltaTime;
            else chip = Mathf.MoveTowards(chip, health.Fraction, ChipSpeed * Time.deltaTime);
            Refresh();
        }

        private void Refresh()
        {
            bool visible = health.IsAlive && (alwaysVisible || health.Fraction < 1f);
            bar.enabled = visible;
            if (label != null) label.gameObject.SetActive(visible);
            if (!visible) return;

            bar.transform.localScale = new Vector3(size.x, size.y, 1f);
            block.SetColor(ColorId, TeamColors.Get(health.Team));
            block.SetVector(ShapeId, new Vector4(size.x, size.y, health.Fraction, Mathf.Max(chip, health.Fraction)));
            block.SetFloat(SegmentsId, health.Max / hpPerSegment);
            bar.SetPropertyBlock(block);

            if (label != null) WorldText.SetText(label, labelOutline, Mathf.CeilToInt(health.Current).ToString());
        }
    }
}
