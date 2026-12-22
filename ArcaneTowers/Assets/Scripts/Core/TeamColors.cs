using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Кольори команд для смужок HP, снарядів, підсвітки й інтерфейсу: блакитний — гравець, червоний — ворог.</summary>
    public static class TeamColors
    {
        public static readonly Color Player = new Color(0.25f, 0.82f, 1.00f); // #3FD0FF
        public static readonly Color Enemy = new Color(1.00f, 0.29f, 0.35f);  // #FF4A5A

        public static Color Get(Team team) => team == Team.Player ? Player : Enemy;
    }
}
