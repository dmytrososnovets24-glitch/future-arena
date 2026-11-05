using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Допоміжні запити ШІ до стану поля.</summary>
    public static class AIQueries
    {
        /// <summary>
        /// Шукає юніта команди team, навколо якого в радіусі radius найбільше юнітів цієї ж команди
        /// (що відповідають filter). Повертає кількість юнітів у найкращій групі.
        /// </summary>
        public static int FindBestCluster(Team team, float radius, Func<Health, bool> filter, out Vector2 center)
        {
            center = Vector2.zero;
            int bestCount = 0;

            foreach (Health candidate in TargetRegistry.All)
            {
                if (!IsUnitOf(candidate, team, filter)) continue;

                int count = 0;
                foreach (Health other in TargetRegistry.All)
                {
                    if (!IsUnitOf(other, team, filter)) continue;
                    if (Vector2.Distance(candidate.Position, other.Position) <= radius) count++;
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    center = candidate.Position;
                }
            }

            return bestCount;
        }

        private static bool IsUnitOf(Health health, Team team, Func<Health, bool> filter) =>
            health != null
            && health.IsAlive
            && health.Team == team
            && health.Layer != UnitLayer.Building
            && (filter == null || filter(health));
    }
}
