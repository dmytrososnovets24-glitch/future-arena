using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>
    /// Перевірка балансу (розділ 14: «немає однієї очевидно виграшної стратегії»).
    /// Гравець-бот грає ЛИШЕ однією картою війська проти покращеного ШІ. Якщо якась одна карта
    /// виграє майже завжди — баланс зламаний. Тест довгий, тому запускається окремо:
    /// Unity.exe ... -runTests -testPlatform PlayMode -testCategory Balance
    /// </summary>
    [Category("Balance")]
    public class BalanceSimulationTests
    {
        private const int MatchesPerCard = 3;

        /// <summary>Бот, який грає лише картами з однією назвою, щойно вистачає енергії.</summary>
        private class SingleCardStrategy : IAIStrategy
        {
            private readonly string cardName;
            public SingleCardStrategy(string cardName) => this.cardName = cardName;

            public bool TryChooseAction(CardPlayer self, out AIAction action)
            {
                for (int slot = 0; slot < self.Deck.Hand.Count; slot++)
                {
                    CardData card = self.Deck.Hand[slot];
                    if (card.displayName != cardName || !self.Energy.CanSpend(card.cost)) continue;
                    action = new AIAction(slot, BasicAIStrategy.RandomLanePosition(self.Team));
                    return true;
                }
                action = default;
                return false;
            }
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        [UnityTest, Explicit("Довга симуляція балансу — запускати окремо")]
        public IEnumerator SingleCardSpam_DoesNotDominate()
        {
            string[] cards = { "Воїн", "Лучник", "Древень", "Чарівниця" };
            var wins = new Dictionary<string, int>();
            var report = new StringBuilder("[Arcane Towers] Баланс: одна карта проти покращеного ШІ\n");

            foreach (string card in cards)
            {
                wins[card] = 0;
                for (int match = 0; match < MatchesPerCard; match++)
                {
                    yield return TestScene.Load(disableAi: false, startMatch: true);
                    CardPlayer player = TestScene.Side(Team.Player);
                    var bot = player.gameObject.AddComponent<AIController>();
                    bot.Init(player);
                    bot.SetStrategy(new SingleCardStrategy(card));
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
                Assert.Less(pair.Value, MatchesPerCard, $"Спам картою «{pair.Key}» виграє завжди — треба поправити баланс");
        }
    }
}
