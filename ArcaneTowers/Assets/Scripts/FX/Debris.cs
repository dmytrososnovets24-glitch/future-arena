using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Уламок: летить, крутиться, відскакує від підлоги й споруд, лежить і зрештою провалюється крізь підлогу.
    /// Якщо впав у енергетичну річку — спалахує й тоне.
    /// Проста власна фізика (швидкість + тяжіння), щоб не заводити для уламків справжні тіла.
    /// </summary>
    public class Debris : MonoBehaviour
    {
        private const float Gravity = 17f;
        private const float RiverLevel = -0.24f; // річка тече трохи нижче за підлогу
        private static readonly Color RiverColor = new Color(0.62f, 0.55f, 1f);

        private Vector3 velocity;
        private Vector3 spin;
        private float life;
        private float size;
        private float smokeTimer;
        private bool smoking;

        public static Debris Throw(Transform piece, Vector3 velocity, Vector3 spin, float life)
        {
            piece.SetParent(null, true);
            var debris = piece.gameObject.AddComponent<Debris>();
            debris.velocity = velocity;
            debris.spin = spin;
            debris.life = life;
            debris.smoking = Random.value < 0.4f;
            var r = piece.GetComponent<Renderer>();
            Vector3 extents = r != null ? r.bounds.extents : Vector3.one * 0.1f;
            debris.size = Mathf.Min(extents.x, Mathf.Min(extents.y, extents.z));
            return debris;
        }

        /// <summary>
        /// Модель розлітається: кожна сітка стає окремим уламком. push — куди штовхнуло вибухом,
        /// force — швидкість, life — скільки секунд уламки лежать на полі.
        /// </summary>
        public static void Shatter(IEnumerable<Renderer> renderers, Vector3 center, Vector2 push, float force, float life = 2.4f)
        {
            // Спершу список: деталі, що вже летять самі (відірваний гвинт дрона), не чіпаємо. Перевіряти це в циклі нижче
            // не можна: щойно корпус став би уламком, усе прикріплене до нього полетіло б разом з ним, одним шматком.
            var pieces = new List<Renderer>();
            float largest = 0.01f;
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.gameObject.activeInHierarchy || r.GetComponentInParent<Debris>() != null) continue;
                pieces.Add(r);
                largest = Mathf.Max(largest, r.bounds.extents.magnitude);
            }

            foreach (Renderer r in pieces)
            {
                r.SetPropertyBlock(null);
                float speed = force * Mathf.Lerp(1.15f, 0.5f, r.bounds.extents.magnitude / largest); // важкий корпус падає поруч, дрібні деталі летять далі
                // Від центра вибуху назовні: деталь, що стояла точно над ним, летить убік навмання.
                Vector2 outward = r.bounds.center - center;
                outward = outward.magnitude > 0.35f ? outward.normalized : Random.insideUnitCircle.normalized;
                Vector3 direction = ((Vector3)outward + Field.Up * Random.Range(0.8f, 1.7f) + Random.insideUnitSphere * 0.45f).normalized;
                Vector3 velocity = direction * (speed * Random.Range(0.7f, 1.25f)) + new Vector3(push.x, push.y, 0f) * (speed * 0.45f);
                Throw(r.transform, velocity, Random.insideUnitSphere * (force * 130f), life + Random.Range(-0.4f, 0.6f));
            }
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            life -= dt;
            if (life <= 0f)
            {
                // Не зникає раптово, а тоне в підлозі.
                transform.position -= Field.Up * (dt * 0.7f);
                if (life < -1.2f) Remove();
                return;
            }

            velocity -= Field.Up * (Gravity * dt);
            transform.position += velocity * dt;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            LeaveSmoke(dt);
            BounceOffBuildings();

            float height = Field.Height(transform.position);
            if (ArenaLayout.IsRiver(transform.position))
            {
                if (height > RiverLevel) return; // ще летить
                Fx.Impact(transform.position, Field.Up, RiverColor, 0.7f);
                life = 0f; // далі тоне
            }
            else if (height < size && Vector3.Dot(velocity, Field.Up) < 0f)
            {
                transform.position += Field.Up * (size - height);
                float fall = -Vector3.Dot(velocity, Field.Up);
                Vector3 slide = velocity + Field.Up * fall;
                velocity = slide * 0.55f + Field.Up * (fall > 1.2f ? fall * 0.34f : 0f);
                spin *= 0.45f;
                if (fall > 3f) Fx.Dust(transform.position, 0.35f);
                if (fall < 1.2f && slide.magnitude < 0.4f) spin = velocity = Vector3.zero;
            }
        }

        /// <summary>Уламок не влітає в башту чи фортецю, а відскакує від стіни.</summary>
        private void BounceOffBuildings()
        {
            Health building = TargetRegistry.BuildingAt(transform.position, size);
            if (building == null) return;
            Vector3 wall = ((Vector2)transform.position - building.Position).normalized;
            float speed = Vector3.Dot(velocity, wall);
            if (speed < 0f) velocity -= wall * (speed * 1.4f);
        }

        private void LeaveSmoke(float dt)
        {
            if (!smoking || velocity.sqrMagnitude < 1f) return;
            smokeTimer -= dt;
            if (smokeTimer > 0f) return;
            smokeTimer = 0.05f;
            Fx.Trail(transform.position, 0.22f);
        }

        private void Remove()
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
