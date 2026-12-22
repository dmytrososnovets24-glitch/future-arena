using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Параметри башти або фортеці. Зберігаються як ассет у Assets/Data/Towers.</summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Tower Data", fileName = "TowerData")]
    public class TowerData : ScriptableObject
    {
        [Header("Здоров'я")]
        public float maxHp = 1500f;
        [Tooltip("Радіус споруди: юніти атакують її край")]
        public float bodyRadius = 1f;

        [Header("Атака")]
        public float attackRange = 7f;
        public float damage = 55f;
        [Tooltip("Секунд між пострілами")]
        public float attackInterval = 0.8f;
        public float projectileSpeed = 14f;
        public Projectile projectilePrefab;
        [Tooltip("Снаряд ворожих споруд (свого кольору). Якщо не задано — той самий, що й у гравця")]
        public Projectile enemyProjectilePrefab;

        [Tooltip("Башти б'ють і наземні, і повітряні цілі (розділ 3 завдання)")]
        public TargetMask targets = TargetMask.Ground | TargetMask.Air;

        /// <summary>Снаряд для споруди конкретної команди.</summary>
        public Projectile ProjectileFor(Team team) =>
            team == Team.Enemy && enemyProjectilePrefab != null ? enemyProjectilePrefab : projectilePrefab;
    }
}
