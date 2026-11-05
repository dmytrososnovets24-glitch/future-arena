using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Бойова одиниця на полі. Зв'язує дані (UnitData) з компонентами здоров'я, руху та бою.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(UnitMovement), typeof(UnitCombat))]
    public class Unit : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        public UnitData Data { get; private set; }
        public Team Team { get; private set; }
        public Lane Lane { get; private set; }
        public Health Health { get; private set; }
        public UnitMovement Movement { get; private set; }
        public UnitCombat Combat { get; private set; }
        public SpriteRenderer Body => body;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Movement = GetComponent<UnitMovement>();
            Combat = GetComponent<UnitCombat>();
        }

        /// <summary>Викликається одразу після створення юніта.</summary>
        public void Init(UnitData data, Team team, Lane lane)
        {
            Data = data;
            Team = team;
            Lane = lane;

            Health.Setup(team, data.layer, data.maxHp, data.bodyRadius);
            Health.Died += OnDied;

            if (data.sprite != null) body.sprite = data.sprite;
            body.color = TeamColors.Tint(data.color, team);
            body.transform.localScale = Vector3.one * data.visualScale;

            Movement.Init(this);
            Combat.Init(this);

            GameEvents.RaiseUnitSpawned(this);
        }

        private void LateUpdate()
        {
            // Хто нижче на екрані — малюється поверх (ефект глибини). Повітряні — над наземними.
            int layerBase = Data.layer == UnitLayer.Air ? 400 : 200;
            body.sortingOrder = layerBase - Mathf.RoundToInt(transform.position.y * 5f);
        }

        private void OnDied(Health _)
        {
            // Поки що просто зникає; анімація смерті з'явиться на етапі 3.
            Destroy(gameObject);
        }
    }
}
