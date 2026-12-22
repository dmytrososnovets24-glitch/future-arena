using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArcaneTowers
{
    /// <summary>
    /// Рух юніта: уздовж своєї дороги або до конкретної цілі.
    /// Якщо навпростець не пройти (річка, споруда або хтось стоїть і б'ється), обхід шукає PathFinder, а із сусідами
    /// юніт розступається — тому моделі не входять ні в споруди, ні одна в одну. Дрони літають над усім.
    /// </summary>
    public class UnitMovement : MonoBehaviour
    {
        [Tooltip("Як сильно юніти розштовхують одне одного, щоб не злипатися")]
        [SerializeField] private float separationStrength = 4f;

        private const float LookInterval = 0.2f;   // як часто юніт заново вирішує, куди йти
        private const float CrowdedPrice = 8f;     // наскільки дорожче йти крізь того, хто стоїть, ніж вільним полем
        private const float FreePrice = 1.3f;      // до цієї ціни місце вважаємо вільним: ледь зачепити сусіда можна
        private const float MuchBigger = 1.3f;     // у скільки разів ширший юніт уже не поступається дорогою
        private const float MaxPushSpeed = 2.5f;   // швидше розступатися не можна: було б видно, що модель ковзає, а не йде

        private Unit unit;
        private float radius;
        private Func<Vector2, float> priceOf;

        // Куди йдемо
        private bool straight;        // шлях вільний — ідемо просто до цілі
        private Vector2 corner;       // інакше — до найближчого повороту обхідного шляху
        private Vector2 lastPosition;
        private float lastLook, stuckTime, waitUntil;

        private Vector2 velocity;
        private int stepFrame = -10;

        /// <summary>Чи йде юніт зараз. Того, хто стоїть, інші обходять.</summary>
        public bool IsWalking => Time.frameCount - stepFrame <= 1;

        /// <summary>Швидкість ходи (нуль — юніт стоїть). За нею модель переставляє ноги.</summary>
        public Vector2 Velocity => IsWalking ? velocity : Vector2.zero;

        private bool Flies => unit.Data.layer == UnitLayer.Air;

        public void Init(Unit owner)
        {
            unit = owner;
            radius = unit.Health.Radius;
            unit.Health.Movement = this;
            priceOf = Price;
        }

        /// <summary>Один крок уздовж дороги до ворожих споруд.</summary>
        public void FollowLane()
        {
            int index = unit.Lane.FindNextWaypointIndex(transform.position, unit.Team);
            // Якщо на цій точці хтось стоїть і б'ється, прямуємо вже до наступної.
            while (index < unit.Lane.Count - 1 && Price(LanePoint(index)) > FreePrice) index++;
            StepTowards(LanePoint(index), 0.4f);
        }

        /// <summary>Точка дороги для цього юніта: кожен тримається правого боку, тому на мосту зустрічні розминаються.</summary>
        private Vector2 LanePoint(int index) =>
            unit.Lane.GetWaypoint(index, unit.Team) + new Vector2(HalfWidthOnBridge(radius) * unit.Team.ForwardSign(), 0f);

        /// <summary>Один крок до ворога. range — з якої відстані до його краю вже можна бити.</summary>
        public void Approach(Health target, float range) => StepTowards(target.Position, target.Radius + range);

        private void Update()
        {
            if (unit != null && unit.Health.IsAlive)
                ApplySeparation();
        }

        private void StepTowards(Vector2 goal, float reach)
        {
            if (Time.time < waitUntil) return; // перечікуємо тисняву
            Vector2 position = transform.position;
            bool turned = !straight && (corner - position).sqrMagnitude < 0.01f; // дійшли до повороту
            if (turned || Time.time >= lastLook + LookInterval) LookAhead(position, goal, reach);

            Vector2 next = Allowed(Vector2.MoveTowards(position, straight ? goal : corner, unit.Data.moveSpeed * Time.deltaTime));
            transform.position = next;
            velocity = Time.deltaTime > 0f ? (next - position) / Time.deltaTime : Vector2.zero;
            stepFrame = Time.frameCount;
        }

        // ---------- Куди йти ----------

        private void LookAhead(Vector2 position, Vector2 goal, float reach)
        {
            RestIfStuck(position, Time.time - lastLook);
            lastLook = Time.time;
            lastPosition = position;

            straight = IsClear(position, goal, reach);
            if (straight) return;

            List<Vector2> path = PathFinder.Find(position, goal, reach, priceOf);
            if (path.Count == 0)
            {
                straight = true; // уже майже на місці
                return;
            }
            // Шлях по сітці ламаний, тож прямуємо одразу до найдальшої його точки, яку видно навпростець.
            corner = path[path.Count - 1];
            foreach (Vector2 point in path)
            {
                if (!IsClear(position, point, 0f)) continue;
                corner = point;
                break;
            }
        }

        /// <summary>У тисняві не топчемося на місці: трохи постоїмо, а тоді спробуємо ще. На мосту стояти не можна — там чекають інші.</summary>
        private void RestIfStuck(Vector2 position, float elapsed)
        {
            bool stuck = IsWalking && !IsOnBridge(unit.Health)
                && Vector2.Distance(position, lastPosition) < unit.Data.moveSpeed * elapsed * 0.3f;
            stuckTime = stuck ? stuckTime + elapsed : 0f;
            if (stuckTime < 0.6f) return;
            stuckTime = 0f;
            waitUntil = Time.time + Random.Range(0.5f, 1.1f);
        }

        /// <summary>Чи вільна пряма від from до goal (останні reach одиниць не важливі).</summary>
        private bool IsClear(Vector2 from, Vector2 goal, float reach)
        {
            Vector2 direction = (goal - from).normalized;
            float length = Vector2.Distance(from, goal) - reach;
            float before = Price(from);
            for (float way = 0f; way < length;)
            {
                way = Mathf.Min(way + 0.4f, length);
                float price = Price(from + direction * way);
                if (price > Mathf.Max(before, FreePrice)) return false; // з тисняви вийти можна, зайти в неї — ні
                before = price;
            }
            return true;
        }

        /// <summary>Як важко пройти через точку: 1 — вільно, більше — там тісно, нескінченність — там не стати.</summary>
        private float Price(Vector2 point)
        {
            if (Allowed(point) != point) return float.PositiveInfinity;

            float price = 1f;
            if (!Flies)
                foreach (Health building in TargetRegistry.Buildings)
                    price += CrowdedPrice * Crowding(point, building);
            foreach (Health other in TargetRegistry.All)
                if (SharesSpace(other) && !IsMuchSmaller(other) && !other.Movement.IsWalking)
                    price += CrowdedPrice * Crowding(point, other);
            return price;
        }

        /// <summary>Наскільки ми, ставши в point, зайдемо в сусіда: 0 — не торкаємося, 1 — стоїмо просто в ньому.</summary>
        private float Crowding(Vector2 point, Health other) =>
            other == unit.Combat.Target ? 0f : Mathf.Max(0f, 1f - Vector2.Distance(point, other.Position) / (radius + other.Radius));

        /// <summary>Найближче до point місце, де юніт справді може стати: не в стіні, не у воді й не всередині споруди.</summary>
        private Vector2 Allowed(Vector2 point)
        {
            if (Flies) return ArenaLayout.KeepInside(point, radius);

            foreach (Health building in TargetRegistry.Buildings)
            {
                Vector2 offset = point - building.Position;
                float room = building.Radius + radius * 0.7f; // повз споруду можна протиснутися впритул
                if (offset.sqrMagnitude < room * room) point = building.Position + offset.normalized * room;
            }
            return ArenaLayout.KeepDry(ArenaLayout.KeepInside(point, radius), radius);
        }

        // ---------- Розступаємося із сусідами ----------

        /// <summary>
        /// Юніти — і свої, і чужі — не стоять один в одному, а розштовхуються. Набагато більший (Мех) іде своєю
        /// дорогою, а менші сходять з неї вбік.
        /// </summary>
        private void ApplySeparation()
        {
            Vector2 position = transform.position;
            Vector2 push = Vector2.zero;

            foreach (Health other in TargetRegistry.All)
            {
                if (!SharesSpace(other)) continue;
                Vector2 offset = position - other.Position;
                float overlap = Space(unit.Health) + Space(other) - offset.magnitude;
                if (overlap <= 0f) continue;

                float share = Yield(other, offset);
                Vector2 direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : Random.insideUnitCircle.normalized;
                if (share > 1f || other.Team != unit.Team) direction = (direction + StepAside(other, offset)).normalized;
                push += direction * (overlap * share);
            }

            if (push == Vector2.zero) return;
            Vector2 move = push * Mathf.Min(separationStrength * Time.deltaTime, 0.5f);
            transform.position = Allowed(position + Vector2.ClampMagnitude(move, MaxPushSpeed * Time.deltaTime));
        }

        /// <summary>Хто кому поступається: 2 — відходимо лише ми, 1 — обидва порівну, 0 — відійде сусід.</summary>
        private float Yield(Health other, Vector2 offset)
        {
            if (IsMuchBigger(other)) return 2f;
            if (IsMuchSmaller(other)) return 0f;

            // Біля мосту спершу дають зійти тому, хто вже на ньому.
            bool onBridge = IsOnBridge(unit.Health);
            if (onBridge != IsOnBridge(other)) return onBridge ? 0f : 2f;

            // Той, хто йде, обходить того, хто стоїть і б'ється.
            if (IsWalking != other.Movement.IsWalking) return IsWalking ? 1.7f : 0.3f;

            // Двоє своїх ідуть поруч: першим проходить той, хто попереду (а якщо нарівні — той, хто правіше).
            if (other.Team == unit.Team && IsWalking)
                return offset.y * unit.Team.ForwardSign() + offset.x * 0.01f > 0f ? 0f : 2f;
            return 1f;
        }

        /// <summary>Розминаємося вбік від того, як зближаємося, а не задкуємо. Точно лоб у лоб кожен бере праворуч.</summary>
        private Vector2 StepAside(Health other, Vector2 offset)
        {
            Vector2 way = (other.Movement.Velocity - Velocity).normalized;
            var aside = new Vector2(-way.y, way.x);
            return Vector2.Dot(offset, aside) > -0.02f ? aside : -aside;
        }

        private static bool IsOnBridge(Health body) =>
            body.Layer == UnitLayer.Ground && Mathf.Abs(body.Position.y) < ArenaLayout.RiverHalfHeight + ArenaLayout.Feet(body.Radius);

        /// <summary>Скільки місця треба юнітові тут: на мосту великі тиснуться до поруччя, щоб двоє Мехів розминулися.</summary>
        private static float Space(Health body)
        {
            if (body.Layer == UnitLayer.Air) return body.Radius;
            float fromRiver = (Mathf.Abs(body.Position.y) - ArenaLayout.RiverHalfHeight) / 1.5f; // 0 — на мосту, 1 — у полі
            return Mathf.Lerp(HalfWidthOnBridge(body.Radius), body.Radius, fromRiver);
        }

        private static float HalfWidthOnBridge(float radius) => Mathf.Min(radius, ArenaLayout.BridgeHalfWidth - ArenaLayout.Feet(radius));

        /// <summary>Чи може цей юніт заступити нам дорогу: наземні не заважають повітряним.</summary>
        private bool SharesSpace(Health other) => other.Movement != null && other.Movement != this && other.Layer == unit.Data.layer;

        private bool IsMuchBigger(Health other) => other.Radius > radius * MuchBigger;
        private bool IsMuchSmaller(Health other) => radius > other.Radius * MuchBigger;
    }
}
