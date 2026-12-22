using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Споруди: захисна башта (поворотна турель зі спареною гарматою) і фортеця (бункер з чотирма бастіонами
    /// та кристалом-реактором). Бронеплити (Plate…) — окремі деталі: вони відвалюються, коли споруда пошкоджена.
    /// Ruin — руїна, що лишається після вибуху; до того вона вимкнена.
    /// </summary>
    public static class TowerModel
    {
        private static readonly float[] Sides = { -1f, 1f };

        // ================= Спільне: постамент і ствол =================

        /// <summary>Постамент: темна основа, світлова смуга в ніші, сталевий ярус, настил з окремих плит, анкери на кутах.</summary>
        private static void BuildFoundation(MeshKit k, int sides, float radius, float turn, float inner)
        {
            float slope = Mathf.Tan(Mathf.PI / sides), apothem = radius * Mathf.Cos(Mathf.PI / sides);
            k.Use(Slot.SteelDark).Ngon(sides, radius + 0.05f, radius, 0.10f, 0.025f, turn);
            k.Use(Slot.Rubber).Ngon(sides, radius - 0.11f, radius - 0.11f, 0.10f, 0f, turn, 0.08f);
            k.Use(Slot.Glow).Ngon(sides, radius - 0.085f, radius - 0.085f, 0.032f, 0f, turn, 0.115f);
            k.Use(Slot.Steel).Ngon(sides, radius - 0.03f, radius - 0.12f, 0.14f, 0.03f, turn, 0.16f);
            for (int i = 0; i < sides; i++)
            {
                // Кут: анкерний блок із золотою кришкою й болтами.
                k.Push(0f, 0f, 0f, 0f, turn + i * 360f / sides, 0f).Push(0f, 0f, radius - 0.13f);
                k.Use(Slot.SteelDark).Block(0f, 0.04f, 0f, 0.32f, 0.30f, 0.22f, 0.20f, 0.27f, 0.03f);
                k.Use(Slot.Gold).Block(0f, 0.30f, 0f, 0.20f, 0.18f, 0.13f, 0.12f, 0.07f, 0.02f);
                k.Use(Slot.Orange).Box(0f, 0.19f, 0.125f, 0.07f, 0.05f, 0.03f, 0.008f);
                k.Use(Slot.Steel).Bolt(0.105f, 0.302f, 0f, 0.018f, 0.014f).Bolt(-0.105f, 0.302f, 0f, 0.018f, 0.014f);
                k.Pop().Pop();

                // Сторона: дві плити настилу, скоби на світловій смузі, кабельний канал.
                k.Push(0f, 0f, 0f, 0f, turn + (i + 0.5f) * 360f / sides, 0f);
                float far = apothem - 0.17f, near = inner, gap = 0.035f, middle = 0.05f;
                foreach (float s in Sides)
                {
                    var shape = new[]
                    {
                        new Vector2(middle, near), new Vector2(near * slope - gap, near),
                        new Vector2(far * slope - gap - 0.10f, far - 0.02f), new Vector2(far * slope - gap - 0.16f, far), new Vector2(middle, far)
                    };
                    if (s < 0f)
                    {
                        System.Array.Reverse(shape);
                        for (int p = 0; p < shape.Length; p++) shape[p].x = -shape[p].x;
                    }
                    k.Use((i + (s > 0f ? 1 : 0)) % 3 == 0 ? Slot.PaintDark : Slot.Steel).Slab(shape, 0.295f, 0.035f, 0.010f);
                    k.Use(Slot.SteelDark).Bolt((far * slope - 0.24f) * s, 0.33f, far - 0.06f, 0.016f, 0.010f).Bolt(0.10f * s, 0.33f, far - 0.06f, 0.016f, 0.010f);

                    k.Push((far * slope * 0.55f) * s, 0.132f, apothem - 0.065f);
                    k.Use(Slot.Steel).Box(0f, 0f, 0f, 0.075f, 0.115f, 0.07f, 0.014f);
                    k.Use(Slot.SteelDark).Stud(0f, 0f, 0.035f, 0.016f, 0.010f);
                    k.Pop();
                }
                k.Use(Slot.Rubber).Box(0f, 0.305f, (near + far) * 0.5f, 0.075f, 0.02f, far - near, 0.004f);
                k.Use(Slot.Steel);
                for (float z = near + 0.05f; z < far - 0.02f; z += 0.075f) k.Box(0f, 0.316f, z, 0.070f, 0.012f, 0.030f, 0.003f);
                k.Hazard(0f, 0.232f, apothem - 0.055f, 0.30f, 0.07f, 5, 0.010f);
                k.Pop();
            }
        }

        /// <summary>Ствол енергогармати вздовж Z: scale — відносний розмір. Дуло — на відстані 1.</summary>
        private static void BuildBarrel(MeshKit k, float scale)
        {
            k.Push(Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one * scale);
            k.Use(Slot.Steel).Cylinder(0.098f, 0.080f, 0.74f, 22, 0.010f);
            k.Use(Slot.SteelDark).Cylinder(0.128f, 0.118f, 0.22f, 22, 0.018f, 0.00f);
            for (int i = 0; i < 8; i++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, i * 45f, 0f).Box(0f, 0.11f, 0.124f, 0.030f, 0.15f, 0.022f, 0.005f).Pop();
            for (int i = 0; i < 4; i++)
            {
                k.Use(Slot.Glow).Cylinder(0.108f, 0.108f, 0.032f, 22, 0.004f, 0.255f + i * 0.085f);
                k.Use(Slot.SteelDark).Cylinder(0.120f, 0.120f, 0.022f, 22, 0.005f, 0.296f + i * 0.085f);
            }
            for (int i = 0; i < 3; i++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, 60f + i * 120f, 0f).Box(0f, 0.44f, 0.120f, 0.034f, 0.44f, 0.026f, 0.006f).Pop();
            k.Use(Slot.SteelDark).Push(0f, 0.66f, 0f).Pipe(0.140f, 0.086f, 0.33f, 24, 0.018f, 0.27f).Pop();
            k.Use(Slot.Gold).Cylinder(0.148f, 0.148f, 0.040f, 24, 0.010f, 0.68f);
            k.Use(Slot.Steel).Cylinder(0.147f, 0.147f, 0.030f, 24, 0.008f, 0.925f);
            for (int i = 0; i < 6; i++) k.Use(Slot.Glow).Push(0f, 0f, 0f, 0f, 30f + i * 60f, 0f).Box(0f, 0.82f, 0.136f, 0.030f, 0.12f, 0.012f, 0.003f).Pop();
            k.Use(Slot.Glow).Cylinder(0.084f, 0.084f, 0.012f, 20, 0f, 0.72f);
            k.Pop();
        }

        /// <summary>Люк: кільце з болтами, кришка з ребром, ручка. Лежить на поверхні, Y — назовні.</summary>
        private static void Hatch(MeshKit k, float radius, Slot lid)
        {
            k.Use(Slot.SteelDark).Cylinder(radius, radius * 0.96f, 0.022f, 24, 0.006f);
            for (int i = 0; i < 8; i++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, i * 45f, 0f).Bolt(0f, 0.022f, radius * 0.86f, radius * 0.07f, 0.010f).Pop();
            k.Use(lid).Cylinder(radius * 0.72f, radius * 0.62f, 0.045f, 24, 0.012f);
            k.Use(Slot.Steel).Box(0f, 0.052f, 0f, radius * 0.80f, 0.018f, radius * 0.16f, 0.006f);
            k.Use(Slot.Steel).Tube(radius * 0.06f, 8, new Vector3(-radius * 0.26f, 0.045f, radius * 0.30f), new Vector3(-radius * 0.22f, 0.080f, radius * 0.34f), new Vector3(radius * 0.22f, 0.080f, radius * 0.34f), new Vector3(radius * 0.26f, 0.045f, radius * 0.30f));
        }

        /// <summary>Енергобатарея вздовж Z: корпус, золоті кільця, світне віконце.</summary>
        private static void Battery(MeshKit k, float radius, float length)
        {
            k.Push(0f, 0f, 0f, 90f);
            k.Use(Slot.SteelDark).Cylinder(radius * 0.94f, radius * 0.94f, length, 20, radius * 0.22f, -length * 0.5f);
            k.Use(Slot.Glow).Cylinder(radius * 0.98f, radius * 0.98f, length * 0.34f, 20, 0.002f, -length * 0.17f);
            foreach (float s in Sides) k.Use(Slot.Gold).Cylinder(radius * 1.10f, radius * 1.10f, length * 0.09f, 20, 0.006f, s * length * 0.25f - length * 0.045f);
            for (int i = 0; i < 4; i++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, 45f + i * 90f, 0f).Box(0f, 0f, radius, radius * 0.30f, length * 0.50f, radius * 0.18f, 0.004f).Pop();
            k.Pop();
        }

        // ================= Захисна башта =================

        public static ModelBuilder Side(string name)
        {
            var model = new ModelBuilder(name);
            BuildFoundation(model.Bone("Foundation", "", 0f, 0f, 0f), 6, 1.42f, 30f, 0.62f);
            BuildDrum(model.Bone("Drum", "", 0f, 0.32f, 0f));
            for (int i = 0; i < 6; i++) BuildButtress(model.Bone("Plate" + i, "", 0f, 0f, 0f, 0f, i * 60f, 0f), i);

            BuildTurret(model.Bone("Turret", "", 0f, 1.58f, 0f));
            BuildMantlet(model.Bone("Barrels", "Turret", 0f, 0.36f, 0.42f));
            foreach (string side in new[] { "L", "R" })
            {
                float s = side == "L" ? -1f : 1f;
                BuildBarrel(model.Bone("Barrel" + side, "Barrels", 0.19f * s, 0f, 0.14f), 1f);
                model.Point("Muzzle" + side, "Barrel" + side, 0f, 0f, 1.00f);
            }
            model.Point("Smoke0", "Turret", -0.30f, 0.50f, -0.35f);
            model.Point("Smoke1", "", 0.55f, 1.20f, 0.30f);

            BuildSideRuin(model.Bone("Ruin", "", 0f, 0f, 0f));
            return model;
        }

        /// <summary>Барабан: гранений корпус, між бронею — вікна реактора й труби, під бронею — механізми.</summary>
        private static void BuildDrum(MeshKit k)
        {
            k.Use(Slot.SteelDark).Ngon(12, 0.95f, 0.78f, 1.00f, 0.03f, 15f);
            k.Use(Slot.Steel).Ngon(12, 1.03f, 0.99f, 0.075f, 0.02f, 15f);
            k.Use(Slot.Rubber).Ngon(12, 0.93f, 0.92f, 0.05f, 0.012f, 15f, 0.17f);
            k.Use(Slot.Rubber).Ngon(12, 0.845f, 0.835f, 0.05f, 0.012f, 15f, 0.80f);
            for (int i = 0; i < 24; i++) k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, i * 15f, 0f).Bolt(0f, 0.075f, 0.95f, 0.020f, 0.014f).Pop();
            for (int i = 0; i < 6; i++)
            {
                // Під плитою: блок механізмів, шланги, аварійна лампа — їх видно, коли броня відпала.
                k.Push(0f, 0f, 0f, 0f, i * 60f, 0f);
                k.Push(0f, 0.50f, 0.855f, -10f).Greeble(0f, 0f, 0f, 0.36f, 0.66f, 30 + i, 0.11f, 0.06f).Pop();
                k.Use(Slot.Orange).Box(0f, 0.22f, 0.945f, 0.12f, 0.08f, 0.03f, 0.01f);
                foreach (float s in Sides) k.Hose(0.026f, Slot.Orange, new Vector3(0.10f * s, 0.10f, 0.97f), new Vector3(0.17f * s, 0.34f, 0.98f), new Vector3(0.13f * s, 0.66f, 0.90f), new Vector3(0.06f * s, 0.90f, 0.82f));
                k.Pop();

                // Вікно реактора: глибока рамка, ґратки, верхня лампа, лючок знизу.
                k.Push(0f, 0.53f, 0f, 0f, i * 60f + 30f, 0f).Push(0f, 0f, 0.845f, -10f);
                k.Use(Slot.Steel).Box(0f, 0.02f, 0f, 0.30f, 0.50f, 0.07f, 0.022f);
                k.Use(Slot.Rubber).Box(0f, 0.02f, 0.020f, 0.225f, 0.42f, 0.05f, 0.010f);
                k.Use(Slot.Glow).Box(0f, 0.02f, 0.030f, 0.185f, 0.37f, 0.04f, 0.006f);
                k.Use(Slot.SteelDark).Vent(0f, 0.02f, 0.054f, 0.205f, 0.40f, 5, 0.030f, 26f);
                k.Use(Slot.Steel).Studs(0f, 0.02f, 0.035f, 0.262f, 0.460f, 0.014f);
                k.Use(Slot.Orange).Box(0f, 0.325f, 0.012f, 0.10f, 0.035f, 0.03f, 0.008f);
                k.Use(Slot.SteelDark).Box(0f, -0.335f, 0.030f, 0.24f, 0.15f, 0.05f, 0.012f);
                k.Use(Slot.Steel).Vent(0f, -0.335f, 0.058f, 0.15f, 0.10f, 3, 0.012f, 20f);
                k.Pop();
                // Труби вздовж вікна.
                foreach (float s in Sides)
                {
                    k.Push(0f, 0f, 0f, 0f, 13.5f * s, 0f);
                    k.Use(Slot.Steel).Tube(0.022f, 10, new Vector3(0f, -0.46f, 0.985f), new Vector3(0f, -0.18f, 0.945f), new Vector3(0f, 0.42f, 0.845f));
                    foreach (float y in new[] { -0.26f, 0.06f, 0.34f }) k.Use(Slot.Gold).Push(0f, y, 0.905f - (y + 0.08f) * 0.165f, -10f).Cylinder(0.032f, 0.032f, 0.030f, 12, 0.006f, -0.015f).Pop();
                    k.Pop();
                }
                k.Pop();
            }
            // Погон: зубчастий вінець, світлове кільце, сталеве ложе турелі.
            k.Use(Slot.Steel).Cylinder(0.86f, 0.82f, 0.10f, 36, 0.022f, 0.98f);
            for (int i = 0; i < 18; i++) k.Use(i % 3 == 0 ? Slot.Gold : Slot.SteelDark).Push(0f, 0f, 0f, 0f, i * 20f, 0f).Box(0f, 1.03f, 0.845f, 0.11f, 0.075f, 0.06f, 0.014f).Pop();
            k.Use(Slot.Glow).Cylinder(0.73f, 0.73f, 0.05f, 36, 0f, 1.075f);
            k.Use(Slot.SteelDark).Cylinder(0.77f, 0.72f, 0.09f, 36, 0.020f, 1.125f);
        }

        /// <summary>Контрфорс із бронею: темний «хребет», похила плита з накладкою й номером, білий козирок, гідравліка.</summary>
        private static void BuildButtress(MeshKit k, int index)
        {
            k.Use(Slot.SteelDark).Side(0.30f, 0.025f, 0.82f, 0.36f, 1.28f, 0.36f, 1.28f, 0.46f, 1.03f, 1.18f, 0.94f, 1.28f, 0.76f, 1.28f);
            k.Push(0f, 0.80f, 1.155f, -19f);
            k.Use(Slot.Paint).Prism(new[] { new Vector2(-0.19f, -0.41f), new Vector2(0.19f, -0.41f), new Vector2(0.27f, -0.32f), new Vector2(0.27f, 0.08f), new Vector2(0.20f, 0.38f), new Vector2(-0.20f, 0.38f), new Vector2(-0.27f, 0.08f), new Vector2(-0.27f, -0.32f) }, 0.11f, 0.024f);
            k.Push(0f, -0.06f, 0.060f);
            k.Use(Slot.PaintDark).Prism(new[] { new Vector2(-0.13f, -0.25f), new Vector2(0.13f, -0.25f), new Vector2(0.17f, -0.20f), new Vector2(0.17f, 0.10f), new Vector2(0.11f, 0.18f), new Vector2(-0.11f, 0.18f), new Vector2(-0.17f, 0.10f), new Vector2(-0.17f, -0.20f) }, 0.030f, 0.010f);
            k.Use(Slot.White).Digits("0" + (index + 1), 0f, 0.03f, 0.018f, 0.13f, 0.008f);
            k.Hazard(0f, -0.185f, 0.016f, 0.22f, 0.055f, 5, 0.008f);
            k.Pop();
            k.Use(Slot.Steel).Studs(0f, -0.03f, 0.055f, 0.43f, 0.56f, 0.018f);
            k.Use(Slot.Glow).Box(0f, 0.245f, 0.058f, 0.20f, 0.030f, 0.014f, 0.004f);
            k.Pop();
            // Козирок і «черевик».
            k.Use(Slot.White).Side(0.42f, 0.028f, 0.72f, 1.25f, 1.03f, 1.20f, 1.10f, 1.25f, 0.98f, 1.36f, 0.74f, 1.38f);
            k.Use(Slot.Gold).Box(0f, 1.372f, 0.86f, 0.12f, 0.022f, 0.16f, 0.006f);
            k.Use(Slot.Steel).Side(0.46f, 0.020f, 1.14f, 0.335f, 1.36f, 0.335f, 1.36f, 0.40f, 1.27f, 0.49f, 1.14f, 0.49f);
            foreach (float s in Sides)
            {
                k.Use(Slot.SteelDark).Bolt(0.17f * s, 0.425f, 1.335f, 0.022f, 0.016f);
                k.Piston(new Vector3(0.235f * s, 0.40f, 1.20f), new Vector3(0.205f * s, 1.12f, 0.93f), 0.030f);
            }
        }

        private static void BuildTurret(MeshKit k)
        {
            k.Use(Slot.Rubber).Cylinder(0.62f, 0.62f, 0.05f, 32, 0.008f, -0.05f);
            k.Use(Slot.Steel).Cylinder(0.67f, 0.63f, 0.07f, 32, 0.016f);
            for (int i = 0; i < 16; i++) k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, i * 22.5f, 0f).Bolt(0f, 0.068f, 0.61f, 0.022f, 0.014f).Pop();

            // Серцевина за бічним контуром, зверху — окремі плити: лобова, дахова, кормова.
            k.Use(Slot.SteelDark).Side(0.80f, 0.045f, -0.66f, 0.05f, 0.42f, 0.05f, 0.54f, 0.17f, 0.46f, 0.48f, 0.12f, 0.64f, -0.44f, 0.62f, -0.70f, 0.42f);
            k.Push(0f, 0.590f, 0.285f, 25f).Use(Slot.Paint).Box(0f, 0f, 0f, 0.86f, 0.07f, 0.35f, 0.020f);
            foreach (float s in Sides) k.Use(Slot.Steel).Bolt(0.37f * s, 0.035f, 0.11f, 0.020f, 0.012f).Bolt(0.37f * s, 0.035f, -0.11f, 0.020f, 0.012f);
            k.Use(Slot.White).Box(0f, 0.034f, 0f, 0.16f, 0.022f, 0.27f, 0.006f);
            k.Pop();
            k.Use(Slot.Paint).Box(0f, 0.665f, -0.165f, 0.86f, 0.07f, 0.53f, 0.022f);
            k.Push(0f, 0.545f, -0.585f, -40f).Use(Slot.PaintDark).Box(0f, 0f, 0f, 0.82f, 0.06f, 0.34f, 0.018f).Pop();

            // Бойові борти: товста плита, накладка, світлова щілина, заклепки.
            foreach (float s in Sides)
            {
                k.Push(0.475f * s, 0.345f, -0.04f, 0f, 0f, 9f * s);
                k.Use(Slot.Paint).Side(0.16f, 0.034f, -0.62f, -0.27f, 0.42f, -0.27f, 0.60f, -0.10f, 0.50f, 0.19f, 0.12f, 0.31f, -0.46f, 0.29f, -0.72f, 0.06f);
                k.Push(0.086f * s, 0f, 0f);
                k.Use(Slot.PaintDark).Side(0.035f, 0.010f, -0.46f, -0.19f, 0.32f, -0.19f, 0.44f, -0.07f, 0.36f, 0.12f, 0.06f, 0.21f, -0.38f, 0.19f, -0.54f, 0.04f);
                k.Push(0.020f * s, 0f, 0f, 0f, 90f * s, 0f);
                k.Use(Slot.Rubber).Box(0.04f * s, 0.045f, 0f, 0.54f, 0.10f, 0.012f, 0.004f);
                k.Use(Slot.Glow).Box(0.04f * s, 0.045f, 0.005f, 0.48f, 0.050f, 0.014f, 0.004f);
                k.Use(Slot.White).Box(0.03f * s, -0.110f, 0f, 0.34f, 0.030f, 0.010f, 0.003f);
                k.Pop().Pop();
                k.Push(0.084f * s, 0f, 0f, 0f, 90f * s, 0f);
                foreach (var spot in new[] { new Vector2(-0.44f, -0.18f), new Vector2(0.56f, -0.20f), new Vector2(0.58f, 0.10f), new Vector2(-0.02f, 0.26f), new Vector2(-0.48f, 0.13f) })
                    k.Use(Slot.Steel).Stud(-spot.x * s, spot.y, 0f, 0.018f, 0.012f);
                k.Pop().Pop();

                // Вилка гармати зі шарніром.
                k.Push(0.355f * s, 0f, 0f).Use(Slot.Steel).Side(0.075f, 0.018f, 0.26f, 0.10f, 0.52f, 0.12f, 0.64f, 0.30f, 0.60f, 0.46f, 0.44f, 0.56f, 0.24f, 0.54f).Pop();
                k.Push(0.392f * s, 0.36f, 0.42f, 0f, 0f, -90f * s).Hub(0.095f, 0.050f, Slot.Gold, Slot.SteelDark, false, 6).Pop();

                // Батареї на кормі та шланги до гармат.
                k.Push(0.285f * s, 0.755f, -0.32f).Use(Slot.Steel).Box(0f, -0.045f, 0f, 0.13f, 0.05f, 0.30f, 0.012f);
                Battery(k, 0.078f, 0.40f);
                k.Pop();
                k.Hose(0.022f, Slot.Orange, new Vector3(0.285f * s, 0.750f, -0.13f), new Vector3(0.375f * s, 0.775f, 0.04f), new Vector3(0.345f * s, 0.670f, 0.30f), new Vector3(0.225f * s, 0.520f, 0.50f));

                // Вихлопи.
                k.Push(0.24f * s, 0.42f, -0.70f, -62f);
                k.Use(Slot.SteelDark).Pipe(0.070f, 0.050f, 0.20f, 18, 0.010f, 0.14f);
                k.Use(Slot.Gold).Cylinder(0.075f, 0.075f, 0.025f, 18, 0.006f, 0.13f);
                k.Use(Slot.Orange).Cylinder(0.048f, 0.048f, 0.01f, 16, 0f, 0.075f);
                k.Pop();
            }
            // Радіатор ззаду.
            k.Use(Slot.SteelDark).Block(0f, 0.08f, -0.715f, 0.66f, 0.18f, 0.56f, 0.14f, 0.30f, 0.030f, 0f, 0.03f);
            k.Use(Slot.Orange).Box(0f, 0.225f, -0.795f, 0.44f, 0.18f, 0.03f, 0.008f);
            for (int i = 0; i < 9; i++) k.Use(Slot.Steel).Box(-0.20f + i * 0.05f, 0.225f, -0.805f, 0.018f, 0.22f, 0.050f, 0.005f);

            // Дах: люк, прицільна голова з двома лінзами, антени.
            k.Push(0.15f, 0.698f, -0.06f);
            Hatch(k, 0.155f, Slot.White);
            k.Pop();
            k.Push(-0.20f, 0.700f, 0.02f);
            k.Use(Slot.SteelDark).Cylinder(0.125f, 0.105f, 0.075f, 24, 0.014f);
            k.Use(Slot.Paint).Side(0.21f, 0.022f, -0.14f, 0.075f, 0.12f, 0.075f, 0.16f, 0.12f, 0.14f, 0.23f, -0.04f, 0.27f, -0.15f, 0.22f);
            k.Use(Slot.White).Box(0f, 0.262f, -0.01f, 0.08f, 0.018f, 0.16f, 0.005f);
            k.Push(0.028f, 0.165f, 0.145f, 90f).Use(Slot.Steel).Cylinder(0.062f, 0.056f, 0.045f, 22, 0.008f).Use(Slot.Glass).Cylinder(0.044f, 0.040f, 0.052f, 20, 0.004f).Use(Slot.Glow).Cylinder(0.018f, 0.014f, 0.056f, 12, 0.002f).Pop();
            k.Push(-0.066f, 0.185f, 0.145f, 90f).Use(Slot.SteelDark).Cylinder(0.028f, 0.026f, 0.035f, 14, 0.005f).Use(Slot.Hot).Cylinder(0.016f, 0.014f, 0.040f, 12, 0.002f).Pop();
            k.Pop();
            k.Push(0.36f, 0.690f, -0.12f, -10f);
            k.Use(Slot.Steel).Cylinder(0.026f, 0.020f, 0.06f, 12, 0.006f);
            k.Use(Slot.Rubber).Cylinder(0.011f, 0.006f, 0.58f, 8, 0f, 0.05f);
            k.Use(Slot.Glow).Push(0f, 0.64f, 0f).Ball(0.026f, 12, 7).Pop();
            k.Pop();
            k.Push(-0.36f, 0.690f, -0.12f, -16f).Use(Slot.Steel).Cylinder(0.022f, 0.018f, 0.05f, 12, 0.006f).Use(Slot.Rubber).Cylinder(0.009f, 0.005f, 0.36f, 8, 0f, 0.04f).Pop();
        }

        private static void BuildMantlet(MeshKit k)
        {
            k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, 0f, 90f).Cylinder(0.17f, 0.17f, 0.62f, 26, 0.02f, -0.31f).Pop();
            // Маска гармати: гранований щит, козирок, далекомір між стволами.
            k.Use(Slot.Paint).Side(0.60f, 0.030f, -0.04f, -0.20f, 0.16f, -0.21f, 0.24f, -0.08f, 0.22f, 0.10f, 0.10f, 0.21f, -0.08f, 0.21f);
            k.Use(Slot.PaintLight).Push(0f, 0.165f, 0.155f, 47f).Box(0f, 0f, 0f, 0.46f, 0.025f, 0.10f, 0.008f).Pop();
            foreach (float s in Sides)
            {
                k.Push(0.19f * s, 0f, 0.20f, 90f);
                k.Use(Slot.Steel).Cylinder(0.158f, 0.146f, 0.075f, 24, 0.016f);
                k.Use(Slot.Rubber).Bellows(0.136f, 0.126f, 0.06f, 0.08f, 3, 0.08f, 22);
                for (int i = 0; i < 6; i++) k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, 30f + i * 60f, 0f).Bolt(0f, 0.072f, 0.142f, 0.011f, 0.010f).Pop();
                k.Pop();
            }
            k.Push(0f, 0.055f, 0.215f, 90f).Use(Slot.SteelDark).Cylinder(0.040f, 0.036f, 0.07f, 16, 0.006f).Use(Slot.Hot).Cylinder(0.024f, 0.022f, 0.076f, 14, 0.002f).Pop();
        }

        private static void BuildSideRuin(MeshKit k)
        {
            var random = new System.Random(5);
            // Нижня частина барабана з рваним краєм.
            for (int i = 0; i < 12; i++)
            {
                float height = 0.22f + (float)random.NextDouble() * 0.42f;
                k.Push(0f, 0.30f, 0f, 0f, i * 30f + 15f, 0f);
                k.Use(i % 3 == 0 ? Slot.PaintDark : Slot.SteelDark)
                    .Block(0f, 0f, 0.86f, 0.50f, 0.20f, 0.30f, 0.12f, height, 0.03f, ((float)random.NextDouble() - 0.5f) * 0.16f, -0.06f);
                k.Pop();
            }
            k.Use(Slot.Rubber).Cylinder(0.80f, 0.70f, 0.14f, 20, 0.03f, 0.30f);
            Rubble(k, random, 20, 0.15f, 1.30f, 0.30f, 0.34f);
            // Покручений ствол стирчить з купи.
            k.Push(0.25f, 0.42f, 0.10f, -38f, 35f, 0f);
            k.Use(Slot.Steel).Push(0f, 0f, 0f, 90f).Cylinder(0.10f, 0.085f, 0.70f, 16, 0.012f).Pop();
            k.Use(Slot.SteelDark).Push(0f, 0f, 0.62f, 90f).Pipe(0.135f, 0.08f, 0.28f, 16, 0.02f, 0.2f).Pop();
            k.Pop();
        }

        /// <summary>Уламки: повернуті як попало шматки броні й металу, кілька тліє.</summary>
        private static void Rubble(MeshKit k, System.Random random, int count, float inner, float outer, float height, float size)
        {
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Slot[] paints = { Slot.SteelDark, Slot.Steel, Slot.PaintDark, Slot.Rubber, Slot.SteelDark, Slot.Paint };
            for (int i = 0; i < count; i++)
            {
                float distance = R(inner, outer), angle = R(0f, 360f), s = size * R(0.45f, 1.1f);
                k.Push(Mathf.Sin(angle) * distance, Mathf.Lerp(height, 0.06f, distance / outer) + R(0f, 0.12f), Mathf.Cos(angle) * distance,
                    R(-40f, 40f), R(0f, 360f), R(-40f, 40f));
                k.Use(paints[random.Next(paints.Length)]).Block(0f, -s * 0.2f, 0f, s, s * R(0.6f, 1.2f), s * R(0.4f, 0.9f), s * R(0.4f, 0.9f), s * R(0.3f, 0.6f), 0.025f, s * R(-0.2f, 0.2f));
                k.Pop();
            }
            for (int i = 0; i < 7; i++) // жар між уламками
            {
                float distance = R(inner, outer * 0.75f), angle = R(0f, 360f);
                k.Push(Mathf.Sin(angle) * distance, height * 0.75f, Mathf.Cos(angle) * distance, R(-30f, 30f), R(0f, 360f), R(-30f, 30f));
                k.Use(Slot.Hot).Box(0f, 0f, 0f, 0.10f, 0.05f, 0.03f, 0.01f);
                k.Pop();
            }
        }

        // ================= Фортеця =================

        public static ModelBuilder Fortress(string name, Material crystal)
        {
            var model = new ModelBuilder(name);
            BuildFoundation(model.Bone("Foundation", "", 0f, 0f, 0f), 8, 2.30f, 22.5f, 1.30f);
            BuildBunker(model.Bone("Bunker", "", 0f, 0.32f, 0f));

            for (int i = 0; i < 4; i++) // чотири бастіони по діагоналях
            {
                float angle = 45f + i * 90f;
                BuildBastion(model.Bone("Bastion" + i, "", 0f, 0f, 0f, 0f, angle, 0f).Push(0f, 0.30f, 1.66f), i);
                BuildBastionArmor(model.Bone("Plate" + i, "", 0f, 0f, 0f, 0f, angle, 0f).Push(0f, 0.42f, 1.66f), i);
                BuildCannon(model.Bone("Cannon" + i, "", Mathf.Sin(angle * Mathf.Deg2Rad) * 1.66f, 1.58f, Mathf.Cos(angle * Mathf.Deg2Rad) * 1.66f));
                for (int b = 0; b < 2; b++)
                {
                    BuildBarrel(model.Bone($"Barrel{i}{b}", "Cannon" + i, b == 0 ? -0.135f : 0.135f, 0.20f, 0.26f), 0.72f);
                    model.Point($"Muzzle{i}{b}", $"Barrel{i}{b}", 0f, 0f, 0.72f);
                }
            }
            for (int i = 1; i < 4; i++) BuildBarricade(model.Bone("Plate" + (i + 3), "", 0f, 0f, 0f, 0f, i * 90f, 0f)); // спереду — брама

            BuildCrystal(model.Bone("Crystal", "", 0f, 2.98f, 0f, 0f, 0f, 0f, crystal));
            BuildRing(model.Bone("Ring0", "", 0f, 2.98f, 0f), 0.98f, 0.045f);
            BuildRing(model.Bone("Ring1", "", 0f, 2.98f, 0f), 0.78f, 0.035f);
            model.Point("Smoke0", "", -0.75f, 1.75f, -0.55f);
            model.Point("Smoke1", "", 0.80f, 1.70f, 0.45f);
            BuildFortressRuin(model.Bone("Ruin", "", 0f, 0f, 0f));
            return model;
        }

        private static void BuildBunker(MeshKit k)
        {
            k.Use(Slot.SteelDark).Ngon(8, 1.60f, 1.38f, 1.20f, 0.05f, 22.5f);
            k.Use(Slot.Steel).Ngon(8, 1.74f, 1.68f, 0.12f, 0.03f, 22.5f);
            k.Use(Slot.Rubber).Ngon(8, 1.60f, 1.59f, 0.05f, 0.012f, 22.5f, 0.12f);
            BuildGate(k);

            for (int i = 1; i < 4; i++) // задня й бічні стіни
            {
                k.Push(0f, 0.60f, 0f, 0f, i * 90f, 0f).Push(0f, 0f, 1.375f, -10.5f);
                // Три високі вікна в спільній рамі.
                k.Use(Slot.Steel).Box(0f, 0.12f, 0f, 0.86f, 0.56f, 0.09f, 0.028f);
                k.Use(Slot.Steel).Studs(0f, 0.12f, 0.045f, 0.79f, 0.49f, 0.018f);
                foreach (float x in new[] { -0.245f, 0f, 0.245f })
                {
                    k.Use(Slot.Rubber).Box(x, 0.12f, 0.024f, 0.205f, 0.42f, 0.07f, 0.012f);
                    k.Use(Slot.Glow).Box(x, 0.12f, 0.036f, 0.165f, 0.37f, 0.06f, 0.006f);
                    k.Use(Slot.SteelDark).Vent(x, 0.12f, 0.070f, 0.180f, 0.40f, 5, 0.030f, 26f);
                }
                k.Use(Slot.PaintDark).Box(0f, 0.475f, 0.035f, 0.92f, 0.09f, 0.14f, 0.025f);
                k.Use(Slot.Orange).Box(-0.30f, 0.475f, 0.108f, 0.09f, 0.030f, 0.012f, 0.004f).Box(0.30f, 0.475f, 0.108f, 0.09f, 0.030f, 0.012f, 0.004f);
                k.Use(Slot.White).Box(0f, 0.475f, 0.108f, 0.30f, 0.026f, 0.010f, 0.003f);
                k.Pop();
                // Труби під вікнами.
                foreach (float y in new[] { -0.33f, -0.25f })
                    k.Use(y < -0.3f ? Slot.Steel : Slot.Orange).Push(0f, y, 1.475f, 0f, 0f, 90f).Cylinder(0.032f, 0.032f, 1.06f, 12, 0.008f, -0.53f).Pop();
                foreach (float x in new[] { -0.36f, 0f, 0.36f }) k.Use(Slot.SteelDark).Box(x, -0.29f, 1.475f, 0.06f, 0.19f, 0.10f, 0.014f);
                k.Pop();
            }

            // Дах: скошені плити по колу, білий бортик, лампи.
            k.Use(Slot.SteelDark).Ngon(8, 1.50f, 1.20f, 0.20f, 0.04f, 22.5f, 1.19f);
            for (int i = 0; i < 8; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 45f, 0f);
                k.Push(0f, 1.305f, 1.262f, 35.5f);
                k.Use(Slot.Paint).Slab(new[] { new Vector2(-0.415f, -0.165f), new Vector2(0.415f, -0.165f), new Vector2(0.505f, 0.150f), new Vector2(-0.505f, 0.150f) }, -0.012f, 0.045f, 0.014f);
                k.Use(i % 2 == 0 ? Slot.PaintDark : Slot.White).Box(0f, 0.046f, 0f, i % 2 == 0 ? 0.42f : 0.10f, 0.020f, i % 2 == 0 ? 0.15f : 0.24f, 0.008f);
                foreach (float s in Sides) k.Use(Slot.Steel).Bolt(0.355f * s, 0.030f, 0.08f, 0.020f, 0.014f).Bolt(0.300f * s, 0.030f, -0.10f, 0.020f, 0.014f);
                if (i % 2 == 0) for (int v = 0; v < 6; v++) k.Use(Slot.Steel).Box(-0.15f + v * 0.06f, 0.060f, 0f, 0.022f, 0.016f, 0.11f, 0.004f);
                k.Pop();
                k.Push(0f, 0f, 0f, 0f, 22.5f, 0f).Use(Slot.Gold).Block(0f, 1.36f, 1.13f, 0.13f, 0.12f, 0.09f, 0.08f, 0.10f, 0.018f).Use(Slot.Glow).Box(0f, 1.462f, 1.13f, 0.05f, 0.03f, 0.05f, 0.010f).Pop();
                k.Pop();
            }
            k.Use(Slot.White).Ngon(8, 1.13f, 1.07f, 0.07f, 0.02f, 22.5f, 1.375f);
            BuildReactor(k.Push(0f, 1.42f, 0f));
            k.Pop();
        }

        /// <summary>Чаша реактора під кристалом: ребристий стакан, світне дзеркало з кільцями, випромінювач, чотири «пазурі».</summary>
        private static void BuildReactor(MeshKit k)
        {
            k.Use(Slot.SteelDark).Cylinder(0.98f, 0.90f, 0.19f, 40, 0.03f);
            for (int i = 0; i < 20; i++) k.Use(i % 5 == 0 ? Slot.Gold : Slot.Steel).Push(0f, 0f, 0f, 0f, i * 18f, 0f).Block(0f, 0.01f, 0.955f, 0.085f, 0.07f, 0.065f, 0.06f, 0.155f, 0.014f, 0f, -0.045f).Pop();
            k.Use(Slot.Gold).Push(0f, 0.20f, 0f).Torus(0.84f, 0.072f, 44, 12).Pop();
            k.Use(Slot.Glow).Cylinder(0.78f, 0.78f, 0.02f, 40, 0f, 0.180f);
            k.Use(Slot.SteelDark).Push(0f, 0.20f, 0f).Torus(0.60f, 0.026f, 40, 8).Pop();
            k.Use(Slot.Steel).Push(0f, 0.205f, 0f).Torus(0.36f, 0.030f, 32, 8).Pop();
            for (int i = 0; i < 8; i++) k.Use(Slot.SteelDark).Push(0f, 0.20f, 0f, 0f, 22.5f + i * 45f, 0f).Box(0f, 0f, 0.56f, 0.045f, 0.035f, 0.42f, 0.008f).Pop();
            k.Use(Slot.Steel).Cylinder(0.22f, 0.13f, 0.14f, 24, 0.02f, 0.19f);
            k.Use(Slot.Hot).Push(0f, 0.32f, 0f).Ball(0.095f, 20, 8, 0f, 90f).Pop();
            for (int i = 0; i < 4; i++)
            {
                k.Push(0f, 0.08f, 0f, 0f, i * 90f, 0f).Push(0f, 0f, 0.94f, 0f, 180f, 0f);
                // Профіль пазура: Z — до центру.
                k.Use(Slot.SteelDark).Side(0.15f, 0.022f, -0.16f, 0f, 0.14f, 0f, 0.03f, 0.34f, 0.15f, 0.72f, 0.10f, 0.76f, -0.09f, 0.42f);
                k.Use(Slot.Paint).Push(0f, 0.20f, -0.125f, 8f).Box(0f, 0f, 0f, 0.20f, 0.34f, 0.06f, 0.016f).Pop();
                k.Use(Slot.White).Push(0f, 0.55f, -0.035f, 27f).Box(0f, 0f, 0f, 0.17f, 0.30f, 0.045f, 0.012f).Pop();
                k.Use(Slot.Glow).Box(0f, 0.745f, 0.135f, 0.10f, 0.055f, 0.055f, 0.012f);
                foreach (float s in Sides) k.Piston(new Vector3(0.105f * s, 0.05f, 0.09f), new Vector3(0.095f * s, 0.50f, 0.045f), 0.022f);
                k.Hose(0.018f, Slot.Orange, new Vector3(0f, 0.10f, -0.17f), new Vector3(0.05f, 0.30f, -0.20f), new Vector3(0.02f, 0.52f, -0.10f), new Vector3(0f, 0.68f, 0.02f));
                k.Pop().Pop();
            }
        }

        /// <summary>Брама: пілони з ліхтарями, арка з гербом, броньовані стулки, сходи.</summary>
        private static void BuildGate(MeshKit k)
        {
            k.Push(0f, 0f, 1.50f);
            // Стулки: світло пробивається між горизонтальними плитами.
            k.Use(Slot.Rubber).Block(0f, 0f, -0.02f, 0.92f, 0.30f, 0.76f, 0.24f, 0.86f, 0.03f, 0f, -0.06f);
            k.Use(Slot.Glow).Block(0f, 0.02f, 0.045f, 0.74f, 0.22f, 0.60f, 0.18f, 0.76f, 0.02f, 0f, -0.06f);
            for (int i = 0; i < 5; i++)
                foreach (float s in Sides)
                {
                    float half = 0.345f - i * 0.016f;
                    k.Use(i % 2 == 0 ? Slot.SteelDark : Slot.Steel).Box((half * 0.5f + 0.012f) * s, 0.085f + i * 0.150f, 0.150f - i * 0.013f, half - 0.02f, 0.112f, 0.05f, 0.014f);
                }
            k.Hazard(0f, 0.085f, 0.178f, 0.60f, 0.06f, 9, 0.008f);
            foreach (float s in Sides)
            {
                // Пілон.
                k.Use(Slot.SteelDark).Block(0.55f * s, -0.01f, 0.06f, 0.30f, 0.44f, 0.22f, 0.30f, 0.98f, 0.035f, -0.075f * s, -0.07f);
                k.Use(Slot.Gold).Block(0.55f * s, 0.10f, 0.185f, 0.20f, 0.26f, 0.15f, 0.20f, 0.66f, 0.030f, -0.055f * s, -0.055f);
                k.Use(Slot.Rubber).Push(0.522f * s, 0.44f, 0.290f, -6f).Box(0f, 0f, 0f, 0.085f, 0.40f, 0.03f, 0.008f).Use(Slot.Glow).Box(0f, 0f, 0.008f, 0.040f, 0.35f, 0.03f, 0.006f).Pop();
                k.Use(Slot.White).Block(0.49f * s, 0.92f, 0.02f, 0.30f, 0.36f, 0.22f, 0.26f, 0.10f, 0.025f);
                // Ліхтар на сходах.
                k.Push(0.52f * s, 0f, 0.62f);
                k.Use(Slot.SteelDark).Block(0f, 0f, 0f, 0.16f, 0.16f, 0.11f, 0.11f, 0.20f, 0.02f);
                k.Use(Slot.Glow).Box(0f, 0.235f, 0f, 0.075f, 0.075f, 0.075f, 0.014f);
                k.Use(Slot.Steel).Block(0f, 0.265f, 0f, 0.13f, 0.13f, 0.07f, 0.07f, 0.045f, 0.012f);
                k.Pop();
            }
            // Арка й герб: шестикутник із двома шевронами.
            k.Use(Slot.Paint).Push(0f, 0.95f, 0.05f).Prism(new[] { new Vector2(-0.46f, -0.10f), new Vector2(0.46f, -0.10f), new Vector2(0.40f, 0.10f), new Vector2(0.22f, 0.19f), new Vector2(-0.22f, 0.19f), new Vector2(-0.40f, 0.10f) }, 0.24f, 0.030f).Pop();
            k.Push(0f, 0.99f, 0.175f).Push(0f, 0f, 0f, 90f).Use(Slot.Gold).Ngon(6, 0.185f, 0.170f, 0.045f, 0.014f, 0f).Use(Slot.PaintDark).Ngon(6, 0.140f, 0.135f, 0.055f, 0.006f, 0f).Pop();
            k.Use(Slot.White);
            foreach (float y in new[] { -0.045f, 0.030f })
                foreach (float s in Sides) k.Push(0.042f * s, y, 0.058f, 0f, 0f, 32f * s).Box(0f, 0f, 0f, 0.108f, 0.034f, 0.014f, 0.005f).Pop();
            k.Pop();
            // Сходи.
            for (int i = 0; i < 3; i++) k.Use(i == 1 ? Slot.SteelDark : Slot.Steel).Box(0f, 0.035f + (2 - i) * 0.045f - 0.03f, 0.27f + i * 0.13f, 0.78f - i * 0.02f, 0.06f + (2 - i) * 0.05f, 0.16f, 0.014f);
            k.Pop();
        }

        /// <summary>Бастіон: шестигранна вежа з ребрами, бійницями, світловим поясом і білим майданчиком для гармати.</summary>
        private static void BuildBastion(MeshKit k, int index)
        {
            k.Use(Slot.SteelDark).Ngon(6, 0.58f, 0.50f, 1.10f, 0.04f, 30f);
            k.Use(Slot.Steel).Ngon(6, 0.67f, 0.65f, 0.10f, 0.03f, 30f);
            k.Use(Slot.Rubber).Ngon(6, 0.545f, 0.540f, 0.05f, 0.01f, 30f, 0.80f);
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, 0f, 0f, 0f, 30f + i * 60f, 0f); // ребро на куті
                k.Use(Slot.Steel).Block(0f, 0.08f, 0.565f, 0.11f, 0.10f, 0.085f, 0.08f, 0.96f, 0.018f, 0f, -0.062f);
                k.Use(Slot.Gold).Box(0f, 0.93f, 0.530f, 0.10f, 0.06f, 0.09f, 0.014f);
                k.Pop();
                if (i == 1 || i == 2 || i == 3) // боки, не закриті бронею: бійниці
                {
                    k.Push(0f, 0.52f, 0f, 0f, 60f + i * 60f, 0f).Push(0f, 0f, 0.472f, -4f);
                    k.Use(Slot.Steel).Box(0f, 0f, 0f, 0.24f, 0.44f, 0.05f, 0.016f);
                    k.Use(Slot.Glow).Box(0f, 0f, 0.012f, 0.14f, 0.33f, 0.04f, 0.006f);
                    k.Use(Slot.SteelDark).Vent(0f, 0f, 0.036f, 0.16f, 0.36f, 4, 0.024f, 26f);
                    k.Pop().Pop();
                }
            }
            k.Use(Slot.Glow).Ngon(6, 0.535f, 0.535f, 0.05f, 0f, 30f, 1.065f);
            k.Use(Slot.SteelDark).Ngon(6, 0.60f, 0.62f, 0.06f, 0.015f, 30f, 1.105f);
            k.Use(Slot.White).Ngon(6, 0.64f, 0.57f, 0.10f, 0.028f, 30f, 1.160f);
            for (int i = 0; i < 6; i++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, 30f + i * 60f, 0f).Bolt(0f, 1.258f, 0.50f, 0.026f, 0.018f).Pop();
            // Кабель від бастіону до бункера.
            foreach (float s in Sides) k.Hose(0.034f, Slot.Rubber, new Vector3(0.22f * s, 0.55f, -0.42f), new Vector3(0.30f * s, 0.40f, -0.60f), new Vector3(0.26f * s, 0.62f, -0.78f));
        }

        /// <summary>Броня бастіону: лобова плита з накладкою й номером, дві бічні, золотий поясок знизу.</summary>
        private static void BuildBastionArmor(MeshKit k, int index)
        {
            for (int i = -1; i <= 1; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 60f, 0f).Push(0f, 0.42f, 0.515f, -4f);
                float w = i == 0 ? 0.27f : 0.24f;
                k.Use(Slot.Paint).Prism(new[] { new Vector2(-w + 0.06f, -0.42f), new Vector2(w - 0.06f, -0.42f), new Vector2(w, -0.34f), new Vector2(w - 0.02f, 0.30f), new Vector2(w - 0.09f, 0.40f), new Vector2(-w + 0.09f, 0.40f), new Vector2(-w + 0.02f, 0.30f), new Vector2(-w, -0.34f) }, 0.12f, 0.026f);
                k.Push(0f, -0.02f, 0.064f);
                k.Use(i == 0 ? Slot.PaintDark : Slot.PaintLight).Prism(new[] { new Vector2(-w + 0.12f, -0.27f), new Vector2(w - 0.12f, -0.27f), new Vector2(w - 0.08f, -0.22f), new Vector2(w - 0.09f, 0.20f), new Vector2(w - 0.13f, 0.26f), new Vector2(-w + 0.13f, 0.26f), new Vector2(-w + 0.09f, 0.20f), new Vector2(-w + 0.08f, -0.22f) }, 0.030f, 0.010f);
                if (i == 0)
                {
                    k.Use(Slot.White).Digits("0" + (index + 1), 0f, 0.08f, 0.018f, 0.16f, 0.008f);
                    k.Use(Slot.Glow).Box(0f, -0.09f, 0.016f, 0.20f, 0.030f, 0.012f, 0.004f);
                    k.Hazard(0f, -0.195f, 0.016f, 0.24f, 0.06f, 5, 0.008f);
                }
                else
                {
                    k.Use(Slot.SteelDark).Vent(0f, 0.09f, 0.020f, 0.17f, 0.20f, 4, 0.014f, 24f);
                    k.Use(Slot.Orange).Box(0f, -0.13f, 0.016f, 0.06f, 0.04f, 0.012f, 0.004f);
                }
                k.Pop();
                k.Use(Slot.Steel).Studs(0f, 0f, 0.060f, w * 2f - 0.10f, 0.62f, 0.016f);
                k.Use(Slot.Gold).Box(0f, -0.385f, 0.030f, w * 2f - 0.10f, 0.055f, 0.10f, 0.014f);
                k.Pop().Pop();
            }
        }

        /// <summary>Мала турель бастіону; стволи — окремі деталі.</summary>
        private static void BuildCannon(MeshKit k)
        {
            k.Use(Slot.Rubber).Cylinder(0.40f, 0.40f, 0.05f, 26, 0.01f, -0.04f);
            k.Use(Slot.Steel).Cylinder(0.43f, 0.40f, 0.045f, 26, 0.010f);
            for (int i = 0; i < 10; i++) k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, i * 36f, 0f).Bolt(0f, 0.044f, 0.390f, 0.016f, 0.010f).Pop();
            k.Use(Slot.SteelDark).Side(0.46f, 0.030f, -0.38f, 0.03f, 0.22f, 0.03f, 0.32f, 0.12f, 0.27f, 0.30f, 0.05f, 0.41f, -0.26f, 0.40f, -0.42f, 0.26f);
            k.Push(0f, 0.372f, 0.165f, 27f).Use(Slot.Paint).Box(0f, 0f, 0f, 0.50f, 0.05f, 0.24f, 0.014f).Use(Slot.White).Box(0f, 0.026f, 0f, 0.09f, 0.016f, 0.19f, 0.005f).Pop();
            k.Use(Slot.Paint).Box(0f, 0.425f, -0.115f, 0.50f, 0.05f, 0.31f, 0.014f);
            k.Push(0f, 0.452f, -0.115f);
            Hatch(k, 0.098f, Slot.White);
            k.Pop();
            foreach (float s in Sides)
            {
                k.Push(0.275f * s, 0.215f, -0.03f, 0f, 0f, 8f * s);
                k.Use(Slot.Paint).Side(0.10f, 0.022f, -0.35f, -0.17f, 0.22f, -0.17f, 0.34f, -0.05f, 0.28f, 0.12f, 0.06f, 0.20f, -0.26f, 0.19f, -0.41f, 0.04f);
                k.Push(0.053f * s, 0f, 0f, 0f, 90f * s, 0f);
                k.Use(Slot.Rubber).Box(0.02f * s, 0.02f, 0f, 0.34f, 0.075f, 0.010f, 0.003f);
                k.Use(Slot.Glow).Box(0.02f * s, 0.02f, 0.005f, 0.30f, 0.036f, 0.010f, 0.003f);
                k.Use(Slot.Steel).Stud(0.24f * s, -0.10f, 0f, 0.013f, 0.009f).Stud(-0.18f * s, -0.11f, 0f, 0.013f, 0.009f).Stud(0.20f * s, 0.12f, 0f, 0.013f, 0.009f);
                k.Pop().Pop();
                k.Push(0.135f * s, 0.20f, 0.27f, 90f).Use(Slot.Steel).Cylinder(0.112f, 0.104f, 0.055f, 22, 0.012f).Pop();
            }
            // Радіатор і приціл.
            k.Use(Slot.SteelDark).Block(0f, 0.06f, -0.43f, 0.38f, 0.12f, 0.32f, 0.10f, 0.22f, 0.022f);
            k.Use(Slot.Orange).Box(0f, 0.17f, -0.485f, 0.25f, 0.12f, 0.02f, 0.005f);
            for (int i = 0; i < 6; i++) k.Use(Slot.Steel).Box(-0.11f + i * 0.044f, 0.17f, -0.492f, 0.014f, 0.15f, 0.034f, 0.004f);
            k.Push(0f, 0.33f, 0.285f, 90f).Use(Slot.SteelDark).Cylinder(0.036f, 0.032f, 0.05f, 16, 0.005f).Use(Slot.Hot).Cylinder(0.022f, 0.020f, 0.056f, 14, 0.002f).Pop();
            k.Push(-0.20f, 0.44f, -0.20f, -12f).Use(Slot.Rubber).Cylinder(0.008f, 0.005f, 0.30f, 8, 0f).Pop();
        }

        /// <summary>Барикада між бастіонами: похилий щит з накладками, козирок, упори.</summary>
        private static void BuildBarricade(MeshKit k)
        {
            k.Use(Slot.SteelDark).Side(1.02f, 0.025f, 1.52f, 0.34f, 1.78f, 0.34f, 1.78f, 0.42f, 1.68f, 0.66f, 1.54f, 0.70f);
            k.Push(0f, 0.545f, 1.755f, -23f);
            k.Use(Slot.Paint).Prism(new[] { new Vector2(-0.52f, -0.18f), new Vector2(0.52f, -0.18f), new Vector2(0.60f, -0.10f), new Vector2(0.52f, 0.17f), new Vector2(-0.52f, 0.17f), new Vector2(-0.60f, -0.10f) }, 0.09f, 0.022f);
            foreach (float s in Sides)
            {
                k.Use(Slot.PaintDark).Box(0.33f * s, 0f, 0.046f, 0.26f, 0.20f, 0.025f, 0.010f);
                k.Use(Slot.Glow).Box(0.33f * s, 0.030f, 0.056f, 0.18f, 0.030f, 0.016f, 0.004f);
                k.Use(Slot.Steel).Stud(0.50f * s, -0.12f, 0.045f, 0.018f, 0.012f).Stud(0.47f * s, 0.12f, 0.045f, 0.018f, 0.012f).Stud(0.14f * s, 0.12f, 0.045f, 0.018f, 0.012f).Stud(0.14f * s, -0.12f, 0.045f, 0.018f, 0.012f);
            }
            k.Hazard(0f, 0f, 0.047f, 0.22f, 0.10f, 5, 0.010f);
            k.Pop();
            k.Use(Slot.White).Side(1.08f, 0.018f, 1.50f, 0.68f, 1.68f, 0.64f, 1.73f, 0.68f, 1.62f, 0.75f, 1.52f, 0.76f);
        }

        public static void BuildCrystal(MeshKit k)
        {
            // Витягнутий шестигранний самоцвіт: дві піраміди й огранений поясок.
            const int n = 6;
            var corners = new Vector3[n * 2 + 2];
            for (int i = 0; i < n; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                corners[i] = new Vector3(Mathf.Sin(a) * 0.46f, -0.16f, Mathf.Cos(a) * 0.46f);
                corners[i + n] = new Vector3(Mathf.Sin(a) * 0.50f, 0.20f, Mathf.Cos(a) * 0.50f);
            }
            corners[n * 2] = new Vector3(0f, -0.82f, 0f);
            corners[n * 2 + 1] = new Vector3(0f, 0.86f, 0f);
            var faces = new int[n * 3][];
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                faces[i] = new[] { i, next, next + n, i + n };
                faces[i + n] = new[] { i, next, n * 2 };
                faces[i + n * 2] = new[] { i + n, next + n, n * 2 + 1 };
            }
            k.Use(Slot.Glow).Solid(corners, faces, 0.02f);
        }

        private static void BuildRing(MeshKit k, float radius, float thickness)
        {
            k.Use(Slot.Gold).Torus(radius, thickness, 56, 10, 360f, 1.5f);
            k.Use(Slot.Glow).Torus(radius - thickness * 0.75f, thickness * 0.5f, 56, 6);
            for (int i = 0; i < 4; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 90f, 0f);
                k.Use(Slot.White).Box(0f, 0f, radius, 0.18f, thickness * 4f, thickness * 3f, 0.02f);
                k.Use(Slot.Glow).Box(0f, 0f, radius + thickness * 1.45f, 0.08f, thickness * 1.6f, thickness * 0.4f, 0.004f);
                k.Use(Slot.SteelDark).Box(0.115f, 0f, radius - 0.006f, 0.04f, thickness * 3.4f, thickness * 2.7f, 0.01f).Box(-0.115f, 0f, radius - 0.006f, 0.04f, thickness * 3.4f, thickness * 2.7f, 0.01f);
                k.Pop();
                for (int t = 1; t < 5; t++) k.Use(Slot.Steel).Push(0f, 0f, 0f, 0f, i * 90f + t * 18f, 0f).Box(0f, 0f, radius, 0.035f, thickness * 2.9f, thickness * 2.4f, 0.006f).Pop();
            }
        }

        private static void BuildFortressRuin(MeshKit k)
        {
            var random = new System.Random(11);
            for (int i = 0; i < 16; i++)
            {
                float height = 0.25f + (float)random.NextDouble() * 0.75f;
                k.Push(0f, 0.30f, 0f, 0f, i * 22.5f, 0f);
                k.Use(i % 4 == 0 ? Slot.PaintDark : i % 3 == 0 ? Slot.Steel : Slot.SteelDark)
                    .Block(0f, 0f, 1.48f, 0.62f, 0.26f, 0.36f, 0.15f, height, 0.04f, ((float)random.NextDouble() - 0.5f) * 0.22f, -0.10f);
                k.Pop();
            }
            k.Use(Slot.Rubber).Cylinder(1.38f, 1.20f, 0.18f, 24, 0.04f, 0.30f);
            Rubble(k, random, 40, 0.15f, 2.15f, 0.42f, 0.48f);
            // Уламки кристала.
            for (int i = 0; i < 5; i++)
            {
                k.Push(Mathf.Sin(i * 1.3f) * 0.6f, 0.50f, Mathf.Cos(i * 1.3f) * 0.6f, 20f * i, 70f * i, 35f - 20f * i);
                k.Use(Slot.Glow).Ngon(5, 0.13f, 0.02f, 0.36f, 0.01f);
                k.Pop();
            }
        }
    }
}
