using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Заклинання шкоди по області (розділ 6 завдання, у грі — «Орбітальний удар»): за travelTime секунд
    /// після розіграшу б'є в точку й завдає шкоди всім ворогам у радіусі.
    /// </summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Spells/Fireball", fileName = "Fireball")]
    public class FireballCardData : SpellCardData
    {
        [Header("Удар")]
        public float damage = 420f;
        [Tooltip("Частка шкоди по спорудах (0.35 = 35 %)")]
        [Range(0f, 1f)] public float buildingDamageFactor = 0.35f;
        [Tooltip("Скільки секунд минає від розіграшу до удару (приціл звужується)")]
        public float travelTime = 0.6f;
        [Header("Вигляд")]
        public FireballEffect effectPrefab;

        public override void Play(Vector2 position, Team team) => FireballEffect.Spawn(this, team, position);

        /// <summary>Шкода по конкретній цілі: по спорудах — лише частка.</summary>
        public float DamageFor(Health target) =>
            target.Layer == UnitLayer.Building ? damage * buildingDamageFactor : damage;
    }
}
