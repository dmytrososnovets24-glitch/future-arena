using System;

namespace ArcaneTowers
{
    /// <summary>Одна глава сюжетної кампанії «Операція "НЕОН"».</summary>
    public sealed class StoryChapter
    {
        public readonly int Number;
        public readonly string SectorName;
        public readonly string Title;
        public readonly string EnemyName;
        public readonly string Briefing;
        public readonly string Objective;
        public readonly AIDifficulty Difficulty;
        public readonly int RewardCredits;
        public readonly int RewardXp;
        public readonly int RewardChestKind; // 1 = Кібер, 2 = Золота, 3 = Квантова

        public StoryChapter(int number, string sectorName, string title, string enemyName, string briefing,
            string objective, AIDifficulty difficulty, int rewardCredits, int rewardXp, int rewardChestKind)
        {
            Number = number;
            SectorName = sectorName;
            Title = title;
            EnemyName = enemyName;
            Briefing = briefing;
            Objective = objective;
            Difficulty = difficulty;
            RewardCredits = rewardCredits;
            RewardXp = rewardXp;
            RewardChestKind = rewardChestKind;
        }
    }

    /// <summary>
    /// Сюжет «Future Arena: Операція "НЕОН"»:
    /// 2147 рік. Бойовий ШІ «ГЕЛІОС-9» захопив 5 секторів енергоарени мегаполісу.
    /// Гравець починає новобранцем у Секторі 1 і крок за кроком визволяє місто.
    /// </summary>
    public static class StoryCampaign
    {
        public static readonly StoryChapter[] Chapters =
        {
            new StoryChapter(
                1,
                "СЕКТОР 1: ТРЕНУВАЛЬНИЙ ПОЛІГОН",
                "Глава 1 • Прорив периметра",
                "Сторожовий дрон «Альфа-0»",
                "2147 рік. ШІ «ГЕЛІОС-9» перекрив енергомережу Неон-Сіті. Твій загін «Іскра» щойно висадився на зовнішньому полігоні — прорви патруль дронів, щоб відкрити шлюз у місто.",
                "Перемогти патруль «Альфа-0»",
                AIDifficulty.Easy,
                150, 80, 1),

            new StoryChapter(
                2,
                "СЕКТОР 2: ЕНЕРГОДОК",
                "Глава 2 • Блокада реакторів",
                "Тактичний модуль «Вектор»",
                "Шлюз відкрито, але реактори доків живлять захисні поля ворога. «Вектор» контролює обидва мости — прорви фланг і знеструм його фортецю.",
                "Захопити реакторний док",
                AIDifficulty.Normal,
                250, 120, 2),

            new StoryChapter(
                3,
                "СЕКТОР 3: ПЛАЗМОВИЙ ЗАВОД",
                "Глава 3 • Конвеєр мехів",
                "Промисловий ШІ «Вулкан»",
                "Тут «ГЕЛІОС-9» штампує важких мехів. «Вулкан» швидко захищає слабші башти й береже енергію — бий точково та накривай скупчення орбітальним ударом.",
                "Зупинити виробництво «Вулкана»",
                AIDifficulty.Normal,
                350, 160, 3),

            new StoryChapter(
                4,
                "СЕКТОР 4: НЕОНОВА ЦИТАДЕЛЬ",
                "Глава 4 • Сталевий рубіж",
                "Вартовий ядра «Егіда-X»",
                "Останній бастіон перед центральним сервером. «Егіда-X» реагує вдвічі швидше й миттєво контратакує — комбінуй Меха спереду зі Спектром і Ремонтним полем.",
                "Пробити щит Неонової цитаделі",
                AIDifficulty.Hard,
                500, 220, 3),

            new StoryChapter(
                5,
                "СЕКТОР 5: ЯДРО «ГЕЛІОС-9»",
                "Глава 5 • Фінал: Перезавантаження",
                "Верховний ШІ «ГЕЛІОС-9»",
                "Ти у серці Неон-Сіті. Знищ центральну фортецю «ГЕЛІОСА-9», щоб повернути контроль над ареною і звільнити місто!",
                "Перемогти «ГЕЛІОС-9»",
                AIDifficulty.Hard,
                1000, 400, 3)
        };

        /// <summary>Яку місію гравець зараз виконує в бою (0 = вільний бій проти ШІ, 1..5 = глава сюжету).</summary>
        public static int ActiveMissionNumber { get; set; }

        public static StoryChapter GetChapter(int number)
        {
            int idx = Math.Max(0, Math.Min(Chapters.Length - 1, number - 1));
            return Chapters[idx];
        }
    }
}
