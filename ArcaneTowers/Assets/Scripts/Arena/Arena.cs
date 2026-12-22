using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Арена: знає про дві дороги, половини поля й вільні місця на ньому.</summary>
    public class Arena : MonoBehaviour
    {
        public static Arena Instance { get; private set; }

        [SerializeField] private Lane leftLane;
        [SerializeField] private Lane rightLane;

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>Дорога, ближча до точки (ліва для x &lt; 0, права для x ≥ 0).</summary>
        public Lane ClosestLane(Vector2 point) => point.x < 0f ? leftLane : rightLane;

        /// <summary>Чи лежить точка на своїй половині поля команди (не в річці).</summary>
        public static bool IsOnTeamHalf(Vector2 point, Team team) =>
            team == Team.Player
                ? point.y < -ArenaLayout.RiverHalfHeight
                : point.y > ArenaLayout.RiverHalfHeight;

        /// <summary>Найближче до point місце, де поміститься юніт радіуса radius: не в стіні, не у воді й не всередині споруди.</summary>
        public static Vector2 FreeSpot(Vector2 point, float radius)
        {
            point = ArenaLayout.KeepDry(ArenaLayout.KeepInside(point, radius), radius);
            foreach (Health building in TargetRegistry.Buildings)
            {
                float room = building.Radius + radius;
                if (Vector2.Distance(point, building.Position) >= room) continue;

                // Обходимо коло довкола споруди й беремо найближчу точку, яка лежить на полі.
                Vector2 wanted = point;
                float nearest = float.MaxValue;
                for (float angle = 0f; angle < 360f; angle += 5f)
                {
                    Vector2 spot = building.Position + Field.Direction(angle) * room;
                    float distance = (spot - wanted).sqrMagnitude;
                    if (distance >= nearest || ArenaLayout.KeepInside(spot, radius) != spot) continue;
                    nearest = distance;
                    point = spot;
                }
            }
            return point;
        }
    }
}
