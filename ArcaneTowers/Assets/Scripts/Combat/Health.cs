using System;
using UnityEngine;
using Random = UnityEngine.Random;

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
        public float Fraction => maxHp > 0f ? Current / maxHp : 0f;
        /// <summary>Скільки місця займає: у споруди-руїни — менше, ніж у цілої.</summary>
        public float Radius => IsAlive ? radius : radius * 0.7f;
        public bool IsAlive => Current > 0f;
        public Vector2 Position => transform.position;

        /// <summary>Висота «тулуба» над полем: туди летять снаряди. Задає модель юніта або споруди.</summary>
        public float AimHeight { get; set; } = 0.9f;

        /// <summary>Висота верхівки моделі: над нею висить смужка HP, над нею ж пролітають дрони.</summary>
        public float Top { get; set; }

        /// <summary>Хода юніта; у споруд — null, вони завжди стоять.</summary>
        public UnitMovement Movement { get; set; }

        /// <summary>HP більше не меншає: матч закінчено, і рахунок уже не може змінитися.</summary>
        public bool IsProtected { get; set; }

        /// <summary>Звідки прийшов останній удар: у який бік відкинути ціль.</summary>
        public Vector2 HitFrom { get; private set; }

        /// <summary>HP змінилося (шкода або лікування).</summary>
        public event Action<Health> Changed;

        /// <summary>HP впало до нуля. Викликається рівно один раз.</summary>
        public event Action<Health> Died;

        private void Awake()
        {
            Current = maxHp;
        }

        private void OnEnable() => TargetRegistry.Register(this);
        private void OnDisable() => TargetRegistry.Remove(this);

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

        /// <summary>Завдати шкоди. from — звідки прийшов удар (потрібно лише для анімації).</summary>
        public void TakeDamage(float amount, Vector2? from = null)
        {
            if (!IsAlive || IsProtected || amount <= 0f) return;

            HitFrom = from ?? Position + Random.insideUnitCircle;
            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(this);
            GameEvents.RaiseHealthDelta(this, -amount);

            if (Current <= 0f)
            {
                TargetRegistry.Unregister(this); // мертвий більше не є ціллю
                Died?.Invoke(this);
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            float before = Current;
            Current = Mathf.Min(maxHp, Current + amount);
            Changed?.Invoke(this);
            if (Current - before >= 0.5f) GameEvents.RaiseHealthDelta(this, Current - before);
        }

        /// <summary>Відстань від точки до краю цієї цілі.</summary>
        public float EdgeDistanceFrom(Vector2 point) =>
            Mathf.Max(0f, Vector2.Distance(point, Position) - radius);

        /// <summary>Точка на поверхні тіла з боку from: сюди влучають удари й снаряди.</summary>
        public Vector3 SurfacePoint(Vector2 from)
        {
            Vector2 side = from - Position;
            float depth = Mathf.Min(radius * 0.8f, side.magnitude);
            return Field.Point(Position + side.normalized * depth, AimHeight);
        }
    }
}
