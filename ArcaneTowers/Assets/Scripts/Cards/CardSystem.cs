using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Колода однієї сторони на сцені: створює Deck з DeckData на старті матчу.</summary>
    public class CardSystem : MonoBehaviour
    {
        [SerializeField] private DeckData deckData;
        [Tooltip("Перемішати колоду на початку матчу")]
        [SerializeField] private bool shuffle = true;

        public Deck Deck { get; private set; }

        private void Awake()
        {
            if (deckData.cards.Count != DeckData.RequiredSize)
                Debug.LogError($"[Arcane Towers] У колоді '{deckData.name}' має бути {DeckData.RequiredSize} карт");

            Deck = new Deck(deckData.cards, shuffle ? new System.Random() : null);
        }
    }
}
