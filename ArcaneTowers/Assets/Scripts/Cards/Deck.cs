using System;
using System.Collections.Generic;

namespace ArcaneTowers
{
    /// <summary>
    /// Циклічна колода (розділ 5): 4 карти в руці, решта чекає в черзі.
    /// Використана карта йде в кінець черги, а на її місце стає перша карта з черги.
    /// Звичайний C#-клас без MonoBehaviour — тому його легко тестувати.
    /// </summary>
    public class Deck
    {
        public const int HandSize = 4;

        private readonly List<CardData> hand = new List<CardData>();
        private readonly List<CardData> queue = new List<CardData>();

        public IReadOnlyList<CardData> Hand => hand;
        public IReadOnlyList<CardData> Queue => queue;

        /// <summary>Карта, яка прийде в руку наступною.</summary>
        public CardData Next => queue.Count > 0 ? queue[0] : null;

        /// <summary>Рука змінилася.</summary>
        public event Action Changed;

        /// <param name="cards">Карти колоди (мінімум HandSize + 1).</param>
        /// <param name="random">Генератор для перемішування; null — без перемішування.</param>
        public Deck(IEnumerable<CardData> cards, Random random = null)
        {
            var all = new List<CardData>(cards);
            if (all.Count <= HandSize)
                throw new ArgumentException($"У колоді має бути більше {HandSize} карт");

            if (random != null) Shuffle(all, random);

            hand.AddRange(all.GetRange(0, HandSize));
            queue.AddRange(all.GetRange(HandSize, all.Count - HandSize));
        }

        /// <summary>Розігрує карту зі слота руки і повертає її.</summary>
        public CardData Use(int slot)
        {
            if (slot < 0 || slot >= hand.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));

            CardData used = hand[slot];
            hand[slot] = queue[0];
            queue.RemoveAt(0);
            queue.Add(used);

            Changed?.Invoke();
            return used;
        }

        private static void Shuffle(List<CardData> list, Random random)
        {
            // Тасування Фішера–Єйтса.
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
