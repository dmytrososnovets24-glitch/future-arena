using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    /// <summary>Правила визначення переможця (розділ 2).</summary>
    public class MatchRulesTests
    {
        [Test]
        public void ByTime_MoreTowersDestroyed_Wins_EvenWithLessHp()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.ResolveByTime(1, 0, 100, 4000));
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.ResolveByTime(0, 2, 6000, 10));
        }

        [Test]
        public void ByTime_EqualTowers_MoreHpWins()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.ResolveByTime(1, 1, 3001, 3000));
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.ResolveByTime(0, 0, 5000, 5500));
        }

        [Test]
        public void ByTime_EqualTowersAndHp_IsDraw()
        {
            Assert.AreEqual(MatchOutcome.Draw, MatchRules.ResolveByTime(0, 0, 6000, 6000));
            Assert.AreEqual(MatchOutcome.Draw, MatchRules.ResolveByTime(2, 2, 1200, 1200));
        }

        [Test]
        public void ByFortress_OwnerLoses()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.ResolveByFortress(Team.Enemy));
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.ResolveByFortress(Team.Player));
        }

        [Test]
        public void RoundHp_IgnoresFloatNoise()
        {
            Assert.AreEqual(MatchRules.RoundHp(1500f), MatchRules.RoundHp(1500.0004f));
            Assert.AreEqual(1500, MatchRules.RoundHp(1499.6f));
        }
    }
}
