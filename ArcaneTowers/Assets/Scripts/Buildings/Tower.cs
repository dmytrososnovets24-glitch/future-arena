using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public enum TowerType
    {
        Fortress, // головна фортеця: її знищення одразу завершує матч
        Side      // захисна башта біля дороги
    }

    /// <summary>Частина споруди з трьома станами: ціла, пошкоджена, зруйнована.</summary>
    [Serializable]
    public class DamageStateVisual
    {
        public SpriteRenderer renderer;
        public Sprite intact;
        public Sprite damaged;
        public Sprite ruined;

        public void Show(float healthFraction)
        {
            if (renderer == null) return;
            Sprite sprite = healthFraction <= 0f ? ruined : healthFraction <= DamagedThreshold ? damaged : intact;
            if (sprite != null) renderer.sprite = sprite;
        }

        /// <summary>Нижче цієї частки HP споруда виглядає пошкодженою.</summary>
        public const float DamagedThreshold = 0.5f;
    }

    /// <summary>
    /// Башта або фортеця: автоматично стріляє в найближчу ворожу ціль у своєму радіусі.
    /// Вигляд змінюється з HP: ціла → пошкоджена (з тріщинами) → руїна.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Tower : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private TowerType type;
        [SerializeField] private LaneSide lane;
        [SerializeField] private TowerData data;
        [SerializeField] private Transform firePoint;
        [Tooltip("Частини споруди, що змінюють вигляд при пошкодженні")]
        [SerializeField] private List<DamageStateVisual> visuals = new List<DamageStateVisual>();
        [Tooltip("Кадри хмари пилу при руйнуванні (необов'язково)")]
        [SerializeField] private Sprite[] destroyEffectFrames;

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
            health.Changed += OnHealthChanged;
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
            GameEvents.RaiseTowerFired(this);
        }

        private void OnHealthChanged(Health h)
        {
            float fraction = h.Max > 0f ? h.Current / h.Max : 0f;
            foreach (DamageStateVisual visual in visuals) visual.Show(fraction);
        }

        private void OnDied(Health _)
        {
            foreach (DamageStateVisual visual in visuals) visual.Show(0f);

            if (destroyEffectFrames != null && destroyEffectFrames.Length > 0)
                SpriteSequence.Spawn(destroyEffectFrames, transform.position + Vector3.up * 0.6f, data.bodyRadius * 4.5f,
                    new Color(0.85f, 0.8f, 0.72f, 0.95f), 14f);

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
