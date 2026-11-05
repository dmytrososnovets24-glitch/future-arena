using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Здоров'я юніта або споруди. Спільний компонент для всього, що можна атакувати.
    /// Сам реєструється в TargetRegistry, щоб його могли знайти вороги.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private UnitLayer layer;
        [SerializeField] private float maxHp = 100f;
        [Tooltip("Радіус тіла: відстань атаки рахується до краю цілі, а не до центру")]
        [SerializeField] private float radius = 0.4f;

        public Team Team => team;
        public UnitLayer Layer => layer;
        public float Max => maxHp;
        public float Current { get; private set; }
        public float Radius => radius;
        public bool IsAlive => Current > 0f;
        public Vector2 Position => transform.position;

        /// <summary>HP змінилося (шкода або лікування).</summary>
        public event Action<Health> Changed;

        /// <summary>HP впало до нуля. Викликається рівно один раз.</summary>
        public event Action<Health> Died;

        private void Awake()
        {
            Current = maxHp;
        }

        private void OnEnable() => TargetRegistry.Register(this);
        private void OnDisable() => TargetRegistry.Unregister(this);

        /// <summary>Налаштування з коду (для юнітів і башт, які беруть параметри з ScriptableObject).</summary>
        public void Setup(Team newTeam, UnitLayer newLayer, float newMaxHp, float newRadius)
        {
            team = newTeam;
            layer = newLayer;
            maxHp = newMaxHp;
            radius = newRadius;
            Current = maxHp;
            Changed?.Invoke(this);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(this);

            if (Current <= 0f)
            {
                TargetRegistry.Unregister(this); // мертвий більше не є ціллю
                Died?.Invoke(this);
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            Current = Mathf.Min(maxHp, Current + amount);
            Changed?.Invoke(this);
        }

        /// <summary>Відстань від точки до краю цієї цілі.</summary>
        public float EdgeDistanceFrom(Vector2 point) =>
            Mathf.Max(0f, Vector2.Distance(point, Position) - radius);
    }
}
