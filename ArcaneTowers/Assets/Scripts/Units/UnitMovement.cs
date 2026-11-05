using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Рух юніта: уздовж своєї дороги або до конкретної цілі.
    /// Наземні юніти переходять річку лише мостами, повітряні летять навпростець.
    /// </summary>
    public class UnitMovement : MonoBehaviour
    {
        [Tooltip("Як сильно союзники розштовхують одне одного, щоб не злипатися")]
        [SerializeField] private float separationStrength = 2f;

        private Unit unit;
        private int waypointIndex;

        public void Init(Unit owner)
        {
            unit = owner;
            waypointIndex = unit.Lane.FindNextWaypointIndex(transform.position, unit.Team);
        }

        /// <summary>Один крок уздовж дороги до ворожих споруд.</summary>
        public void FollowLane()
        {
            Lane lane = unit.Lane;
            if (waypointIndex >= lane.Count) return; // дійшли до кінця дороги

            Vector2 waypoint = lane.GetWaypoint(waypointIndex, unit.Team);
            if (StepTowards(waypoint))
                waypointIndex++;
        }

        /// <summary>Один крок до точки (наприклад, до ворога) з урахуванням мостів.</summary>
        public void MoveTowards(Vector2 destination)
        {
            StepTowards(ResolveRiverCrossing(destination));
        }

        private void Update()
        {
            if (unit != null && unit.Health.IsAlive)
                ApplySeparation();
        }

        /// <summary>Рухає юніта до точки. Повертає true, коли точку досягнуто.</summary>
        private bool StepTowards(Vector2 destination)
        {
            Vector2 position = transform.position;
            Vector2 next = Vector2.MoveTowards(position, destination, unit.Data.moveSpeed * Time.deltaTime);
            transform.position = next;

            float dx = destination.x - position.x;
            if (Mathf.Abs(dx) > 0.01f)
                unit.Body.flipX = dx < 0f;

            return (next - destination).sqrMagnitude < 0.0025f;
        }

        /// <summary>
        /// Наземні юніти не ходять по воді. Якщо точка призначення на іншому березі —
        /// юніт іде до найближчого мосту, переходить його прямо і лише потім рушає до цілі.
        /// </summary>
        private Vector2 ResolveRiverCrossing(Vector2 destination)
        {
            if (unit.Data.layer == UnitLayer.Air) return destination;

            Vector2 position = transform.position;
            int positionBank = Bank(position.y);
            int destinationBank = Bank(destination.y);
            float bankOffset = ArenaLayout.RiverHalfHeight + 0.3f;

            // Ціль теж на мосту (бій на мосту) або обидва на одному березі — ідемо напряму.
            if (destinationBank == 0 || positionBank == destinationBank)
                return destination;

            // Юніт стоїть на мосту: сходимо з нього прямо на берег цілі.
            if (positionBank == 0)
                return new Vector2(NearestBridgeX(position.x), destinationBank * bankOffset);

            // Різні береги: вибираємо міст із найкоротшим шляхом «юніт → міст → ціль».
            float bridgeX = ArenaLayout.BridgeXs[0];
            float bestCost = float.MaxValue;
            foreach (float x in ArenaLayout.BridgeXs)
            {
                float cost = Mathf.Abs(position.x - x) + Mathf.Abs(destination.x - x);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bridgeX = x;
                }
            }

            bool alignedWithBridge = Mathf.Abs(position.x - bridgeX) < 0.3f;
            return alignedWithBridge
                ? new Vector2(bridgeX, destinationBank * bankOffset) // заходимо на міст
                : new Vector2(bridgeX, positionBank * bankOffset);   // підходимо до мосту
        }

        /// <summary>Берег: -1 — південний (гравця), +1 — північний (ворога), 0 — у смузі річки (на мосту).</summary>
        private static int Bank(float y)
        {
            if (y <= -ArenaLayout.RiverHalfHeight) return -1;
            if (y >= ArenaLayout.RiverHalfHeight) return 1;
            return 0;
        }

        private static float NearestBridgeX(float x)
        {
            float best = ArenaLayout.BridgeXs[0];
            foreach (float bridgeX in ArenaLayout.BridgeXs)
                if (Mathf.Abs(x - bridgeX) < Mathf.Abs(x - best))
                    best = bridgeX;
            return best;
        }

        /// <summary>Легке відштовхування від союзників того ж шару, щоб юніти не стояли в одній точці.</summary>
        private void ApplySeparation()
        {
            Vector2 position = transform.position;
            Vector2 push = Vector2.zero;

            foreach (Health other in TargetRegistry.All)
            {
                if (other == null || other == unit.Health) continue;
                if (other.Team != unit.Team || other.Layer != unit.Data.layer) continue;

                Vector2 offset = position - other.Position;
                float minDistance = unit.Health.Radius + other.Radius;
                float distance = offset.magnitude;
                if (distance >= minDistance) continue;

                Vector2 direction = distance > 0.001f ? offset / distance : Random.insideUnitCircle.normalized;
                push += direction * (minDistance - distance);
            }

            if (push != Vector2.zero)
                transform.position = position + push * (separationStrength * Time.deltaTime);
        }
    }
}
