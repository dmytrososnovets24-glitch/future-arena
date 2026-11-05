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

        [Header("Вигляд")]
        public Sprite sprite;
        public Color color = Color.white;
        public float visualScale = 0.8f;

        public bool IsRanged => projectilePrefab != null;
    }
}
