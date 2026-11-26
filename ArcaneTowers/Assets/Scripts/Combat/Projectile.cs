using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Снаряд (стріла, магічний заряд башти). Летить до цілі і завдає шкоди при влучанні.
    /// Якщо ціль загинула в польоті — долітає до її останньої позиції і зникає.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private Health target;
        private Vector2 lastTargetPosition;
        private float damage;
        private float speed;

        public void Launch(Health newTarget, float newDamage, float newSpeed)
        {
            target = newTarget;
            damage = newDamage;
            speed = newSpeed;
            lastTargetPosition = target != null ? AimPoint(target) : (Vector2)transform.position;
        }

        /// <summary>
        /// Куди цілитися: точка опори юнітів — біля ніг, тож цілимося трохи вище, в тулуб
        /// (у повітряних — ще вище, у споруд — у середину стіни).
        /// </summary>
        public static Vector2 AimPoint(Health target)
        {
            float height = target.Layer == UnitLayer.Building ? 0.9f
                : target.Layer == UnitLayer.Air ? Unit.HoverHeight + 0.6f
                : 0.6f;
            return target.Position + Vector2.up * height;
        }

        private void Update()
        {
            if (target != null && target.IsAlive)
                lastTargetPosition = AimPoint(target);

            Vector2 position = transform.position;
            Vector2 next = Vector2.MoveTowards(position, lastTargetPosition, speed * Time.deltaTime);
            transform.position = next;

            // Повертаємо снаряд у напрямку польоту.
            Vector2 direction = lastTargetPosition - position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if ((next - lastTargetPosition).sqrMagnitude < 0.01f)
            {
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(damage);
                    GameEvents.RaiseProjectileHit(lastTargetPosition);
                }

                Destroy(gameObject);
            }
        }
    }
}
