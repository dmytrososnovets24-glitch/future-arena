using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Кольори команд: зелений — гравець (ельфи), червоний — ворог.</summary>
    public static class TeamColors
    {
        public static readonly Color Player = new Color(0.36f, 0.86f, 0.36f);
        public static readonly Color Enemy = new Color(1.00f, 0.36f, 0.32f);

        public static Color Get(Team team) => team == Team.Player ? Player : Enemy;

        /// <summary>Змішує базовий колір юніта з кольором команди (для тимчасової графіки).</summary>
        public static Color Tint(Color baseColor, Team team) =>
            Color.Lerp(baseColor, Get(team), 0.55f);
    }
}
