using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Оформлення арени з плиток Kenney Medieval RTS: ліс навколо, трава, піщані береги, річка,
    /// дерев'яні мости, ґрунтові дороги та декор. Тільки вигляд — на логіку гри не впливає.
    /// </summary>
    public static class ArenaVisuals
    {
        // Номери плиток і об'єктів у пакеті Medieval RTS.
        private const int TileGrass = 57;
        private const int TileForest = 48;
        private const int TileSand = 1;
        private const int TileWater = 27;
        private const int TilePlanks = 55;
        private const int TileRoad = 8; // вертикальна ґрунтова дорога на прозорому фоні

        private static readonly int[] Trees = { 1, 2, 3, 21 };
        private const int RockSmall = 6;
        private const int RockBig = 7;
        private const int Bush = 12;
        private const int BushBerries = 19;

        /// <summary>Точки маршруту дороги: від фортеці гравця до фортеці ворога.</summary>
        public static Vector2[] LanePoints(LaneSide side)
        {
            float x = side == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float bank = ArenaLayout.RiverHalfHeight + 0.5f;
            return new[]
            {
                new Vector2(0f, -ArenaLayout.FortressY),
                new Vector2(x, -ArenaLayout.SideTowerY),
                new Vector2(x, -bank),
                new Vector2(x, bank),
                new Vector2(x, ArenaLayout.SideTowerY),
                new Vector2(0f, ArenaLayout.FortressY),
            };
        }

        public static void Build(Transform parent)
        {
            var root = new GameObject("Visuals").transform;
            root.SetParent(parent, false);

            float w = ArenaLayout.Width;
            float h = ArenaLayout.Height;
            float r = ArenaLayout.RiverHalfHeight;

            // Ліс навколо арени (видно по боках екрана).
            SceneBuilder.CreateTiled("Forest", root, ArtLibrary.Tile(TileForest), new Vector2(0f, -3f),
                new Vector2(48f, 60f), SceneBuilder.OrderForestLayer);

            // Темна облямівка й трава поля.
            SceneBuilder.CreateRect("Edge", root, Vector2.zero, new Vector2(w + 0.5f, h + 0.5f),
                new Color(0.1f, 0.3f, 0.15f, 0.8f), SceneBuilder.OrderGroundLayer - 1);
            SceneBuilder.CreateTiled("Grass", root, ArtLibrary.Tile(TileGrass), Vector2.zero,
                new Vector2(w, h), SceneBuilder.OrderGroundLayer);

            // Річка з піщаними берегами.
            SceneBuilder.CreateTiled("Banks", root, ArtLibrary.Tile(TileSand), Vector2.zero,
                new Vector2(w, r * 2f + 0.7f), SceneBuilder.OrderBankLayer, 0.5f);
            SceneBuilder.CreateTiled("River", root, ArtLibrary.Tile(TileWater), Vector2.zero,
                new Vector2(w, r * 2f), SceneBuilder.OrderRiverLayer);

            foreach (float x in ArenaLayout.BridgeXs)
            {
                SceneBuilder.CreateTiled($"Bridge_{(x < 0f ? "Left" : "Right")}", root, ArtLibrary.Tile(TilePlanks),
                    new Vector2(x, 0f), new Vector2(ArenaLayout.BridgeHalfWidth * 2f + 0.2f, r * 2f + 1f),
                    SceneBuilder.OrderBridgeLayer, 0.65f);
            }

            BuildRoads(root);
            BuildDecor(root);
        }

        /// <summary>Ґрунтові дороги вздовж маршрутів (під річкою їх перекривають мости).</summary>
        private static void BuildRoads(Transform root)
        {
            const float tileScale = 1.7f; // ширина дороги ≈ 1.6 одиниці
            Sprite road = ArtLibrary.Tile(TileRoad);

            foreach (LaneSide side in new[] { LaneSide.Left, LaneSide.Right })
            {
                Vector2[] points = LanePoints(side);
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 a = points[i - 1];
                    Vector2 b = points[i];
                    Vector2 delta = b - a;
                    float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f; // плитка вертикальна
                    SceneBuilder.CreateTiled($"Road_{side}_{i}", root, road, (a + b) * 0.5f,
                        new Vector2(2f * tileScale, delta.magnitude + 1.2f), SceneBuilder.OrderRoadLayer, tileScale, angle);
                }
            }
        }

        /// <summary>Дерева й каміння по краях поля та трохи кущів у центрі (лише для краси).</summary>
        private static void BuildDecor(Transform root)
        {
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            var random = new System.Random(7); // фіксоване зерно — однаковий вигляд при кожному збиранні

            float edge = ArenaLayout.Width * 0.5f;
            float[] treeRows = { -15f, -13.2f, -11.4f, -6.8f, -4.6f, -2.6f, 2.6f, 4.6f, 6.8f, 11.4f, 13.2f, 15f };
            int index = 0;
            foreach (float y in treeRows)
            foreach (float sign in new[] { -1f, 1f })
            {
                // Дерева вздовж бічних країв арени (і трохи за ними).
                float x = sign * (edge - 0.6f + (float)random.NextDouble() * 1.2f);
                Sprite tree = ArtLibrary.Environment(Trees[index++ % Trees.Length]);
                SceneBuilder.CreateSprite("Tree", decor, tree, new Vector2(x, y + (float)random.NextDouble() * 0.6f),
                    2.4f + (float)random.NextDouble() * 0.6f, SceneBuilder.OrderDecorLayer + Mathf.RoundToInt(-y));
            }

            // Каміння й кущі (дзеркально для обох половин, щоб поле було симетричним).
            var items = new (int sprite, Vector2 pos, float scale)[]
            {
                (RockBig, new Vector2(-7.6f, 8.4f), 2f),
                (RockSmall, new Vector2(7.7f, 7.4f), 2.4f),
                (Bush, new Vector2(-2.4f, 5.6f), 2.2f),
                (BushBerries, new Vector2(2.6f, 6.6f), 2.2f),
                (RockSmall, new Vector2(0f, 3.4f), 2f),
                (Bush, new Vector2(-7.8f, 2.6f), 2f),
                (BushBerries, new Vector2(7.6f, 3.4f), 2f),
            };
            foreach (var item in items)
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector2 position = new Vector2(item.pos.x * sign, item.pos.y * sign);
                SceneBuilder.CreateSprite("Decor", decor, ArtLibrary.Environment(item.sprite), position,
                    item.scale, SceneBuilder.OrderDecorLayer, sign < 0f);
            }
        }
    }
}
