using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    /// <summary>Перевірка чесного старту новобранця, сюжетної кампанії, квестів, скринь і прокачування карт.</summary>
    public class PlayerProgressTests
    {
        [SetUp]
        public void SetUp() => PlayerProgress.ResetToRookie();

        [TearDown]
        public void TearDown() => PlayerProgress.ResetToRookie();

        [Test]
        public void RookieStart_HasZeroProgressAndOneStarterChest()
        {
            Assert.AreEqual(1, PlayerProgress.Level);
            Assert.AreEqual(0, PlayerProgress.Xp);
            Assert.AreEqual(0, PlayerProgress.Trophies);
            Assert.AreEqual(100, PlayerProgress.Credits);
            Assert.AreEqual(0, PlayerProgress.Crystals);
            Assert.AreEqual(1, PlayerProgress.StoryUnlocked);
            Assert.AreEqual(0, PlayerProgress.StoryCleared);
            Assert.AreEqual(0, PlayerProgress.CompletedQuestsCount());
            Assert.AreEqual(ChestKind.Starter, PlayerProgress.GetChest(0));
            Assert.AreEqual(ChestKind.Empty, PlayerProgress.GetChest(1));
            Assert.AreEqual(ChestKind.Empty, PlayerProgress.GetChest(2));
            Assert.AreEqual(ChestKind.Empty, PlayerProgress.GetChest(3));
            Assert.AreEqual(1, PlayerProgress.GetCardLevel("Мех-01"));
        }

        [Test]
        public void OpeningStarterChest_GivesRewardsAndEmptiesSlot()
        {
            bool opened = PlayerProgress.TryOpenChest(0, out int cred, out int xp, out int crys);
            Assert.IsTrue(opened);
            Assert.Greater(cred, 0);
            Assert.Greater(xp, 0);
            Assert.Greater(crys, 0);
            Assert.AreEqual(ChestKind.Empty, PlayerProgress.GetChest(0));
            Assert.AreEqual(100 + cred, PlayerProgress.Credits);
            Assert.IsFalse(PlayerProgress.TryOpenChest(0, out _, out _, out _));
        }

        [Test]
        public void UpgradingCard_SpendsCreditsAndBoostsMultiplier()
        {
            bool ok = PlayerProgress.TryUpgradeCard("Мех-01", out int newLevel, out int cost);
            Assert.IsTrue(ok);
            Assert.AreEqual(100, cost);
            Assert.AreEqual(2, newLevel);
            Assert.AreEqual(0, PlayerProgress.Credits);
            Assert.AreEqual(1.05f, PlayerProgress.GetCardStatMultiplier("Мех-01"), 0.001f);
            // Тепер кредитів бракує на рівень 3 (200).
            Assert.IsFalse(PlayerProgress.TryUpgradeCard("Мех-01", out _, out _));
        }

        [Test]
        public void WinningStoryChapter1_UnlocksChapter2AndCompletesQuests()
        {
            StoryCampaign.ActiveMissionNumber = 1;
            var res = new MatchResult { Outcome = MatchOutcome.PlayerWin, DestroyedByPlayer = 3 };
            PlayerProgress.RecordMatchResult(res);

            Assert.AreEqual(1, PlayerProgress.StoryCleared);
            Assert.AreEqual(2, PlayerProgress.StoryUnlocked);
            Assert.AreEqual(3, PlayerProgress.CompletedQuestsCount());
            Assert.Greater(PlayerProgress.Trophies, 0);
            Assert.AreNotEqual(ChestKind.Empty, PlayerProgress.GetChest(1));
            Assert.IsTrue(PlayerProgress.LastReward.ChapterCleared);
            Assert.AreEqual(1, PlayerProgress.LastReward.ClearedChapterNumber);

            Assert.IsTrue(PlayerProgress.TryClaimQuest(0, out int qc, out _));
            Assert.Greater(qc, 0);
            Assert.IsFalse(PlayerProgress.TryClaimQuest(0, out _, out _));
        }
    }
}
