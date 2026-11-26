using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Характеристики типу юніта (Воїн, Лучник, Голем, Дрон).
    /// Щоб змінити параметр юніта — відкрийте ассет у Assets/Data/Units і змініть значення.
    /// </summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Unit Data", fileName = "UnitData")]
    public class UnitData : ScriptableObject
    {
        [Header("Опис")]
        public string displayName = "Unit";

        [Header("Здоров'я")]
        public float maxHp = 500f;
        [Tooltip("Радіус тіла")]
        public float bodyRadius = 0.4f;

        [Header("Атака")]
        public float damage = 50f;
        [Tooltip("Секунд між ударами")]
        public float attackInterval = 1f;
        [Tooltip("Дистанція атаки до краю цілі")]
        public float attackRange = 0.9f;
        [Tooltip("Радіус, у якому юніт помічає ворогів")]
        public float detectRange = 5.5f;

        [Header("Рух")]
        public float moveSpeed = 1.2f;

        [Header("Цілі")]
        [Tooltip("Чим є сам юніт: наземний чи повітряний")]
        public UnitLayer layer = UnitLayer.Ground;
        [Tooltip("Які цілі юніт може атакувати")]
        public TargetMask targets = TargetMask.Ground | TargetMask.Buildings;

        [Header("Дальня атака (необов'язково)")]
        [Tooltip("Якщо вказано — юніт стріляє снарядами, інакше б'є впритул")]
        public Projectile projectilePrefab;
        public float projectileSpeed = 10f;

        [Header("Анімований вигляд (якщо задано — має перевагу над простим спрайтом)")]
        [Tooltip("Анімації для гравця")]
        public UnitLook look;
        [Tooltip("Анімації для ворога (наприклад, перефарбовані в червоне)")]
        public UnitLook enemyLook;

        [Header("Простий вигляд")]
        [Tooltip("Спрайт юніта (для гравця, або для обох команд, якщо enemySprite не задано)")]
        public Sprite sprite;
        [Tooltip("Окремий спрайт для ворога (наприклад, червона версія). Необов'язково")]
        public Sprite enemySprite;
        public Color color = Color.white;
        [Tooltip("Наскільки підфарбовувати спрайт кольором команди (0 — не підфарбовувати)")]
        [Range(0f, 1f)] public float teamTint;
        public float visualScale = 0.8f;

        /// <summary>Спрайт для конкретної команди.</summary>
        public Sprite SpriteFor(Team team) =>
            team == Team.Enemy && enemySprite != null ? enemySprite : sprite;

        /// <summary>Анімації для конкретної команди (null — анімацій немає).</summary>
        public UnitLook LookFor(Team team) =>
            team == Team.Enemy && enemyLook != null ? enemyLook : look;

        public bool IsRanged => projectilePrefab != null;
    }
}
