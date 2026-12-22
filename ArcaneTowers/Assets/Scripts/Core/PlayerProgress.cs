using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Типи скринь у 4 слотах ангару.</summary>
    public enum ChestKind
    {
        Empty = 0,
        Starter = 1, // вітальна скриня на старті
        Cyber = 2,   // кібер-скриня за бій
        Golden = 3,  // золота скриня за перемоги
        Quantum = 4  // квантова скриня за складні перемоги / сюжет
    }

    /// <summary>Підсумок нагород, отриманих за щойно зіграний матч (показує ResultScreen).</summary>
    public struct MatchRewardSummary
    {
        public int Credits;
        public int Xp;
        public int TrophiesDelta;
        public ChestKind DroppedChest;
        public bool ChapterCleared;
        public int ClearedChapterNumber;
        public bool LeveledUp;
    }

    /// <summary>
    /// Реальний прогрес гравця, що зберігається в PlayerPrefs.
    /// На першому запуску гравець — новобранець: Рівень 1, 0/100 XP, 0 кубків, 100 енергокомірок,
    /// Сектор 1, 0/3 квестів, карти 1-го рівня й лише 1 вітальна скриня (інші 3 слоти порожні).
    /// Прогрес зростає лише від реальних боїв, місій сюжету, квестів і відкриття скринь.
    /// </summary>
    public static class PlayerProgress
    {
        private const string Prefix = "FutureArena_v2_";
        private const string KeyInit = Prefix + "Init";
        private const string KeyLevel = Prefix + "Level";
        private const string KeyXp = Prefix + "Xp";
        private const string KeyCredits = Prefix + "Credits";
        private const string KeyCrystals = Prefix + "Crystals";
        private const string KeyTrophies = Prefix + "Trophies";
        private const string KeyStoryUnlocked = Prefix + "StoryUnlocked"; // 1..5
        private const string KeyStoryCleared = Prefix + "StoryCleared";   // 0..5
        private const string KeyMatches = Prefix + "Matches";
        private const string KeyWins = Prefix + "Wins";
        private const string KeyTowers = Prefix + "Towers";
        private const string KeyQuestClaimed = Prefix + "QuestClaimed_";
        private const string KeyChest = Prefix + "Chest_";
        private const string KeyCardLevel = Prefix + "CardLvl_";
        private const string KeyDailyClaimed = Prefix + "DailyClaimed";

        public const int ChestSlotCount = 4;
        public const int QuestCount = 3;

        public static event Action Changed;

        /// <summary>Остання нагорода за матч (для відображення на екрані результату).</summary>
        public static MatchRewardSummary LastReward { get; private set; }

        /// <summary>Вимкнути запис результатів матчів у PlayerPrefs (для PlayMode-тестів).</summary>
        public static bool SuppressMatchRecording { get; set; }

        private static bool initialized;

        public static void EnsureInitialized()
        {
            if (initialized && PlayerPrefs.GetInt(KeyInit, 0) == 1) return;
            initialized = true;
            if (PlayerPrefs.GetInt(KeyInit, 0) == 1) return;
            ResetToRookie();
        }

        /// <summary>Скидання до чесного старту новобранця (Рівень 1, 0 кубків, Сектор 1).</summary>
        public static void ResetToRookie()
        {
            initialized = true;
            PlayerPrefs.SetInt(KeyInit, 1);
            PlayerPrefs.SetInt(KeyLevel, 1);
            PlayerPrefs.SetInt(KeyXp, 0);
            PlayerPrefs.SetInt(KeyCredits, 100);
            PlayerPrefs.SetInt(KeyCrystals, 0);
            PlayerPrefs.SetInt(KeyTrophies, 0);
            PlayerPrefs.SetInt(KeyStoryUnlocked, 1);
            PlayerPrefs.SetInt(KeyStoryCleared, 0);
            PlayerPrefs.SetInt(KeyMatches, 0);
            PlayerPrefs.SetInt(KeyWins, 0);
            PlayerPrefs.SetInt(KeyTowers, 0);
            PlayerPrefs.SetInt(KeyDailyClaimed, 0);

            for (int i = 0; i < QuestCount; i++) PlayerPrefs.SetInt(KeyQuestClaimed + i, 0);
            // Лише 1 стартова вітальна скриня; інші 3 слоти вільні — заробляються в боях!
            PlayerPrefs.SetInt(KeyChest + 0, (int)ChestKind.Starter);
            for (int i = 1; i < ChestSlotCount; i++) PlayerPrefs.SetInt(KeyChest + i, (int)ChestKind.Empty);

            foreach (string id in DefaultCardIds) PlayerPrefs.SetInt(KeyCardLevel + id, 1);

            StoryCampaign.ActiveMissionNumber = 0;
            LastReward = default;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static readonly string[] DefaultCardIds =
            { "Тінь", "Спектр", "Мех-01", "Оса", "Орбітальний удар", "Ремонтне поле" };

        public static int Level { get { EnsureInitialized(); return Mathf.Max(1, PlayerPrefs.GetInt(KeyLevel, 1)); } }
        public static int Xp { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyXp, 0)); } }
        public static int XpForNextLevel => 100 + (Level - 1) * 75;
        public static int Credits { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyCredits, 100)); } }
        public static int Crystals { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyCrystals, 0)); } }
        public static int Trophies { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyTrophies, 0)); } }
        public static int StoryUnlocked { get { EnsureInitialized(); return Mathf.Clamp(PlayerPrefs.GetInt(KeyStoryUnlocked, 1), 1, StoryCampaign.Chapters.Length); } }
        public static int StoryCleared { get { EnsureInitialized(); return Mathf.Clamp(PlayerPrefs.GetInt(KeyStoryCleared, 0), 0, StoryCampaign.Chapters.Length); } }
        public static int MatchesPlayed { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyMatches, 0)); } }
        public static int Wins { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyWins, 0)); } }
        public static int TowersDestroyed { get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(KeyTowers, 0)); } }
        public static bool DailySupplyClaimed { get { EnsureInitialized(); return PlayerPrefs.GetInt(KeyDailyClaimed, 0) == 1; } }

        /// <summary>Поточний сектор арени залежить від реального проходження сюжету (1..5).</summary>
        public static StoryChapter CurrentSector => StoryCampaign.GetChapter(StoryUnlocked);

        public static ChestKind GetChest(int slot)
        {
            EnsureInitialized();
            return (ChestKind)PlayerPrefs.GetInt(KeyChest + slot, 0);
        }

        public static int GetCardLevel(string cardName)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(cardName)) return 1;
            return Mathf.Max(1, PlayerPrefs.GetInt(KeyCardLevel + cardName, 1));
        }

        public static int GetUpgradeCost(string cardName) => GetCardLevel(cardName) * 100;

        /// <summary>Множник характеристик юніта за реальним рівнем карти (+5 % за кожен рівень вище 1).</summary>
        public static float GetCardStatMultiplier(string cardName) => 1f + (GetCardLevel(cardName) - 1) * 0.05f;

        /// <summary>Покращити карту за реально зароблені енергокомірки.</summary>
        public static bool TryUpgradeCard(string cardName, out int newLevel, out int cost)
        {
            EnsureInitialized();
            newLevel = GetCardLevel(cardName);
            cost = GetUpgradeCost(cardName);
            if (Credits < cost || newLevel >= 10) return false;

            PlayerPrefs.SetInt(KeyCredits, Credits - cost);
            newLevel++;
            PlayerPrefs.SetInt(KeyCardLevel + cardName, newLevel);
            AddXpInternal(25);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Відкрити скриню в слоті й отримати реальні нагороди.</summary>
        public static bool TryOpenChest(int slot, out int rewardCredits, out int rewardXp, out int rewardCrystals)
        {
            EnsureInitialized();
            rewardCredits = 0;
            rewardXp = 0;
            rewardCrystals = 0;
            ChestKind kind = GetChest(slot);
            if (kind == ChestKind.Empty) return false;

            switch (kind)
            {
                case ChestKind.Starter:
                    rewardCredits = 120; rewardXp = 35; rewardCrystals = 1; break;
                case ChestKind.Cyber:
                    rewardCredits = 140; rewardXp = 45; rewardCrystals = 1; break;
                case ChestKind.Golden:
                    rewardCredits = 240; rewardXp = 75; rewardCrystals = 2; break;
                case ChestKind.Quantum:
                    rewardCredits = 380; rewardXp = 110; rewardCrystals = 4; break;
            }

            PlayerPrefs.SetInt(KeyChest + slot, (int)ChestKind.Empty);
            PlayerPrefs.SetInt(KeyCredits, Credits + rewardCredits);
            PlayerPrefs.SetInt(KeyCrystals, Crystals + rewardCrystals);
            AddXpInternal(rewardXp);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Безкоштовне постачання командира у вкладці квестів (один раз на проходження).</summary>
        public static bool TryClaimDailySupply(out int rewardCredits)
        {
            EnsureInitialized();
            rewardCredits = 100;
            if (DailySupplyClaimed) return false;
            PlayerPrefs.SetInt(KeyDailyClaimed, 1);
            PlayerPrefs.SetInt(KeyCredits, Credits + rewardCredits);
            AddXpInternal(20);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        // ---------- Реальні квести (3 завдання з реальним прогресом) ----------

        public static void GetQuestInfo(int index, out string title, out string description,
            out int current, out int target, out int rewardCredits, out int rewardXp, out bool claimed)
        {
            EnsureInitialized();
            claimed = PlayerPrefs.GetInt(KeyQuestClaimed + index, 0) == 1;
            switch (index)
            {
                case 0:
                    title = "Бойове хрещення";
                    description = "Зіграй свій перший бій проти ШІ";
                    current = Mathf.Min(1, MatchesPlayed);
                    target = 1;
                    rewardCredits = 120;
                    rewardXp = 50;
                    break;
                case 1:
                    title = "Перша перемога";
                    description = "Переможи суперника в будь-якому режимі";
                    current = Mathf.Min(1, Wins);
                    target = 1;
                    rewardCredits = 200;
                    rewardXp = 80;
                    break;
                default:
                    title = "Руйнівник веж";
                    description = "Зруйнуй 3 ворожі споруди на арені";
                    current = Mathf.Min(3, TowersDestroyed);
                    target = 3;
                    rewardCredits = 260;
                    rewardXp = 100;
                    break;
            }
        }

        public static int CompletedQuestsCount()
        {
            int count = 0;
            for (int i = 0; i < QuestCount; i++)
            {
                GetQuestInfo(i, out _, out _, out int cur, out int tgt, out _, out _, out _);
                if (cur >= tgt) count++;
            }
            return count;
        }

        public static int ClaimableQuestsCount()
        {
            int count = 0;
            for (int i = 0; i < QuestCount; i++)
            {
                GetQuestInfo(i, out _, out _, out int cur, out int tgt, out _, out _, out bool claimed);
                if (cur >= tgt && !claimed) count++;
            }
            return count;
        }

        public static bool TryClaimQuest(int index, out int credits, out int xp)
        {
            GetQuestInfo(index, out _, out _, out int cur, out int tgt, out credits, out xp, out bool claimed);
            if (claimed || cur < tgt) return false;

            PlayerPrefs.SetInt(KeyQuestClaimed + index, 1);
            PlayerPrefs.SetInt(KeyCredits, Credits + credits);
            if (index == 1) PlayerPrefs.SetInt(KeyCrystals, Crystals + 2);
            if (index == 2) TryAddChestToEmptySlot(ChestKind.Golden);
            AddXpInternal(xp);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        // ---------- Запис результатів реального матчу ----------

        public static void RecordMatchResult(MatchResult result)
        {
            EnsureInitialized();
            if (result == null) return;

            int levelBefore = Level;
            PlayerPrefs.SetInt(KeyMatches, MatchesPlayed + 1);
            PlayerPrefs.SetInt(KeyTowers, TowersDestroyed + Mathf.Max(0, result.DestroyedByPlayer));

            int credits = 0;
            int xp = 0;
            int trophyDelta = 0;
            ChestKind dropped = ChestKind.Empty;
            bool clearedChapter = false;
            int clearedNum = 0;

            if (result.Outcome == MatchOutcome.PlayerWin)
            {
                PlayerPrefs.SetInt(KeyWins, Wins + 1);
                int diff = (int)GameSettings.Difficulty;
                credits = 100 + diff * 40;
                xp = 55 + diff * 20;
                trophyDelta = 25 + diff * 10;

                ChestKind winChest = diff == 2 ? ChestKind.Quantum : diff == 1 ? ChestKind.Golden : ChestKind.Cyber;
                if (TryAddChestToEmptySlot(winChest)) dropped = winChest;

                // Просування сюжетної кампанії, якщо гравець грав активну місію (або поточну главу).
                int mission = StoryCampaign.ActiveMissionNumber;
                if (mission > 0 && mission <= StoryCampaign.Chapters.Length)
                {
                    StoryChapter ch = StoryCampaign.GetChapter(mission);
                    if (mission > StoryCleared)
                    {
                        clearedChapter = true;
                        clearedNum = mission;
                        PlayerPrefs.SetInt(KeyStoryCleared, mission);
                        int nextUnlock = Mathf.Min(StoryCampaign.Chapters.Length, mission + 1);
                        if (nextUnlock > StoryUnlocked) PlayerPrefs.SetInt(KeyStoryUnlocked, nextUnlock);
                        credits += ch.RewardCredits;
                        xp += ch.RewardXp;
                        if (dropped == ChestKind.Empty)
                        {
                            ChestKind storyChest = ch.RewardChestKind == 3 ? ChestKind.Quantum
                                : ch.RewardChestKind == 2 ? ChestKind.Golden : ChestKind.Cyber;
                            if (TryAddChestToEmptySlot(storyChest)) dropped = storyChest;
                        }
                    }
                }
            }
            else if (result.Outcome == MatchOutcome.Draw)
            {
                credits = 55;
                xp = 30;
                trophyDelta = 5;
            }
            else
            {
                credits = 35;
                xp = 20;
                trophyDelta = 0; // новачків не караємо мінусом на старті
            }

            PlayerPrefs.SetInt(KeyCredits, Credits + credits);
            PlayerPrefs.SetInt(KeyTrophies, Mathf.Max(0, Trophies + trophyDelta));
            AddXpInternal(xp);
            PlayerPrefs.Save();

            LastReward = new MatchRewardSummary
            {
                Credits = credits,
                Xp = xp,
                TrophiesDelta = trophyDelta,
                DroppedChest = dropped,
                ChapterCleared = clearedChapter,
                ClearedChapterNumber = clearedNum,
                LeveledUp = Level > levelBefore
            };

            Changed?.Invoke();
        }

        private static bool TryAddChestToEmptySlot(ChestKind kind)
        {
            for (int i = 0; i < ChestSlotCount; i++)
            {
                if (GetChest(i) == ChestKind.Empty)
                {
                    PlayerPrefs.SetInt(KeyChest + i, (int)kind);
                    return true;
                }
            }
            return false;
        }

        private static void AddXpInternal(int amount)
        {
            int lvl = PlayerPrefs.GetInt(KeyLevel, 1);
            int xp = PlayerPrefs.GetInt(KeyXp, 0) + Mathf.Max(0, amount);
            int need = 100 + (lvl - 1) * 75;
            while (xp >= need)
            {
                xp -= need;
                lvl++;
                need = 100 + (lvl - 1) * 75;
            }
            PlayerPrefs.SetInt(KeyLevel, lvl);
            PlayerPrefs.SetInt(KeyXp, xp);
        }
    }
}
