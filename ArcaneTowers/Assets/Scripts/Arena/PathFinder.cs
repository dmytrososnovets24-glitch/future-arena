using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Пошук шляху алгоритмом A*. Арену вкриває уявна сітка з кроком пів одиниці. Починаємо з клітинки юніта й щоразу
    /// беремо ту з відкритих клітинок, через яку весь шлях обіцяє бути найдешевшим («уже пройдено» + «лишилося
    /// навпростець»), а тоді відкриваємо її сусідів — і так доти, доки не дійдемо до цілі.
    /// </summary>
    public static class PathFinder
    {
        private const float Step = 0.5f;
        private const int Columns = (int)(ArenaLayout.Width / Step) + 1;
        private const int Rows = (int)(ArenaLayout.Height / Step) + 1;

        private static readonly float[] price = new float[Columns * Rows];  // ціна клітинки; 0 — ще не дізнавалися
        private static readonly float[] passed = new float[Columns * Rows]; // найдешевший відомий шлях від старту
        private static readonly float[] total = new float[Columns * Rows];  // passed + скільки лишилося навпростець
        private static readonly int[] cameFrom = new int[Columns * Rows];
        private static readonly bool[] isOpen = new bool[Columns * Rows];
        private static readonly List<int> open = new List<int>();
        private static readonly List<Vector2> path = new List<Vector2>();

        /// <summary>
        /// Шлях від from до місця, з якого до goal лишається не більше ніж reach. Точки йдуть від кінця шляху до початку.
        /// priceOf каже, як важко пройти через точку: 1 — вільно, більше — тісно, нескінченність — ніяк.
        /// Якщо дійти не можна, веде до найближчого досяжного місця. Список спільний: до наступного виклику.
        /// </summary>
        public static List<Vector2> Find(Vector2 from, Vector2 goal, float reach, Func<Vector2, float> priceOf)
        {
            for (int i = 0; i < price.Length; i++)
            {
                price[i] = 0f;
                passed[i] = float.MaxValue;
                isOpen[i] = false;
            }
            open.Clear();

            int start = CellAt(from), best = start;
            passed[start] = 0f;
            Open(start, start, goal);

            while (open.Count > 0)
            {
                int cell = TakeCheapest();
                if (total[cell] - passed[cell] < total[best] - passed[best]) best = cell; // звідси до цілі найближче
                if (Vector2.Distance(PointOf(best), goal) <= reach) break;                // дійшли

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int x = cell % Columns + dx, y = cell / Columns + dy;
                        if ((dx == 0 && dy == 0) || x < 0 || x >= Columns || y < 0 || y >= Rows) continue;

                        int next = y * Columns + x;
                        if (price[next] == 0f) price[next] = priceOf(PointOf(next));
                        float way = passed[cell] + Step * new Vector2(dx, dy).magnitude * price[next];
                        if (way >= passed[next]) continue; // туди вже є шлях не гірший
                        passed[next] = way;
                        Open(next, cell, goal);
                    }
                }
            }

            path.Clear();
            for (int cell = best; cell != start; cell = cameFrom[cell]) path.Add(PointOf(cell));
            return path;
        }

        private static void Open(int cell, int previous, Vector2 goal)
        {
            cameFrom[cell] = previous;
            total[cell] = passed[cell] + Vector2.Distance(PointOf(cell), goal);
            if (isOpen[cell]) return;
            isOpen[cell] = true;
            open.Add(cell);
        }

        private static int TakeCheapest()
        {
            int index = 0;
            for (int i = 1; i < open.Count; i++)
                if (total[open[i]] < total[open[index]]) index = i;

            int cell = open[index];
            open[index] = open[open.Count - 1];
            open.RemoveAt(open.Count - 1);
            isOpen[cell] = false;
            return cell;
        }

        private static int CellAt(Vector2 point)
        {
            int x = Mathf.RoundToInt((point.x + ArenaLayout.Width * 0.5f) / Step);
            int y = Mathf.RoundToInt((point.y + ArenaLayout.Height * 0.5f) / Step);
            return Mathf.Clamp(y, 0, Rows - 1) * Columns + Mathf.Clamp(x, 0, Columns - 1);
        }

        private static Vector2 PointOf(int cell) =>
            new Vector2(cell % Columns * Step - ArenaLayout.Width * 0.5f, cell / Columns * Step - ArenaLayout.Height * 0.5f);
    }
}
