using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Вогняна куля: летить у точку і завдає шкоди всім ворогам в області (розділ 6).</summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Spells/Fireball", fileName = "Fireball")]
    public class FireballCardData : SpellCardData
    {
        [Header("Вогняна куля")]
        public float damage = 420f;
        [Tooltip("Частка шкоди по спорудах (0.35 = 35 %)")]
        [Range(0f, 1f)] public float buildingDamageFactor = 0.35f;
        [Tooltip("Скільки секунд куля летить до цілі")]
        public float travelTime = 0.6f;
        [Tooltip("Кадри анімації вибуху (необов'язково)")]
        public Sprite[] explosionFrames;

        public override void Play(Vector2 position, Team team) => FireballEffect.Spawn(this, team, position);

        /// <summary>Шкода по конкретній цілі з урахуванням того, чи це будівля.</summary>
        public float DamageFor(Health target) =>
            target.Layer == UnitLayer.Building ? damage * buildingDamageFactor : damage;
    }
}
