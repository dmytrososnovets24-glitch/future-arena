using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Маленькі моделі для картинок інтерфейсу: енергокомірка, кубок, скриня, значки вкладок. Самі в гру не
    /// потрапляють — IconStudio фотографує їх у PNG. Y — угору, Z — до глядача, центр приблизно в нулі.
    /// </summary>
    public static class IconModels
    {
        private static readonly Vector2[] BoltShape =
        {
            new Vector2(0.10f, 0.40f), new Vector2(-0.22f, -0.06f), new Vector2(-0.03f, -0.06f),
            new Vector2(-0.10f, -0.40f), new Vector2(0.22f, 0.08f), new Vector2(0.03f, 0.08f)
        };

        /// <summary>Зірка з tips променями (контур для Prism).</summary>
        private static Vector2[] Star(int tips, float outer, float inner)
        {
            var points = new Vector2[tips * 2];
            for (int i = 0; i < points.Length; i++) // проти годинникової стрілки
                points[i] = Field.Direction(-i * 180f / tips) * (i % 2 == 0 ? outer : inner);
            return points;
        }

        /// <summary>Енергокомірка — валюта гри.</summary>
        public static void Battery(MeshKit k)
        {
            k.Push(0f, -0.82f, 0f);
            k.Use(Slot.SteelDark).Cylinder(0.50f, 0.50f, 0.17f, 40, 0.045f);
            k.Use(Slot.Gold).Cylinder(0.508f, 0.508f, 0.035f, 40, 0.008f, 0.075f);
            k.Use(Slot.Steel).Cylinder(0.455f, 0.455f, 0.08f, 40, 0.02f, 0.17f);
            k.Use(Slot.Paint).Cylinder(0.41f, 0.41f, 1.02f, 40, 0.02f, 0.24f);
            k.Use(Slot.Glow).Cylinder(0.435f, 0.435f, 0.09f, 40, 0.01f, 0.32f).Cylinder(0.435f, 0.435f, 0.09f, 40, 0.01f, 1.09f);
            k.Use(Slot.Steel).Cylinder(0.455f, 0.455f, 0.08f, 40, 0.02f, 1.25f);
            k.Use(Slot.SteelDark).Cylinder(0.50f, 0.44f, 0.16f, 40, 0.045f, 1.33f);
            k.Use(Slot.Rubber).Cylinder(0.27f, 0.27f, 0.03f, 28, 0.008f, 1.48f);
            k.Use(Slot.Gold).Cylinder(0.20f, 0.18f, 0.15f, 28, 0.035f, 1.49f);
            for (int i = 0; i < 8; i++) // ребра корпусу й гвинти кришок
            {
                k.Push(0f, 0f, 0f, 0f, i * 45f + 22.5f, 0f);
                k.Use(Slot.Steel).Block(0f, 0.22f, 0.425f, 0.13f, 0.07f, 0.13f, 0.07f, 1.06f, 0.02f);
                k.Use(Slot.SteelDark).Box(0f, 0.75f, 0.468f, 0.05f, 0.58f, 0.02f, 0.006f);
                k.Use(Slot.Gold).Stud(0f, 0.32f, 0.462f, 0.022f, 0.016f).Stud(0f, 1.17f, 0.462f, 0.022f, 0.016f);
                k.Use(Slot.Steel).Bolt(0f, 1.475f, 0.36f, 0.030f, 0.022f);
                k.Pop();
            }
            k.Pop();
            k.Push(0f, -0.07f, 0.44f);
            k.Use(Slot.Steel).Box(0f, 0f, 0f, 0.60f, 0.72f, 0.10f, 0.04f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0.02f, 0.48f, 0.60f, 0.10f, 0.03f);
            k.Use(Slot.SteelDark).Studs(0f, 0f, 0.048f, 0.52f, 0.64f, 0.022f);
            k.Use(Slot.Hot).Push(new Vector3(0f, 0f, 0.09f), Vector3.zero, Vector3.one * 0.68f).Prism(BoltShape, 0.08f, 0.012f).Pop();
            k.Pop();
        }

        /// <summary>Кубок.</summary>
        public static void Trophy(MeshKit k)
        {
            k.Push(0f, -0.86f, 0f);
            k.Use(Slot.SteelDark).Ngon(8, 0.52f, 0.46f, 0.18f, 0.04f, 22.5f);
            k.Use(Slot.Gold).Ngon(8, 0.455f, 0.44f, 0.035f, 0.01f, 22.5f, 0.17f);
            k.Use(Slot.Steel).Box(0f, 0.09f, 0.455f, 0.42f, 0.13f, 0.05f, 0.015f).Use(Slot.Paint).Box(0f, 0.09f, 0.475f, 0.34f, 0.08f, 0.05f, 0.012f);
            for (int i = 1; i < 8; i++) k.Push(0f, 0.09f, 0f, 0f, i * 45f, 0f).Use(Slot.Gold).Stud(-0.11f, 0f, 0.455f, 0.026f, 0.02f).Stud(0.11f, 0f, 0.455f, 0.026f, 0.02f).Use(Slot.Glow).Box(0f, 0f, 0.452f, 0.11f, 0.045f, 0.03f, 0.008f).Pop();
            k.Use(Slot.Gold).Lathe(new[]
            {
                new Vector2(0.34f, 0.18f), new Vector2(0.30f, 0.25f), new Vector2(0.13f, 0.33f), new Vector2(0.10f, 0.50f), new Vector2(0.17f, 0.60f),
                new Vector2(0.36f, 0.74f), new Vector2(0.49f, 0.98f), new Vector2(0.54f, 1.30f), new Vector2(0.60f, 1.56f), new Vector2(0.62f, 1.64f),
                new Vector2(0.56f, 1.66f), new Vector2(0.50f, 1.50f), new Vector2(0.42f, 1.10f), new Vector2(0.20f, 0.86f), new Vector2(0.01f, 0.82f)
            }, 36);
            k.Use(Slot.Orange).Lathe(new[] { new Vector2(0.505f, 1.02f), new Vector2(0.545f, 1.05f), new Vector2(0.550f, 1.10f), new Vector2(0.520f, 1.13f) }, 36);
            k.Use(Slot.Orange).Lathe(new[] { new Vector2(0.595f, 1.52f), new Vector2(0.630f, 1.54f), new Vector2(0.634f, 1.58f), new Vector2(0.612f, 1.60f) }, 36);
            for (int i = 0; i < 12; i++) k.Push(0f, 0f, 0f, 0f, i * 30f + 15f, 0f).Push(0f, 0.86f, 0.405f, 35f).Use(i % 2 == 0 ? Slot.Glow : Slot.PaintDark).Ngon(4, 0.050f, 0.038f, 0.03f, 0.008f).Pop().Pop(); // камінці
            foreach (float s in new[] { -1f, 1f })
            {
                k.Use(Slot.Gold).Push(0.70f * s, 1.22f, 0f, 90f).Torus(0.20f, 0.052f, 30, 12).Pop();
                k.Use(Slot.Orange).Push(0.58f * s, 1.38f, 0f, 0f, 0f, 40f * s).Box(0f, 0f, 0f, 0.10f, 0.13f, 0.13f, 0.025f).Pop().Push(0.52f * s, 1.05f, 0f, 0f, 0f, -30f * s).Box(0f, 0f, 0f, 0.10f, 0.12f, 0.12f, 0.025f).Pop();
                k.Use(Slot.Gold).Push(0.91f * s, 1.25f, 0f).Ball(0.045f, 12, 8).Pop();
            }
            k.Use(Slot.Hot).Push(0f, 1.34f, 0.56f, 12f).Prism(Star(5, 0.20f, 0.085f), 0.09f, 0.02f, 0.9f).Pop();
            k.Pop();
        }

        /// <summary>Досвід: шестикутна медаль із зіркою.</summary>
        public static void Medal(MeshKit k)
        {
            k.Push(0f, 0f, -0.12f, 90f);
            k.Use(Slot.Steel).Ngon(6, 0.90f, 0.84f, 0.22f, 0.06f, 0f);
            k.Use(Slot.Paint).Ngon(6, 0.76f, 0.72f, 0.09f, 0.03f, 0f, 0.20f);
            k.Use(Slot.PaintDark).Ngon(6, 0.60f, 0.58f, 0.03f, 0.01f, 0f, 0.28f);
            k.Use(Slot.Gold).Ngon(6, 0.93f, 0.93f, 0.05f, 0.015f, 0f, 0.045f);
            for (int i = 0; i < 6; i++) k.Push(0f, 0f, 0f, 0f, i * 60f, 0f).Use(Slot.Gold).Bolt(0f, 0.215f, 0.79f, 0.050f, 0.03f).Pop();
            k.Pop();
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = Field.Direction(i * 60f + 30f);
                k.Use(Slot.Glow).Push(d.x * 0.60f, d.y * 0.60f, 0.185f, 0f, 0f, -(i * 60f + 30f)).Box(0f, 0f, 0f, 0.42f, 0.055f, 0.03f, 0.008f).Pop();
            }
            k.Use(Slot.Gold).Push(0f, -0.02f, 0.27f).Prism(Star(5, 0.44f, 0.19f), 0.16f, 0.035f, 0.86f).Pop();
        }

        /// <summary>Кристали — рідкісна нагорода. Окремий матеріал: грані заломлюють світло.</summary>
        public static void Crystals(MeshKit k)
        {
            Shard(k, 0f, -0.72f, 0f, 0.36f, 1.55f, 4f);
            Shard(k, -0.38f, -0.70f, 0.10f, 0.25f, 0.98f, 26f);
            Shard(k, 0.40f, -0.70f, 0.08f, 0.27f, 1.10f, -22f);
            Shard(k, 0.12f, -0.72f, 0.34f, 0.19f, 0.62f, -9f);
        }

        private static void Shard(MeshKit k, float x, float y, float z, float radius, float height, float lean)
        {
            k.Push(x, y, z, 6f, 18f, lean);
            k.Use(Slot.Glow).Ngon(6, radius * 0.62f, radius, height * 0.22f, 0f).Ngon(6, radius, radius * 0.86f, height * 0.46f, 0f, 0f, height * 0.22f)
                .Ngon(6, radius * 0.86f, 0.012f, height * 0.32f, 0f, 0f, height * 0.68f);
            k.Pop();
        }

        /// <summary>Скриня: одна модель, чотири палітри.</summary>
        public static void Chest(MeshKit k) => Chest(k, false);

        /// <summary>Та сама скриня з відкинутою кришкою: усередині сяйво, комірки й злитки.</summary>
        public static void ChestOpen(MeshKit k) => Chest(k, true);

        private static void Chest(MeshKit k, bool open)
        {
            k.Push(0f, -0.60f, 0f);
            // Корпус: піддон, фарбовані борти, пояс.
            k.Use(Slot.SteelDark).Block(0f, 0f, 0f, 1.52f, 0.98f, 1.60f, 1.06f, 0.12f, 0.03f);
            k.Use(Slot.Paint).Block(0f, 0.10f, 0f, 1.50f, 0.96f, 1.60f, 1.06f, 0.50f, 0.05f);
            k.Use(Slot.Steel).Box(0f, 0.575f, 0f, 1.62f, 0.05f, 1.08f, 0.015f);
            foreach (float side in new[] { 0f, 90f, 180f, 270f })
            {
                bool wide = side % 180f == 0f;
                float reach = wide ? 0.525f : 0.795f, width = wide ? 0.98f : 0.50f;
                k.Push(0f, 0f, 0f, 0f, side, 0f).Push(0f, 0.33f, reach, 6f);
                k.Use(Slot.PaintDark).Box(0f, 0f, 0f, width + 0.08f, 0.34f, 0.05f, 0.02f);
                k.Use(Slot.Rubber).Box(0f, 0f, 0.012f, width - 0.04f, 0.24f, 0.05f, 0.012f);
                if (wide)
                {
                    k.Greeble(0f, 0f, 0.034f, 0.50f, 0.20f, 20 + (int)side, 0.095f, 0.03f);
                    foreach (float sx in new[] { -1f, 1f }) k.Use(Slot.Glow).Box(0.385f * sx, 0f, 0.040f, 0.05f, 0.19f, 0.03f, 0.008f);
                }
                k.Use(Slot.Gold).Studs(0f, 0f, 0.024f, width + 0.02f, 0.29f, 0.018f);
                k.Pop();
                k.Push(0f, 0.115f, reach - 0.012f, 6f).Hazard(0f, 0f, 0f, width, 0.055f, wide ? 13 : 7, 0.02f).Pop();
                k.Pop();
            }
            if (open) Loot(k);
            else k.Use(Slot.Glow).Box(0f, 0.625f, 0f, 1.56f, 0.06f, 1.03f, 0f); // світло крізь щілину

            // Кришка обертається навколо петель на задньому краї.
            k.Push(0f, 0.655f, -0.53f, open ? -112f : 0f).Push(0f, -0.655f, 0.53f);
            k.Use(Slot.Paint).Block(0f, 0.66f, 0f, 1.66f, 1.12f, 1.30f, 0.70f, 0.42f, 0.07f);
            k.Use(Slot.SteelDark).Block(0f, 1.055f, 0f, 0.86f, 0.52f, 0.80f, 0.46f, 0.045f, 0.015f);
            k.Use(Slot.PaintLight).Block(0f, 1.08f, 0f, 0.70f, 0.36f, 0.62f, 0.28f, 0.05f, 0.02f);
            k.Push(0f, 1.128f, 0f, -90f).Use(Slot.SteelDark).Vent(0f, 0f, 0f, 0.42f, 0.18f, 4, 0.02f, 20f).Use(Slot.Gold).Studs(0f, 0f, -0.002f, 0.54f, 0.22f, 0.018f).Pop();
            foreach (float sz in new[] { -1f, 1f }) // похилі боки кришки: панель зі світлом
            {
                k.Push(0f, 0.87f, 0.455f * sz, sz > 0f ? -26.5f : 26.5f, sz > 0f ? 0f : 180f, 0f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    k.Use(Slot.PaintDark).Box(0.335f * sx, 0.02f, 0.004f, 0.24f, 0.27f, 0.035f, 0.014f);
                    k.Use(Slot.Glow).Box(0.335f * sx, 0.09f, 0.020f, 0.17f, 0.030f, 0.02f, 0.005f);
                    k.Use(Slot.SteelDark).Vent(0.335f * sx, -0.035f, 0.018f, 0.17f, 0.12f, 3, 0.018f, 20f);
                }
                k.Pop();
            }
            if (open) // спід кришки: підкладка, лампа, болти
            {
                k.Use(Slot.SteelDark).Box(0f, 0.655f, 0f, 1.44f, 0.03f, 0.92f, 0.01f);
                k.Use(Slot.PaintDark).Box(0f, 0.645f, 0f, 1.22f, 0.03f, 0.70f, 0.02f);
                k.Use(Slot.Steel).Box(0f, 0.632f, 0f, 0.90f, 0.03f, 0.10f, 0.01f);
                k.Use(Slot.Glow).Box(0f, 0.622f, 0f, 0.80f, 0.03f, 0.045f, 0.006f);
                k.Push(0f, 0.640f, 0f, 90f).Use(Slot.Gold).Studs(0f, 0f, 0f, 1.32f, 0.80f, 0.024f).Use(Slot.Steel).Studs(0f, 0f, 0f, 0.62f, 0.52f, 0.018f).Pop();
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Use(Slot.Steel).Block(0.60f * sx, 0.655f, 0f, 0.24f, 1.18f, 0.20f, 0.76f, 0.45f, 0.04f, -0.10f * sx);
                k.Use(Slot.Gold).Bolt(0.50f * sx, 1.105f, 0.26f, 0.030f, 0.02f).Bolt(0.50f * sx, 1.105f, -0.26f, 0.030f, 0.02f);
                k.Push(0.555f * sx, 0.87f, 0.492f, -26.5f).Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.10f, 0.26f, 0.03f, 0.010f).Use(Slot.Orange).Box(0f, 0.06f, 0.014f, 0.045f, 0.06f, 0.014f, 0.004f).Pop();
            }
            // Замок: шестигранник із кільцями й фіксаторами.
            k.Push(0f, 0.63f, 0.54f, 90f);
            k.Use(Slot.SteelDark).Ngon(6, 0.32f, 0.30f, 0.12f, 0.03f, 0f);
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 60f, 0f);
                k.Use(Slot.Steel).Block(0f, 0.02f, 0.285f, 0.11f, 0.10f, 0.09f, 0.08f, 0.125f, 0.02f);
                k.Use(Slot.SteelDark).Bolt(0f, 0.145f, 0.280f, 0.022f, 0.012f);
                k.Pop();
            }
            k.Use(Slot.Gold).Ngon(6, 0.235f, 0.215f, 0.07f, 0.02f, 0f, 0.11f);
            k.Use(Slot.Rubber).Ngon(6, 0.175f, 0.170f, 0.02f, 0.004f, 0f, 0.172f);
            k.Use(Slot.Glow).Ngon(6, 0.145f, 0.120f, 0.05f, 0.018f, 0f, 0.180f);
            k.Pop().Pop().Pop();

            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    // Кутовий стояк із гумовим буфером.
                    k.Use(Slot.Steel).Block(0.74f * sx, -0.02f, 0.47f * sz, 0.26f, 0.26f, 0.28f, 0.28f, 0.62f, 0.04f, 0.03f * sx, 0.03f * sz);
                    k.Use(Slot.Rubber).Block(0.74f * sx, -0.055f, 0.47f * sz, 0.30f, 0.30f, 0.29f, 0.29f, 0.10f, 0.03f, 0.003f * sx, 0.003f * sz);
                    k.Push(0.755f * sx, 0.33f, 0.625f * sz, sz > 0f ? 3f : -3f, sz > 0f ? 0f : 180f, 0f);
                    k.Use(Slot.PaintDark).Box(0f, 0.03f, 0f, 0.15f, 0.30f, 0.03f, 0.012f);
                    k.Use(Slot.Gold).Stud(0f, 0.13f, 0.012f, 0.026f, 0.018f).Stud(0f, -0.07f, 0.012f, 0.026f, 0.018f);
                    k.Use(Slot.Orange).Box(0f, 0.03f, 0.014f, 0.07f, 0.07f, 0.014f, 0.004f);
                    k.Pop();
                }
                // Ручка збоку на двох вушках.
                k.Push(0.86f * sx, 0.40f, 0f);
                foreach (float sz in new[] { -0.15f, 0.15f }) k.Use(Slot.Steel).Box(0f, 0.02f, sz, 0.10f, 0.10f, 0.07f, 0.015f);
                k.Use(Slot.Rubber).Tube(0.032f, 10, new Vector3(0.03f * sx, 0.02f, -0.15f), new Vector3(0.07f * sx, -0.12f, -0.12f), new Vector3(0.075f * sx, -0.15f, 0f), new Vector3(0.07f * sx, -0.12f, 0.12f), new Vector3(0.03f * sx, 0.02f, 0.15f));
                k.Pop();
                k.Push(0.52f * sx, 0.64f, -0.57f, 0f, 0f, 90f).Use(Slot.SteelDark).Cylinder(0.055f, 0.055f, 0.26f, 16, 0.012f, -0.13f).Use(Slot.Gold).Cylinder(0.030f, 0.030f, 0.30f, 12, 0.006f, -0.15f).Pop(); // петля
            }
            k.Pop();
        }

        /// <summary>Вміст відкритої скрині: сяйво з глибини, комірки й золоті злитки, що стирчать навсібіч.</summary>
        private static void Loot(MeshKit k)
        {
            // Борти: світло йде лише зсередини.
            k.Use(Slot.Steel);
            foreach (float side in new[] { -1f, 1f })
            {
                k.Box(0f, 0.62f, 0.49f * side, 1.58f, 0.07f, 0.09f, 0.015f);
                k.Box(0.755f * side, 0.62f, 0f, 0.09f, 0.07f, 0.90f, 0.015f);
            }
            k.Use(Slot.Glow).Box(0f, 0.595f, 0f, 1.42f, 0.02f, 0.88f, 0f);

            float[] xs = { -0.50f, -0.17f, 0.17f, 0.50f }, tilts = { 20f, -10f, 9f, -22f };
            for (int i = 0; i < xs.Length; i++)
            {
                k.Push(xs[i], 0.42f, -0.20f + i % 2 * 0.10f, 6f - i * 4f, i * 20f, tilts[i]);
                k.Use(Slot.PaintDark).Cylinder(0.148f, 0.148f, 0.62f, 24, 0.02f);
                k.Use(Slot.Glow).Cylinder(0.158f, 0.158f, 0.05f, 24, 0.01f, 0.46f).Cylinder(0.158f, 0.158f, 0.03f, 24, 0.008f, 0.30f);
                for (int j = 0; j < 6; j++) k.Push(0f, 0f, 0f, 0f, j * 60f, 0f).Use(Slot.Steel).Box(0f, 0.36f, 0.152f, 0.045f, 0.44f, 0.03f, 0.008f).Pop();
                k.Use(Slot.Steel).Cylinder(0.172f, 0.145f, 0.08f, 24, 0.015f, 0.58f);
                k.Use(Slot.Rubber).Cylinder(0.095f, 0.095f, 0.02f, 16, 0.004f, 0.655f);
                k.Use(Slot.Gold).Cylinder(0.075f, 0.065f, 0.07f, 16, 0.01f, 0.66f);
                k.Pop();
            }
            Ingot(k, -0.46f, 0.60f, 0.24f, 14f, 24f, 6f);
            Ingot(k, 0.44f, 0.60f, 0.24f, 14f, -22f, -6f);
            Ingot(k, -0.02f, 0.60f, 0.22f, 10f, 4f, 0f);
            Ingot(k, 0.20f, 0.72f, 0.20f, 20f, 48f, 10f);
        }

        private static void Ingot(MeshKit k, float x, float y, float z, float pitch, float turn, float roll)
        {
            k.Push(x, y, z, pitch, turn, roll);
            k.Use(Slot.Gold).Block(0f, 0f, 0f, 0.46f, 0.22f, 0.36f, 0.14f, 0.15f, 0.025f);
            k.Use(Slot.Orange).Box(0f, 0.150f, 0f, 0.27f, 0.012f, 0.085f, 0.004f); // клеймо
            k.Use(Slot.Gold).Ngon(6, 0.032f, 0.028f, 0.012f, 0.003f, 0f, 0.154f);
            k.Pop();
        }

        // ---------- Значки вкладок ----------

        /// <summary>«Сюжет»: плитка карти з маршрутом і міткою.</summary>
        public static void Story(MeshKit k)
        {
            k.Push(0f, -0.72f, 0f);
            k.Use(Slot.SteelDark).Ngon(6, 1.0f, 0.96f, 0.16f, 0.04f, 30f);
            k.Use(Slot.Paint).Ngon(6, 1.015f, 1.01f, 0.045f, 0.012f, 30f, 0.055f);
            k.Use(Slot.FloorC).Ngon(6, 0.88f, 0.86f, 0.06f, 0.02f, 30f, 0.15f);
            for (int i = 0; i < 6; i++) k.Push(0f, 0f, 0f, 0f, i * 60f + 30f, 0f).Use(Slot.Gold).Bolt(0f, 0.158f, 0.915f, 0.036f, 0.022f).Pop();
            for (int i = 0; i < 3; i++) k.Push(0f, 0.208f, 0f, 0f, i * 60f, 0f).Use(Slot.FloorB).Box(0f, 0f, 0f, 1.46f, 0.012f, 0.022f, 0f).Pop();          // сітка карти
            k.Use(Slot.Gold).Tube(0.020f, 8, new Vector3(-0.56f, 0.235f, 0.26f), new Vector3(-0.32f, 0.235f, 0.42f), new Vector3(0.02f, 0.235f, 0.46f), new Vector3(0.36f, 0.235f, 0.36f), new Vector3(0.56f, 0.235f, 0.10f)); // маршрут
            foreach (float s in new[] { -1f, 1f }) k.Use(Slot.Steel).Block(0.46f * s, 0.20f, -0.34f, 0.22f, 0.20f, 0.14f, 0.13f, 0.20f, 0.025f).Use(Slot.Glow).Box(0.46f * s, 0.29f, -0.255f, 0.09f, 0.03f, 0.03f, 0.005f); // вежі
            k.Use(Slot.Glow);
            foreach (Vector3 p in new[] { new Vector3(-0.56f, 0.23f, 0.26f), new Vector3(-0.32f, 0.23f, 0.42f), new Vector3(0.36f, 0.23f, 0.36f), new Vector3(0.56f, 0.23f, 0.10f) })
                k.Push(p).Cylinder(0.07f, 0.06f, 0.05f, 14, 0.01f).Pop();
            k.Push(0f, 0.24f, 0f);
            k.Use(Slot.Orange).Lathe(new[] { new Vector2(0.01f, 0f), new Vector2(0.20f, 0.42f), new Vector2(0.37f, 0.78f), new Vector2(0.40f, 1.00f), new Vector2(0.30f, 1.24f), new Vector2(0.12f, 1.36f), new Vector2(0.01f, 1.38f) }, 30);
            k.Push(0f, 0.98f, 0.30f, 84f);
            k.Use(Slot.Steel).Cylinder(0.27f, 0.25f, 0.06f, 30, 0.015f);
            k.Use(Slot.White).Cylinder(0.22f, 0.20f, 0.10f, 26, 0.02f);
            k.Use(Slot.Paint).Cylinder(0.12f, 0.10f, 0.05f, 20, 0.015f, 0.09f);
            k.Pop().Pop().Pop();
        }

        /// <summary>«Карти»: дві картки віялом.</summary>
        public static void Cards(MeshKit k)
        {
            Card(k, -0.30f, 0f, -0.14f, 13f, Slot.Extra);
            Card(k, 0.26f, -0.04f, 0.10f, -11f, Slot.Paint);
        }

        private static void Card(MeshKit k, float x, float y, float z, float turn, Slot color)
        {
            k.Push(x, y, z, 0f, 0f, turn);
            k.Use(Slot.White).Box(0f, 0f, 0f, 1.00f, 1.42f, 0.10f, 0.045f);
            k.Use(color).Box(0f, 0f, 0.05f, 0.84f, 1.26f, 0.05f, 0.02f);
            k.Push(0f, 0.08f, 0.07f, 90f);
            k.Use(Slot.SteelDark).Ngon(6, 0.36f, 0.34f, 0.04f, 0.012f);
            k.Use(Slot.Glow).Ngon(6, 0.23f, 0.19f, 0.05f, 0.015f, 0f, 0.03f);
            k.Pop();
            k.Use(Slot.White).Box(0f, -0.46f, 0.08f, 0.54f, 0.09f, 0.03f, 0.01f);
            k.Use(Slot.Gold).Studs(0f, 0f, 0.072f, 0.72f, 1.14f, 0.034f);
            k.Use(Slot.SteelDark).Box(0f, 0.49f, 0.076f, 0.44f, 0.05f, 0.02f, 0.006f).Box(0f, -0.35f, 0.076f, 0.34f, 0.035f, 0.02f, 0.006f);
            k.Pop();
        }

        /// <summary>«Бій»: схрещені енергомечі.</summary>
        public static void Swords(MeshKit k)
        {
            foreach (float s in new[] { 1f, -1f })
            {
                k.Push(0.06f * s, -0.02f, 0.10f * s, 0f, 0f, 45f * s);
                k.Push(0f, -0.52f, 0f);
                k.Use(Slot.Steel).Prism(new[] { new Vector2(-0.13f, 0f), new Vector2(0.13f, 0f), new Vector2(0.13f, 1.26f), new Vector2(0f, 1.50f), new Vector2(-0.13f, 1.26f) }, 0.10f, 0.035f);
                k.Use(Slot.Glow).Prism(new[] { new Vector2(-0.035f, 0.08f), new Vector2(0.035f, 0.08f), new Vector2(0.035f, 1.18f), new Vector2(0f, 1.30f), new Vector2(-0.035f, 1.18f) }, 0.13f, 0.008f);
                k.Use(Slot.Gold).Box(0f, -0.05f, 0f, 0.62f, 0.13f, 0.20f, 0.035f);
                foreach (float e in new[] { -1f, 1f }) k.Use(Slot.Gold).Block(0.30f * e, -0.10f, 0f, 0.10f, 0.22f, 0.07f, 0.16f, 0.20f, 0.02f, 0.03f * e).Use(Slot.Steel).Stud(0.19f * e, -0.05f, 0.10f, 0.032f, 0.02f);
                k.Use(Slot.SteelDark).Box(0f, -0.05f, 0f, 0.17f, 0.17f, 0.24f, 0.03f).Use(Slot.Glow).Push(0f, -0.05f, 0.12f, 90f).Ngon(6, 0.050f, 0.040f, 0.03f, 0.008f).Pop();
                k.Use(Slot.Rubber).Box(0f, -0.28f, 0f, 0.12f, 0.38f, 0.12f, 0.03f);
                for (int i = 0; i < 4; i++) k.Use(Slot.SteelDark).Box(0f, -0.16f - i * 0.085f, 0f, 0.145f, 0.035f, 0.145f, 0.012f); // обмотка
                k.Use(Slot.Gold).Push(0f, -0.52f, 0f).Ball(0.12f, 18, 10).Pop();
                k.Pop().Pop();
            }
        }

        /// <summary>«Квести»: планшет із виконаними пунктами.</summary>
        public static void Quests(MeshKit k)
        {
            k.Use(Slot.Paint).Box(0f, -0.06f, 0f, 1.24f, 1.60f, 0.14f, 0.06f);
            k.Use(Slot.White).Box(0f, -0.10f, 0.07f, 1.02f, 1.34f, 0.05f, 0.02f);
            k.Use(Slot.Steel).Box(0f, 0.72f, 0.09f, 0.56f, 0.24f, 0.16f, 0.05f);
            k.Use(Slot.SteelDark).Box(0f, 0.69f, 0.17f, 0.40f, 0.07f, 0.04f, 0.012f).Use(Slot.Gold).Studs(0f, 0.74f, 0.17f, 0.44f, 0.10f, 0.022f);
            foreach (float sx in new[] { -1f, 1f }) // гумові кути планшета
                foreach (float y in new[] { -0.80f, 0.68f }) k.Use(Slot.SteelDark).Box(0.57f * sx, y, 0f, 0.20f, 0.20f, 0.18f, 0.04f).Use(Slot.Gold).Stud(0.585f * sx, y, 0.09f, 0.026f, 0.016f);
            k.Use(Slot.Gold).Push(0f, 0.86f, 0.09f, 90f).Torus(0.10f, 0.035f, 20, 8).Pop();
            for (int i = 0; i < 3; i++)
            {
                float y = 0.32f - i * 0.40f;
                // Глядач бачить модель спереду, тож його «ліворуч» — це +X.
                k.Use(Slot.PaintDark).Box(-0.13f, y, 0.11f, 0.56f, 0.10f, 0.03f, 0.01f);
                k.Use(Slot.Steel).Box(0.33f, y, 0.10f, 0.25f, 0.25f, 0.03f, 0.02f).Use(Slot.White).Box(0.33f, y, 0.108f, 0.18f, 0.18f, 0.03f, 0.012f);
                k.Push(0.33f, y, 0.13f);
                if (i < 2) // галочка: коротка й довга риски
                {
                    k.Use(Slot.Orange).Push(0.070f, -0.020f, 0f, 0f, 0f, 48f).Box(0f, 0f, 0f, 0.15f, 0.065f, 0.05f, 0.012f).Pop();
                    k.Push(-0.055f, 0.045f, 0f, 0f, 0f, -52f).Box(0f, 0f, 0f, 0.30f, 0.065f, 0.05f, 0.012f).Pop();
                }
                k.Pop();
            }
        }
    }
}
