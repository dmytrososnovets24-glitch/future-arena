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
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Tower : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private TowerType type;
        [SerializeField] private LaneSide lane;
        [SerializeField] private TowerData data;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform firePoint;

        private Health health;
        private float cooldown;

        public Team Team => team;
        public TowerType Type => type;
        public LaneSide Lane => lane;
        public Health Health => health;

        private void Awake()
        {
            health = GetComponent<Health>();
            health.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius);
            health.Died += OnDied;
        }

        private void Update()
        {
            if (!health.IsAlive) return;

            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;

            // Щоразу беремо найближчу допустиму ціль у радіусі (вимога розділу 3).
            Health target = TargetRegistry.FindClosest(
                transform.position, team.Opponent(), data.targets, data.attackRange);

            if (target != null)
            {
                Fire(target);
                cooldown = data.attackInterval;
            }
        }

        private void Fire(Health target)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            Projectile projectile = Instantiate(data.projectilePrefab, origin, Quaternion.identity);
            projectile.Launch(target, data.damage, data.projectileSpeed);
        }

        private void OnDied(Health _)
        {
            // Руйнування: сіра «руїна» + хмара пилу. Детальніші ефекти — на етапі 4.
            if (body != null)
            {
                body.color = new Color(0.35f, 0.35f, 0.35f);
                body.transform.localScale *= 0.8f;
            }

            SpriteRenderer crown = firePoint != null ? firePoint.GetComponent<SpriteRenderer>() : null;
            if (crown != null)
            {
                FadingCircle.Spawn(crown.sprite, transform.position, new Color(0.6f, 0.55f, 0.5f, 0.8f),
                    data.bodyRadius, data.bodyRadius * 4f, 0.7f);
                crown.enabled = false;
            }

            Debug.Log($"[Arcane Towers] Зруйновано: {name}");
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
