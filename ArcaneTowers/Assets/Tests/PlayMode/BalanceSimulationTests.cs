using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>
    /// Перевірка балансу (розділ 14: «немає однієї очевидно виграшної стратегії»).
    /// Гравець-бот ставить на одну карту війська проти покращеного ШІ. Якщо з якоюсь картою він
    /// виграє завжди — баланс зламаний. Тест довгий, тому запускається окремо:
    /// Unity.exe ... -runTests -testPlatform PlayMode -testCategory Balance
    /// </summary>
    [Category("Balance")]
    public class BalanceSimulationTests
    {
        private const int MatchesPerCard = 4;

        /// <summary>
        /// Бот грає улюблену карту, щойно вона в руці. За правилами колоди вона повертається через дві інші
        /// карти, тому між її виходами бот грає найдешевше військо.
        /// </summary>
        private class FavouriteCardStrategy : IAIStrategy
        {
            private readonly string favourite;
            public FavouriteCardStrategy(string cardName) => favourite = cardName;

            public bool TryChooseAction(CardPlayer self, out AIAction action)
            {
                IReadOnlyList<CardData> hand = self.Deck.Hand;
                CardData choice = hand.FirstOrDefault(card => card.displayName == favourite)
                                  ?? hand.Where(card => !card.IsSpell).OrderBy(card => card.cost).First();

                action = new AIAction(hand.ToList().IndexOf(choice), BasicAIStrategy.RandomLanePosition(self.Team));
                return self.Energy.CanSpend(choice.cost);
            }
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        [UnityTest, Timeout(600000), Explicit("Довга симуляція балансу — запускати окремо")]
        public IEnumerator FavouriteCard_DoesNotDominate()
        {
            string[] cards = { "Тінь", "Спектр", "Мех-01", "Оса" };
            var wins = new Dictionary<string, int>();
            var report = new StringBuilder("[Arcane Towers] Баланс: ставка на одну карту проти покращеного ШІ\n");

            foreach (string card in cards)
            {
                wins[card] = 0;
                for (int match = 0; match < MatchesPerCard; match++)
                {
                    yield return TestScene.Load(disableAi: false, startMatch: true);
                    CardPlayer player = TestScene.Side(Team.Player);
                    var bot = player.gameObject.AddComponent<AIController>();
                    bot.Init(player);
                    bot.SetStrategy(new FavouriteCardStrategy(card));
                    Time.timeScale = 20f;

                    float elapsed = 0f;
                    while (GameManager.Instance.State != MatchState.Ended && elapsed < 260f)
                    {
                        elapsed += Time.deltaTime;
                        yield return null;
                    }

                    MatchResult r = GameManager.Instance.Result;
                    if (r.Outcome == MatchOutcome.PlayerWin) wins[card]++;
                    report.AppendLine($"  {card}: {r.Outcome} ({r.Reason}) башти {r.DestroyedByPlayer}:{r.DestroyedByEnemy}, HP {r.PlayerBuildingsHp}:{r.EnemyBuildingsHp}");
                    Time.timeScale = 1f;
                }
            }

            foreach (var pair in wins) report.AppendLine($"  РАЗОМ {pair.Key}: {pair.Value}/{MatchesPerCard} перемог");
            Debug.Log(report.ToString());

            foreach (var pair in wins)
                Assert.Less(pair.Value, MatchesPerCard, $"Ставка на «{pair.Key}» виграє завжди — треба поправити баланс");
        }
    }
}
