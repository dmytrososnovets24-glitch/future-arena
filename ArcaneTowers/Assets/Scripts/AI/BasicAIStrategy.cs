using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Базовий ШІ (розділ 8, обов'язковий рівень):
    /// перевіряє доступні карти → вибирає карту, на яку вистачає енергії →
    /// вибирає ліву або праву дорогу → створює військо або застосовує заклинання.
    /// Заклинання грає лише тоді, коли для них є сенс (є група ворогів / поранені свої).
    /// </summary>
    public class BasicAIStrategy : IAIStrategy
    {
        /// <summary>Мінімум ворогів у зоні, щоб викликати «Орбітальний удар».</summary>
        private const int FireballMinTargets = 2;

        public bool TryChooseAction(CardPlayer self, out AIAction action)
        {
            var options = new List<AIAction>();
            IReadOnlyList<CardData> hand = self.Deck.Hand;

            for (int slot = 0; slot < hand.Count; slot++)
            {
                CardData card = hand[slot];
                if (!self.Energy.CanSpend(card.cost)) continue;

                if (TryPickPosition(card, self.Team, out Vector2 position))
                    options.Add(new AIAction(slot, position));
            }

            if (options.Count == 0)
            {
                action = default;
                return false;
            }

            action = options[Random.Range(0, options.Count)];
            return true;
        }

        /// <summary>Куди зіграти карту. false — карту зараз грати немає сенсу.</summary>
        private static bool TryPickPosition(CardData card, Team team, out Vector2 position)
        {
            switch (card)
            {
                case UnitCardData _:
                    position = RandomLanePosition(team);
                    return true;

                case FireballCardData fireball:
                    int enemies = AIQueries.FindBestCluster(team.Opponent(), fireball.radius, null, out position);
                    return enemies >= FireballMinTargets;

                case HealCardData heal:
                    int wounded = AIQueries.FindBestCluster(team, heal.radius,
                        h => h.Current < h.Max * 0.7f, out position);
                    return wounded >= 1;

                default:
                    position = Vector2.zero;
                    return false;
            }
        }

        /// <summary>Випадкова точка біля лівої або правої дороги на своїй половині поля.</summary>
        public static Vector2 RandomLanePosition(Team team)
        {
            float laneX = Random.value < 0.5f ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float x = laneX + Random.Range(-1f, 1f);
            float depth = Random.Range(4f, 8f); // відстань від річки вглиб своєї половини
            float y = -team.ForwardSign() * depth;
            return new Vector2(x, y);
        }
    }
}
