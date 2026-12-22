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
    /// 2) якщо ціль у радіусі атаки — атакує: замах (attackWindup), потім удар або постріл;
    /// 3) інакше йде до цілі;
    /// 4) після знищення цілі шукає наступну;
    /// 5) якщо ворогів поруч немає — іде своєю дорогою до ворожої башти, потім до фортеці.
    /// </summary>
    public class UnitCombat : MonoBehaviour
    {
        [SerializeField] private float spawnDelay = 0.5f;

        private Unit unit;
        private float spawnTimer;
        private float cooldown;    // скільки лишилося до наступного удару
        private float windup = -1f; // скільки лишилося замахуватися (менше нуля — замаху немає)

        public UnitState State { get; private set; }
        public Health Target { get; private set; }

        /// <summary>Юніт завдав удару або випустив снаряд (для звуку).</summary>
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
            {
                Target = FindTarget();
                if (windup >= 0f) // ціль зникла під час замаху — починаємо новий удар
                {
                    windup = -1f;
                    cooldown = 0f;
                }
            }

            // Крок 5: ворогів поруч немає — ідемо дорогою.
            if (Target == null)
            {
                State = UnitState.Walking;
                unit.Movement.FollowLane();
                return;
            }

            // Замах уже почався: стоїмо й доводимо удар до кінця.
            if (windup >= 0f)
            {
                windup -= Time.deltaTime;
                if (windup < 0f) Attack(Target);
                return;
            }

            float distance = Target.EdgeDistanceFrom(transform.position);
            if (distance <= unit.Data.attackRange)
            {
                // Крок 2: атакуємо. Інтервал між ударами не змінюється — замах входить у нього.
                State = UnitState.Attacking;
                if (cooldown <= 0f)
                {
                    cooldown = unit.Data.attackInterval;
                    windup = unit.Data.attackWindup;
                    unit.View.BeginAttack(Target.SurfacePoint(transform.position), windup);
                }
            }
            else
            {
                // Крок 3: підходимо до цілі.
                State = UnitState.Chasing;
                unit.Movement.Approach(Target, unit.Data.attackRange);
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
            float damage = Mathf.Round(unit.Data.damage * unit.StatMultiplier);
            unit.View.Strike(target.SurfacePoint(transform.position));

            if (unit.Data.IsRanged)
            {
                // Снаряд вилітає з дула зброї в руках моделі.
                Projectile projectile = Instantiate(unit.Data.ProjectileFor(unit.Team), unit.View.ShotOrigin, Quaternion.identity);
                projectile.Launch(target, damage, unit.Data.projectileSpeed);
            }
            else
            {
                target.TakeDamage(damage, transform.position);
            }

            Attacked?.Invoke(unit, target);
            GameEvents.RaiseUnitAttacked(unit, target, unit.Data.IsRanged);
        }
    }
}
