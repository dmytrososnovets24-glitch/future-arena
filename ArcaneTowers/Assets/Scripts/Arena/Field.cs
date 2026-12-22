using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Зв'язок правил гри з 3D-виглядом. Уся логіка (дороги, відстані, цілі) рахується на площині: x — упоперек поля,
    /// y — від бази гравця до бази ворога. Моделі стоять на цій площині, а «вгору» для них — це −Z, до камери.
    /// </summary>
    public static class Field
    {
        public static readonly Vector3 Up = Vector3.back;

        /// <summary>Точка простору над точкою поля на висоті height.</summary>
        public static Vector3 Point(Vector2 position, float height = 0f) => new Vector3(position.x, position.y, -height);

        public static float Height(Vector3 point) => -point.z;

        /// <summary>Поворот моделі, що стоїть на полі й дивиться у напрямку direction.</summary>
        public static Quaternion Facing(Vector2 direction) =>
            Quaternion.LookRotation(new Vector3(direction.x, direction.y, 0f), Up);

        /// <summary>Кут напрямку: 0 — уздовж +Y, 90 — уздовж +X.</summary>
        public static float Yaw(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        public static Vector2 Direction(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
    }
}
