using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Карта війська: викликає одного або кількох юнітів на своїй половині поля.</summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Unit Card", fileName = "UnitCard")]
    public class UnitCardData : CardData
    {
        [Header("Військо")]
        public UnitData unit;
        [Min(1)] public int count = 1;
        [Tooltip("Відстань між юнітами, якщо їх кілька")]
        public float spread = 0.6f;

        public override bool IsSpell => false;

        public override bool CanPlaceAt(Vector2 position, Team team) =>
            ArenaLayout.Contains(position) && Arena.IsOnTeamHalf(position, team);

        public override void Play(Vector2 position, Team team)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Vector2.zero;
                if (count > 1)
                {
                    float angle = i * Mathf.PI * 2f / count;
                    offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
                }

                UnitSpawner.Instance.Spawn(unit, team, position + offset);
            }
        }
    }
}
