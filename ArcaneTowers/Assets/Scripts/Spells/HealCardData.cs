using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Лікування («Ремонтне поле»): зона, яка кілька секунд відновлює HP своїм військам (розділ 6).</summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Spells/Heal", fileName = "Heal")]
    public class HealCardData : SpellCardData
    {
        [Header("Лікування")]
        [Tooltip("Скільки HP загалом отримає кожен юніт, що весь час стоїть у зоні")]
        public float totalHeal = 450f;
        public float duration = 3f;
        [Tooltip("Як часто зона лікує (секунди)")]
        public float tickInterval = 0.5f;
        [Header("Вигляд")]
        public HealZoneEffect effectPrefab;

        public float HealPerTick => totalHeal * tickInterval / duration;

        public override void Play(Vector2 position, Team team) => HealZoneEffect.Spawn(this, team, position);
    }
}
