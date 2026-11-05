using UnityEngine;

namespace ArcaneTowers
{
    public enum PlayResult
    {
        Success,
        NotEnoughEnergy,
        InvalidPosition,
        MatchNotRunning,
        InvalidSlot
    }

    /// <summary>
    /// Єдина точка, через яку грає карти і гравець, і комп'ютер.
    /// Тому правила (енергія, місце розміщення, цикл колоди) однакові для обох сторін — розділ 8.
    /// </summary>
    public class CardPlayer : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private CardSystem cards;

        public Team Team => team;
        public EnergySystem Energy => energy;
        public Deck Deck => cards.Deck;

        /// <summary>Спроба зіграти карту зі слота руки в точці поля.</summary>
        public PlayResult TryPlay(int slot, Vector2 position)
        {
            MatchTimer timer = MatchTimer.Instance;
            if (timer != null && !timer.IsRunning) return PlayResult.MatchNotRunning;
            if (slot < 0 || slot >= Deck.Hand.Count) return PlayResult.InvalidSlot;

            CardData card = Deck.Hand[slot];
            if (!card.CanPlaceAt(position, team)) return PlayResult.InvalidPosition;
            if (!energy.TrySpend(card.cost)) return PlayResult.NotEnoughEnergy;

            card.Play(position, team);
            Deck.Use(slot);
            GameEvents.RaiseCardPlayed(team, card, position);
            return PlayResult.Success;
        }
    }
}
