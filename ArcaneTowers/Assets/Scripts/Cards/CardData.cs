using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Базова карта. Конкретні види: UnitCardData (військо) і SpellCardData (заклинання).
    /// Щоб додати нову карту — створіть ассет через меню Create → Arcane Towers → ...
    /// </summary>
    public abstract class CardData : ScriptableObject
    {
        [Header("Карта")]
        public string displayName = "Card";
        [TextArea] public string description;
        [Min(0)] public int cost = 3;

        [Header("Вигляд у руці")]
        public Sprite icon;
        public Color color = Color.white;
        [Tooltip("Збільшення іконки на карті (для спрайтів із великими прозорими полями)")]
        public float iconScale = 1f;

        public abstract bool IsSpell { get; }

        /// <summary>Чи можна зіграти карту в цій точці поля.</summary>
        public abstract bool CanPlaceAt(Vector2 position, Team team);

        /// <summary>Застосовує карту: створює військо або запускає заклинання.</summary>
        public abstract void Play(Vector2 position, Team team);
    }
}
