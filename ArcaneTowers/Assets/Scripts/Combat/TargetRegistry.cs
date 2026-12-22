using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Список усіх живих цілей на полі. Замість повільного FindObjectsOfType кожного кадру
    /// юніти й башти шукають ворогів тут.
    /// </summary>
    public static class TargetRegistry
    {
        private static readonly List<Health> all = new List<Health>();
        private static readonly List<Health> buildings = new List<Health>();

        /// <summary>Живі цілі. (Саме List, а не інтерфейс: перебір через інтерфейс щоразу лишає по собі сміття в пам'яті.)</summary>
        public static List<Health> All => all;

        /// <summary>Усі споруди, навіть зруйновані: руїни теж треба обходити.</summary>
        public static List<Health> Buildings => buildings;

        public static void Register(Health health)
        {
            if (health == null || !health.IsAlive || all.Contains(health)) return;
            all.Add(health);
            if (health.Layer == UnitLayer.Building) buildings.Add(health);
        }

        /// <summary>Загинув: більше не ціль.</summary>
        public static void Unregister(Health health) => all.Remove(health);

        /// <summary>Зник зі сцени зовсім.</summary>
        public static void Remove(Health health)
        {
            all.Remove(health);
            buildings.Remove(health);
        }

        /// <summary>
        /// Найближча жива ціль команди targetTeam, яку дозволяє маска,
        /// не далі ніж maxDistance до її краю. Повертає null, якщо такої немає.
        /// </summary>
        public static Health FindClosest(Vector2 from, Team targetTeam, TargetMask mask, float maxDistance)
        {
            Health best = null;
            float bestDistance = float.MaxValue;

            foreach (Health candidate in all)
            {
                if (candidate == null || !candidate.IsAlive) continue;
                if (candidate.Team != targetTeam) continue;
                if (!mask.Allows(candidate.Layer)) continue;

                float distance = candidate.EdgeDistanceFrom(from);
                if (distance <= maxDistance && distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Споруда, стін якої торкається предмет розміром size у точці point. null — поруч немає жодної.</summary>
        public static Health BuildingAt(Vector2 point, float size)
        {
            foreach (Health candidate in all)
                if (candidate != null && candidate.Layer == UnitLayer.Building && candidate.EdgeDistanceFrom(point) < size)
                    return candidate;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            buildings.Clear();
        }
    }
}
