using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Енергетичний заряд. Летить до цілі й завдає шкоди при влучанні. Якщо ціль загинула в польоті —
    /// долітає туди, де вона була, і зникає.
    /// Швидкість рахується по полю (як усі відстані в грі); висота змінюється плавно від дула до цілі.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private Color color = Color.cyan;
        [Tooltip("Товщина заряду; від неї ж залежить розмір спалаху при влучанні")]
        [SerializeField] private float size = 0.5f;
        [Tooltip("Світний промінь: сітка довжиною 1 уздовж Z")]
        [SerializeField] private Transform streak;
        [SerializeField] private float streakLength = 1.6f;

        private Health target;
        private Vector2 origin;
        private Vector3 aim;
        private float damage;
        private float speed;
        private float flown;

        public void Launch(Health newTarget, float newDamage, float newSpeed)
        {
            target = newTarget;
            damage = newDamage;
            speed = newSpeed;
            origin = transform.position;
            aim = target.SurfacePoint(origin);
            Show();
        }

        private void Update()
        {
            if (target != null && target.IsAlive) aim = target.SurfacePoint(origin);

            Vector3 position = transform.position;
            float left = Vector2.Distance(position, aim), step = speed * Time.deltaTime;
            flown += step;
            if (left > step)
            {
                transform.position = Vector3.Lerp(position, aim, step / left);
                Show();
                return;
            }

            Vector3 back = (position - aim).normalized;
            Fx.Impact(aim, back, color, size * 1.7f);
            if (target != null && target.IsAlive)
            {
                target.TakeDamage(damage, origin);
                GameEvents.RaiseProjectileHit(aim);
            }
            Destroy(gameObject);
        }

        /// <summary>Промінь дивиться в напрямку польоту; хвіст виростає, поки заряд вилітає з дула.</summary>
        private void Show()
        {
            Vector3 direction = aim - transform.position;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction, Field.Up);
            float length = Mathf.Clamp(flown, 0.35f, streakLength);
            streak.localScale = new Vector3(size, size, length);
            streak.localPosition = Vector3.back * (length * 0.75f);
        }
    }
}
