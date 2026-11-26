using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Бойова одиниця на полі. Зв'язує дані (UnitData) з компонентами здоров'я, руху, бою та анімації.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(UnitMovement), typeof(UnitCombat))]
    public class Unit : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private GameObject healthBar;

        /// <summary>Висота, на яку повітряний юніт піднятий над землею (і над своєю тінню).</summary>
        public const float HoverHeight = 0.7f;

        public UnitData Data { get; private set; }
        public Team Team { get; private set; }
        public Lane Lane { get; private set; }
        public Health Health { get; private set; }
        public UnitMovement Movement { get; private set; }
        public UnitCombat Combat { get; private set; }
        public UnitAnimator Animator { get; private set; }
        public UnitSpriteAnimator SpriteAnimator { get; private set; }
        public UnitLook Look { get; private set; }
        public SpriteRenderer Body => body;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Movement = GetComponent<UnitMovement>();
            Combat = GetComponent<UnitCombat>();
            Animator = GetComponent<UnitAnimator>();
            SpriteAnimator = GetComponent<UnitSpriteAnimator>();
        }

        /// <summary>Викликається одразу після створення юніта.</summary>
        public void Init(UnitData data, Team team, Lane lane)
        {
            Data = data;
            Team = team;
            Lane = lane;
            Look = data.LookFor(team);

            Health.Setup(team, data.layer, data.maxHp, data.bodyRadius);
            Health.Died += OnDied;

            Sprite sprite = Look != null ? Look.Portrait : data.SpriteFor(team);
            if (sprite != null) body.sprite = sprite;
            body.color = Color.Lerp(data.color, TeamColors.Get(team), data.teamTint);
            body.flipX = team == Team.Enemy; // вороги на старті «дивляться» в інший бік

            // Кільце під юнітом у кольорі команди — одразу видно, чий це юніт.
            if (shadow != null)
            {
                Color ring = TeamColors.Get(team);
                shadow.color = new Color(ring.r, ring.g, ring.b, 0.55f);
            }

            PlaceHealthBar(sprite);

            Movement.Init(this);
            Combat.Init(this);
            if (SpriteAnimator != null) SpriteAnimator.Init(this, Look);
            if (Animator != null) Animator.Init(this);

            GameEvents.RaiseUnitSpawned(this);
        }

        /// <summary>Смужка HP — над головою (з урахуванням зросту спрайта і польоту).</summary>
        private void PlaceHealthBar(Sprite sprite)
        {
            if (healthBar == null) return;

            float top;
            if (Look != null && sprite != null)
                top = sprite.bounds.max.y * Data.visualScale + 0.15f; // точка опори персонажа — біля ніг
            else
                top = healthBar.transform.localPosition.y;

            if (Data.layer == UnitLayer.Air) top += HoverHeight;
            healthBar.transform.localPosition = new Vector3(0f, top, 0f);
        }

        private void LateUpdate()
        {
            // Хто нижче на екрані — малюється поверх (ефект глибини). Повітряні — над наземними.
            int order = (Data.layer == UnitLayer.Air ? 400 : 200) - Mathf.RoundToInt(transform.position.y * 5f);
            body.sortingOrder = order;
            if (shadow != null) shadow.sortingOrder = Data.layer == UnitLayer.Air ? 150 : 100;
        }

        private void OnDied(Health _)
        {
            // Мертвий юніт більше не рухається і не б'є; після анімації об'єкт видаляється.
            Combat.enabled = false;
            Movement.enabled = false;
            if (healthBar != null) healthBar.SetActive(false);
            GameEvents.RaiseUnitDied(this);

            // Надгробок на місці загиблого (деталь з набору персонажів).
            if (Look != null && Look.grave != null)
                TimedFade.Spawn(Look.grave, transform.position + Vector3.up * 0.35f, 0.75f, 1.6f, 0.8f, 90);

            if (Animator != null) Animator.PlayDeath(() => Destroy(gameObject));
            else Destroy(gameObject);
        }
    }
}
