using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Бойова одиниця на полі. Зв'язує дані (UnitData) з компонентами здоров'я, руху й бою та щокадру розповідає
    /// 3D-моделі (UnitView), що юніт робить. Модель — окремий об'єкт: коли юніт гине, вона ще падає й вибухає.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(UnitMovement), typeof(UnitCombat))]
    public class Unit : MonoBehaviour
    {
        [SerializeField] private HealthBar healthBar;

        private float lastHp;

        public UnitData Data { get; private set; }
        public Team Team { get; private set; }
        public Lane Lane { get; private set; }
        public Health Health { get; private set; }
        public UnitMovement Movement { get; private set; }
        public UnitCombat Combat { get; private set; }
        public UnitView View { get; private set; }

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

            Health.Setup(team, data.layer, Mathf.Round(data.maxHp * StatMultiplier), data.bodyRadius);
            lastHp = Health.Current;
            Health.Changed += OnHealthChanged;
            Health.Died += OnDied;

            Movement.Init(this);
            Combat.Init(this);

            View = Instantiate(data.ViewFor(team), transform.parent);
            View.Init(team, transform.position, data.visualScale);
            UpdateHeights();
            healthBar.Follow(1f + data.bodyRadius * 0.47f);

            GameEvents.RaiseUnitSpawned(this);
        }

        /// <summary>Прокачані карти гравця сильніші (у тестах прокачка вимкнена).</summary>
        public float StatMultiplier => Team == Team.Player && !PlayerProgress.SuppressMatchRecording
            ? PlayerProgress.GetCardStatMultiplier(Data.displayName)
            : 1f;

        private void LateUpdate()
        {
            if (!Health.IsAlive) return;

            Health target = Combat.Target;
            bool hasTarget = target != null && target.IsAlive;
            View.Tick(transform.position, new ViewInput
            {
                Velocity = Movement.Velocity,
                HasTarget = hasTarget,
                Target = hasTarget ? target.SurfacePoint(transform.position) : Vector3.zero
            }, Time.deltaTime);
            UpdateHeights();
        }

        /// <summary>Куди в нього цілитися і де тримати смужку HP. Щокадру, бо дрон міняє висоту.</summary>
        private void UpdateHeights()
        {
            Health.AimHeight = View.AimHeight;
            Health.Top = View.Height;
        }

        private void OnHealthChanged(Health health)
        {
            if (health.IsAlive && health.Current < lastHp)
                View.Hit(health.HitFrom, (lastHp - health.Current) / health.Max);
            lastHp = health.Current;
        }

        private void OnDied(Health health)
        {
            GameEvents.RaiseUnitDied(this);
            View.Die(health.HitFrom);
            Destroy(gameObject);
        }
    }
}
