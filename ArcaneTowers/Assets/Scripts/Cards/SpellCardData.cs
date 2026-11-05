using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Базове заклинання: діє в області радіусом radius, застосовується в будь-якій точці поля.</summary>
    public abstract class SpellCardData : CardData
    {
        [Header("Заклинання")]
        public float radius = 2.5f;
        public Sprite effectSprite;
        public Color effectColor = Color.white;

        public override bool IsSpell => true;

        public override bool CanPlaceAt(Vector2 position, Team team) => ArenaLayout.Contains(position);
    }
}
