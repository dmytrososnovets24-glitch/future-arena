using UnityEngine;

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

        /// <summary>Половина ширини мосту: саме стільки треба, щоб на ньому розминулися двоє Мехів.</summary>
        public const float BridgeHalfWidth = 2f;

        public const float SideTowerY = 9.5f;
        public const float FortressY = 13f;

        /// <summary>X-координати мостів.</summary>
        public static readonly float[] BridgeXs = { -LaneX, LaneX };

        public static float NearestBridgeX(float x) => x < 0f ? -LaneX : LaneX;

        /// <summary>Берег: -1 — нижній (гравця), +1 — верхній (ворога), 0 — у смузі річки (на мосту).</summary>
        public static int Bank(float y) => y <= -RiverHalfHeight ? -1 : y >= RiverHalfHeight ? 1 : 0;

        /// <summary>Чи лежить точка над енергетичною річкою: у її смузі, але не на мосту.</summary>
        public static bool IsRiver(Vector2 point) =>
            Bank(point.y) == 0 && Mathf.Abs(point.x - NearestBridgeX(point.x)) > BridgeHalfWidth;

        /// <summary>Чи лежить точка в межах арени.</summary>
        public static bool Contains(Vector2 point) =>
            Mathf.Abs(point.x) <= Width * 0.5f && Mathf.Abs(point.y) <= Height * 0.5f;

        /// <summary>Наскільки ступні юніта виступають за його центр: стільки він не доходить до краю берега чи моста.</summary>
        public static float Feet(float radius) => radius * 0.5f;

        /// <summary>Найближче до point місце, де тіло радіуса radius не торкається стін арени.</summary>
        public static Vector2 KeepInside(Vector2 point, float radius)
        {
            float x = Width * 0.5f - radius, y = Height * 0.5f - radius;
            return new Vector2(Mathf.Clamp(point.x, -x, x), Mathf.Clamp(point.y, -y, y));
        }

        /// <summary>Найближче до point сухе місце: у смузі річки стояти можна лише на мосту.</summary>
        public static Vector2 KeepDry(Vector2 point, float radius)
        {
            float bridgeX = NearestBridgeX(point.x);
            float intoWater = RiverHalfHeight + Feet(radius) - Mathf.Abs(point.y);
            float offBridge = Mathf.Abs(point.x - bridgeX) - (BridgeHalfWidth - Feet(radius));
            if (intoWater <= 0f || offBridge <= 0f) return point; // на березі або на мосту

            if (offBridge < intoWater) point.x -= Mathf.Sign(point.x - bridgeX) * offBridge; // з моста не падаємо
            else point.y += Mathf.Sign(point.y) * intoWater;                                 // з берега не заходимо у воду
            return point;
        }

        /// <summary>
        /// Чи перетнув ворог центральний кордон (лінію y = 0 посеред енергорову) у бік захисника defenderTeam:
        /// для синіх (Player, y &lt; 0) — ворог перетнув середину поля на нижню половину (y &lt;= 0);
        /// для червоних (Enemy, y &gt; 0) — ворог перетнув середину поля на верхню половину (y &gt;= 0).
        /// </summary>
        public static bool HasCrossedBorder(Vector2 intruderPosition, Team defenderTeam) =>
            defenderTeam == Team.Enemy
                ? intruderPosition.y >= 0f
                : intruderPosition.y <= 0f;
    }
}
