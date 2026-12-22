using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public enum LaneSide
    {
        Left,
        Right
    }

    /// <summary>
    /// Дорога: ланцюжок waypoint-ів від фортеці гравця (низ) до фортеці ворога (верх).
    /// Юніти гравця проходять точки по порядку, юніти ворога — у зворотному порядку.
    /// </summary>
    public class Lane : MonoBehaviour
    {
        [SerializeField] private LaneSide side;
        [Tooltip("Точки маршруту, впорядковані знизу (база гравця) вгору (база ворога)")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();

        public LaneSide Side => side;
        public int Count => waypoints.Count;

        /// <summary>Точка маршруту з номером index у порядку руху команди team.</summary>
        public Vector2 GetWaypoint(int index, Team team)
        {
            int i = team == Team.Player ? index : waypoints.Count - 1 - index;
            return waypoints[i].position;
        }

        /// <summary>
        /// Номер першої точки, яка лежить попереду позиції (за напрямком наступу команди). Рахується щоразу заново,
        /// тому після бою осторонь дороги юніт не повертається до вже пройдених точок.
        /// Нульова точка — біля власної фортеці: вона потрібна лише супернику, тому шукаємо з наступної.
        /// </summary>
        public int FindNextWaypointIndex(Vector2 position, Team team)
        {
            float forward = team.ForwardSign();
            for (int i = 1; i < waypoints.Count; i++)
            {
                Vector2 point = GetWaypoint(i, team);
                if ((point.y - position.y) * forward > 0.2f)
                    return i;
            }
            return waypoints.Count - 1;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = side == LaneSide.Left ? Color.cyan : Color.yellow;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);
                if (i > 0 && waypoints[i - 1] != null)
                    Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}
