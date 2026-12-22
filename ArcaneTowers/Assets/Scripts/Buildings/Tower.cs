using UnityEngine;

namespace ArcaneTowers
{
    public enum TowerType
    {
        Fortress, // головна фортеця: її знищення одразу завершує матч
        Side      // захисна башта біля дороги
    }

    /// <summary>
    /// Башта або фортеця: автоматично стріляє в найближчу ворожу ціль у своєму радіусі.
    /// Тут лише правила; гармати, броню, що відлітає, і вибухи показує 3D-модель — TowerView.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Tower : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private TowerType type;
        [SerializeField] private LaneSide lane;
        [SerializeField] private TowerData data;
        [SerializeField] private TowerView view;

        private Health health;
        private float cooldown;
        private float lastHp;

        public Team Team => team;
        public TowerType Type => type;
        public LaneSide Lane => lane;
        public Health Health => health;
        public TowerView View => view;

        /// <summary>Найближча ціль у радіусі (оновлюється щокадру; null — цілі немає). За нею стежать гармати.</summary>
        public Health Target { get; private set; }

        private void Awake()
        {
            health = GetComponent<Health>();
            health.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius);
            health.AimHeight = view.Height * 0.4f;
            health.Top = view.Height;
            lastHp = health.Current;
            health.Changed += OnHealthChanged;
            health.Died += OnDied;
            view.Init(team, transform.position, new Vector2(0f, team == Team.Player ? 1f : -1f));
        }

        private void Update()
        {
            if (!health.IsAlive) return;

            // Щоразу беремо найближчу допустиму ціль у радіусі (вимога розділу 3).
            Target = TargetRegistry.FindClosest(
                transform.position, team.Opponent(), data.targets, data.attackRange);

            cooldown -= Time.deltaTime;
            if (cooldown > 0f || Target == null) return;

            Fire(Target);
            cooldown = data.attackInterval;
        }

        private void LateUpdate()
        {
            bool aiming = health.IsAlive && Target != null && Target.IsAlive;
            view.Tick(aiming, aiming ? Target.SurfacePoint(transform.position) : Vector3.zero, Time.deltaTime);
        }

        private void Fire(Health target)
        {
            view.Fire(target.SurfacePoint(transform.position));
            Projectile projectile = Instantiate(data.ProjectileFor(team), view.ShotOrigin, Quaternion.identity);
            projectile.Launch(target, data.damage, data.projectileSpeed);
            GameEvents.RaiseTowerFired(this);
        }

        private void OnHealthChanged(Health h)
        {
            // Звідки влучили, правила не знають; найімовірніше — від найближчого ворога.
            Vector2 from = Target != null ? Target.transform.position : transform.position + (Vector3)Random.insideUnitCircle;
            view.SetHealth(h.Fraction, h.Current < lastHp, from);
            lastHp = h.Current;
        }

        private void OnDied(Health _)
        {
            view.Collapse();
            Debug.Log($"[Future Arena] Зруйновано: {name}");
            GameEvents.RaiseTowerDestroyed(this);
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.attackRange + data.bodyRadius);
        }
    }
}
