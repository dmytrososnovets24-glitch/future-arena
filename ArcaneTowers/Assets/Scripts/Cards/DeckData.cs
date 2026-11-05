using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Набір карт колоди (6 карт, розділ 5). Зберігається як ассет у Assets/Data/Decks.</summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Deck", fileName = "Deck")]
    public class DeckData : ScriptableObject
    {
        public const int RequiredSize = 6;

        public List<CardData> cards = new List<CardData>();

        private void OnValidate()
        {
            if (cards.Count != RequiredSize)
                Debug.LogWarning($"[Arcane Towers] Колода '{name}' має містити {RequiredSize} карт, зараз {cards.Count}", this);
        }
    }
}
