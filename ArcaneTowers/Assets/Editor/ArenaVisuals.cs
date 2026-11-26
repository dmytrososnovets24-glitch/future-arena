using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Оформлення арени з векторного набору CraftPix «Tower Defense» (вулканічний біом):
    /// плато з темним ґрунтом, ґрунтові дороги, лавова річка з дерев'яними мостами, скелі, кістки,
    /// тріщини з лавою і 2D-освітлення від лави. Тільки вигляд — на логіку гри не впливає.
    /// </summary>
    public static class ArenaVisuals
    {
        // Номери тайлів у наборі (Assets/Art/CraftPix/Volcano/Tiles).
        private const int TileGround = 13;
        private const int TileRoadVertical = 5;
        private const int TileLavaHorizontal = 19;
        private const int TileRockMound = 21;
        private const int TileCliff = 22;
        private const int TileLavaCracks = 25;
        private const int TileBones = 26;
        private const int TilePebbles = 27;
        private const int TilePebblesBig = 28;

        private static readonly Color LavaLight = new Color(1f, 0.55f, 0.2f);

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

            // Земля поза полем — темніша, щоб арена читалася як плато.
            SpriteRenderer outside = SceneBuilder.CreateTiled("OutsideGround", root, CraftPixLibrary.Tile(TileGround),
                new Vector2(0f, -3f), new Vector2(160f, 90f), SceneBuilder.OrderForestLayer); // з запасом — і для широкого екрана
            outside.color = new Color(0.55f, 0.5f, 0.48f);

            SceneBuilder.CreateTiled("Ground", root, CraftPixLibrary.Tile(TileGround), Vector2.zero,
                new Vector2(w, h), SceneBuilder.OrderGroundLayer);

            // Лавова річка й мости.
            SceneBuilder.CreateTiled("LavaRiver", root, CraftPixLibrary.Tile(TileLavaHorizontal), Vector2.zero,
                new Vector2(w + 6f, 3.2f), SceneBuilder.OrderRiverLayer, 1.6f);
            foreach (float x in ArenaLayout.BridgeXs)
            {
                SpriteRenderer bridge = SceneBuilder.CreateSprite($"Bridge_{(x < 0f ? "Left" : "Right")}", root,
                    CraftPixLibrary.Layer("bridge"), new Vector2(x, 0f), 3.9f, SceneBuilder.OrderBridgeLayer);
                bridge.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // дорога йде вертикально
            }

            BuildRoads(root);
            BuildEdges(root);
            BuildDecor(root);
            BuildLavaLights(root, w, r);
        }

        /// <summary>Ґрунтові дороги вздовж маршрутів (під лавою їх перекривають мости).</summary>
        private static void BuildRoads(Transform root)
        {
            const float tileScale = 1.15f;
            Sprite road = CraftPixLibrary.Tile(TileRoadVertical);

            foreach (LaneSide side in new[] { LaneSide.Left, LaneSide.Right })
            {
                Vector2[] points = LanePoints(side);
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 a = points[i - 1];
                    Vector2 b = points[i];
                    Vector2 delta = b - a;
                    float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f; // тайл вертикальний
                    SceneBuilder.CreateTiled($"Road_{side}_{i}", root, road, (a + b) * 0.5f,
                        new Vector2(2f * tileScale, delta.magnitude + 1.4f), SceneBuilder.OrderRoadLayer, tileScale, angle);
                }
            }
        }

        /// <summary>Скелі й обриви вздовж бічних країв плато та лавові потоки за його межами.</summary>
        private static void BuildEdges(Transform root)
        {
            var edges = new GameObject("Edges").transform;
            edges.SetParent(root, false);
            var random = new System.Random(11);
            float edge = ArenaLayout.Width * 0.5f;

            for (float y = -16f; y <= 16.5f; y += 3.1f)
            foreach (float sign in new[] { -1f, 1f })
            {
                bool cliff = random.NextDouble() < 0.6;
                // Цілі скелі з шарів набору (тайли-шпилі 23/24 — половинки для стикування, тут не підходять).
                Sprite sprite = CraftPixLibrary.Layer(cliff ? "decor_7" : "stone_6");
                float x = sign * (edge + 0.9f + (float)random.NextDouble() * 0.8f);
                float scale = cliff ? 1.4f + (float)random.NextDouble() * 0.4f : 1.5f + (float)random.NextDouble() * 0.4f;
                SceneBuilder.CreateSprite("EdgeRock", edges, sprite, new Vector2(x, y + (float)random.NextDouble()),
                    scale, SceneBuilder.OrderDecorLayer + 20 - Mathf.RoundToInt(y), sign > 0f && cliff);
            }

            // Великі лавові потоки в кутах за межами поля.
            SceneBuilder.CreateSprite("LavaFlow_L", edges, CraftPixLibrary.Layer("decor_1"), new Vector2(-12.5f, 9f), 2.2f,
                SceneBuilder.OrderForestLayer + 1);
            SceneBuilder.CreateSprite("LavaFlow_R", edges, CraftPixLibrary.Layer("decor_1"), new Vector2(12.5f, -10f), 2.2f,
                SceneBuilder.OrderForestLayer + 1, true);

            // Далі від арени (видно на широкому екрані): рідкі скелі, камені й лавові ями.
            string[] far = { "stone_6", "decor_7", "stone_5", "decor_6", "stone_4", "decor_3" };
            for (float y = -24f; y <= 18f; y += 4.5f)
            foreach (float sign in new[] { -1f, 1f })
            {
                float x = sign * (15f + (float)random.NextDouble() * 18f);
                string name = far[random.Next(far.Length)];
                SceneBuilder.CreateSprite("FarDecor", edges, CraftPixLibrary.Layer(name),
                    new Vector2(x, y + (float)random.NextDouble() * 2f), 1.6f + (float)random.NextDouble() * 0.8f,
                    SceneBuilder.OrderForestLayer + 2, random.NextDouble() < 0.5);
            }
        }

        /// <summary>Декор на полі (дзеркально для обох половин, щоб поле було симетричним).</summary>
        private static void BuildDecor(Transform root)
        {
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);

            var items = new (Sprite sprite, Vector2 pos, float scale)[]
            {
                (CraftPixLibrary.Layer("decor_6"), new Vector2(0f, 6.6f), 2.6f),        // лавова яма в центрі половини
                (CraftPixLibrary.Tile(TileBones), new Vector2(-2.4f, 4f), 1.6f),
                (CraftPixLibrary.Tile(TilePebbles), new Vector2(2.6f, 3.2f), 1.6f),
                (CraftPixLibrary.Tile(TileLavaCracks), new Vector2(-7.4f, 5.5f), 1.4f),
                (CraftPixLibrary.Layer("decor_4"), new Vector2(7.5f, 4.4f), 2.2f),
                (CraftPixLibrary.Layer("stone_5"), new Vector2(-7.6f, 13.6f), 2.8f),
                (CraftPixLibrary.Layer("stone_3"), new Vector2(2.8f, 11.2f), 2.6f),
                (CraftPixLibrary.Tile(TilePebblesBig), new Vector2(-2.6f, 9.6f), 1.5f),
                (CraftPixLibrary.Layer("decor_3"), new Vector2(7.4f, 13.4f), 2.4f),     // руїни будинку
                (CraftPixLibrary.Layer("decor_5"), new Vector2(-1.4f, 14.8f), 2.4f),
                (CraftPixLibrary.Tile(TileRockMound), new Vector2(-7.6f, 2f), 1.6f),
                (CraftPixLibrary.Tile(TileCliff), new Vector2(7.6f, 9.8f), 1.5f),
            };

            foreach (var item in items)
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector2 position = new Vector2(item.pos.x * sign, item.pos.y * sign);
                SceneBuilder.CreateSprite("Decor", decor, item.sprite, position, item.scale,
                    SceneBuilder.OrderDecorLayer, sign < 0f);
            }
        }

        /// <summary>Помаранчеве світло від лави: підсвічує землю, мости й персонажів поруч.</summary>
        private static void BuildLavaLights(Transform root, float width, float riverHalf)
        {
            var lights = new GameObject("LavaLights").transform;
            lights.SetParent(root, false);

            for (float x = -width * 0.5f; x <= width * 0.5f + 0.01f; x += 3f)
                CreatePointLight(lights, new Vector2(x, 0f), 3.6f, 0.9f);

            foreach (float sign in new[] { -1f, 1f })
            {
                CreatePointLight(lights, new Vector2(0f, 6.6f * sign), 2.6f, 0.8f);   // лавові ями
                CreatePointLight(lights, new Vector2(-7.4f * sign, 5.5f * sign), 1.6f, 0.6f);
                CreatePointLight(lights, new Vector2(7.5f * sign, 4.4f * sign), 1.6f, 0.6f);
            }
        }

        private static void CreatePointLight(Transform parent, Vector2 position, float radius, float intensity)
        {
            var go = new GameObject("LavaLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = LavaLight;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.2f;
            light.falloffIntensity = 0.6f;
        }
    }
}
