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

        public static IReadOnlyList<Health> All => all;

        public static void Register(Health health)
        {
            if (health != null && health.IsAlive && !all.Contains(health))
                all.Add(health);
        }

        public static void Unregister(Health health) => all.Remove(health);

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();
    }
}
