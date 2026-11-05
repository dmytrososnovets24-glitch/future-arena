using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Арена: знає про дві дороги й допомагає визначати половини поля.</summary>
    public class Arena : MonoBehaviour
    {
        public static Arena Instance { get; private set; }

        [SerializeField] private Lane leftLane;
        [SerializeField] private Lane rightLane;

        private void Awake()
        {
            Instance = this;
        }

        public Lane GetLane(LaneSide side) => side == LaneSide.Left ? leftLane : rightLane;

        /// <summary>Дорога, ближча до точки (ліва для x &lt; 0, права для x ≥ 0).</summary>
        public Lane ClosestLane(Vector2 point) => point.x < 0f ? leftLane : rightLane;

        /// <summary>Чи лежить точка на своїй половині поля команди (не в річці).</summary>
        public static bool IsOnTeamHalf(Vector2 point, Team team) =>
            team == Team.Player
                ? point.y < -ArenaLayout.RiverHalfHeight
                : point.y > ArenaLayout.RiverHalfHeight;
    }
}
