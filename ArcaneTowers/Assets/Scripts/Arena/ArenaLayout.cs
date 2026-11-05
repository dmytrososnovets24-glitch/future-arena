namespace ArcaneTowers
{
    /// <summary>
    /// Розміри й ключові координати арени (у світових одиницях).
    /// Центр арени — (0, 0); гравець знизу (y &lt; 0), ворог зверху (y &gt; 0).
    /// </summary>
    public static class ArenaLayout
    {
        public const float Width = 18f;
        public const float Height = 32f;

        /// <summary>Половина ширини річки: вода займає смугу |y| &lt; RiverHalfHeight.</summary>
        public const float RiverHalfHeight = 1f;

        /// <summary>X-координата лівої (-) і правої (+) доріг; мости стоять на цих самих X.</summary>
        public const float LaneX = 5f;

        public const float BridgeHalfWidth = 1.2f;

        public const float SideTowerY = 9.5f;
        public const float FortressY = 13f;

        /// <summary>X-координати мостів.</summary>
        public static readonly float[] BridgeXs = { -LaneX, LaneX };

        /// <summary>Чи лежить точка в межах арени.</summary>
        public static bool Contains(UnityEngine.Vector2 point) =>
            UnityEngine.Mathf.Abs(point.x) <= Width * 0.5f && UnityEngine.Mathf.Abs(point.y) <= Height * 0.5f;
    }
}
