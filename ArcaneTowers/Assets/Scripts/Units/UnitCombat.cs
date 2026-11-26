using System;
using UnityEngine;

namespace ArcaneTowers
{
    public enum UnitState
    {
        Spawning,  // щойно з'явився, коротка пауза
        Walking,   // іде своєю дорогою, ворогів поруч немає
        Chasing,   // бачить ціль і йде до неї
        Attacking  // ціль у радіусі атаки
    }

    /// <summary>
    /// Поведінка юніта в бою (розділ 7 завдання):
    /// 1) шукає найближчу допустиму ворожу ціль у радіусі виявлення;
    /// 2) якщо ціль у радіусі атаки — атакує;
    /// 3) інакше йде до цілі;
    /// 4) після знищення цілі шукає наступну;
    /// 5) якщо ворогів поруч немає — іде своєю дорогою до ворожої башти, потім до фортеці.
    /// </summary>
    public class UnitCombat : MonoBehaviour
    {
        [SerializeField] private float spawnDelay = 0.5f;

        private Unit unit;
        private float spawnTimer;
        private float cooldown;

        public UnitState State { get; private set; }
        public Health Target { get; private set; }

        /// <summary>Юніт завдав удару або випустив снаряд (для анімації та звуку).</summary>
        public event Action<Unit, Health> Attacked;

        public void Init(Unit owner)
        {
            unit = owner;
            State = UnitState.Spawning;
            spawnTimer = spawnDelay;
            cooldown = 0f;
        }

        private void Update()
        {
            if (unit == null || !unit.Health.IsAlive) return;

            if (State == UnitState.Spawning)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer > 0f) return;
                State = UnitState.Walking;
            }

            cooldown -= Time.deltaTime;

            // Кроки 1 і 4: якщо поточна ціль недійсна — шукаємо нову.
            if (!IsTargetValid(Target))
                Target = FindTarget();

            // Крок 5: ворогів поруч немає — ідемо дорогою.
            if (Target == null)
            {
                State = UnitState.Walking;
                unit.Movement.FollowLane();
                return;
            }

            float distance = Target.EdgeDistanceFrom(transform.position);
            if (distance <= unit.Data.attackRange)
            {
                // Крок 2: атакуємо.
                State = UnitState.Attacking;
                if (cooldown <= 0f)
                {
                    Attack(Target);
                    cooldown = unit.Data.attackInterval;
                }
            }
            else
            {
                // Крок 3: підходимо до цілі.
                State = UnitState.Chasing;
                unit.Movement.MoveTowards(Target.Position);
            }
        }

        /// <summary>Найближча допустима ворожа ціль у радіусі виявлення.</summary>
        private Health FindTarget() =>
            TargetRegistry.FindClosest(
                transform.position, unit.Team.Opponent(), unit.Data.targets, unit.Data.detectRange);

        /// <summary>Ціль жива і ще в радіусі виявлення — продовжуємо її атакувати.</summary>
        private bool IsTargetValid(Health target) =>
            target != null
            && target.IsAlive
            && target.EdgeDistanceFrom(transform.position) <= unit.Data.detectRange;

        private void Attack(Health target)
        {
            if (unit.Data.IsRanged)
            {
                // Снаряд вилітає з середини тіла (точка опори юніта — біля ніг).
                Vector3 origin = unit.Body != null ? unit.Body.bounds.center : transform.position;
                Projectile projectile = Instantiate(unit.Data.projectilePrefab, origin, Quaternion.identity);
                projectile.Launch(target, unit.Data.damage, unit.Data.projectileSpeed);
            }
            else
            {
                target.TakeDamage(unit.Data.damage);
            }

            Attacked?.Invoke(unit, target);
            GameEvents.RaiseUnitAttacked(unit, target, unit.Data.IsRanged);
        }
    }
}
