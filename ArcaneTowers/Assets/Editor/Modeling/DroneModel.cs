using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// «Оса»: ударний дрон. Обтічний корпус зі скляною кабіною, чотири гвинти в кільцях, броньоване смугасте черевце
    /// з жалом, підібгані лапи й турель під носом.
    /// </summary>
    public static class DroneModel
    {
        public const float HoverHeight = 1.75f;

        private static readonly float[] Sides = { -1f, 1f };

        public static ModelBuilder Build(string name)
        {
            var model = new ModelBuilder(name);
            BuildBody(model.Bone("Body", "", 0f, HoverHeight, 0f));
            BuildAbdomen(model.Bone("Abdomen", "Body", 0f, 0.02f, -0.30f, 16f));
            BuildGun(model.Bone("Gun", "Body", 0f, -0.17f, 0.20f));
            model.Point("Muzzle", "Gun", 0f, -0.05f, 0.50f);

            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f;
                bool front = i < 2;
                MeshKit duct = model.Bone("Duct" + i, "Body", (front ? 0.58f : 0.52f) * s, 0.10f, front ? 0.27f : -0.36f, 0f, 0f, -6f * s);
                BuildDuct(duct, s);
                BuildRotor(model.Bone("Rotor" + i, "Duct" + i, 0f, 0.005f, 0f));
            }
            return model;
        }

        private static void BuildBody(MeshKit k)
        {
            // Фюзеляж лежить уздовж Z: «перед» форми дивиться вниз, верх — напрям 0.5.
            var hull = new Form(
                Form.At(-0.37f, 0.085f, 0.070f, 0.080f, 2.4f), Form.At(-0.25f, 0.165f, 0.120f, 0.130f, 2.6f), Form.At(-0.06f, 0.225f, 0.158f, 0.165f, 2.8f),
                Form.At(0.14f, 0.228f, 0.165f, 0.165f, 2.8f), Form.At(0.31f, 0.182f, 0.140f, 0.132f, 2.6f), Form.At(0.42f, 0.115f, 0.098f, 0.085f, 2.4f), Form.At(0.475f, 0.060f, 0.055f, 0.045f, 2.2f));
            k.Push(0f, 0f, 0f, 90f);
            k.Use(Slot.SteelDark).Loft(hull, 32, 2);
            // Верхні й бічні плити, черево, «вилиці».
            k.Use(Slot.Paint).Twin(hull, 0.365f, 0.488f, -0.300f, -0.060f, 0.022f, 0.20f);
            k.Use(Slot.Paint).Twin(hull, 0.178f, 0.345f, -0.285f, -0.030f, 0.024f, 0.20f);
            k.Use(Slot.Paint).Twin(hull, 0.150f, 0.300f, 0.000f, 0.250f, 0.024f, 0.22f);
            k.Use(Slot.White).Twin(hull, 0.185f, 0.285f, 0.268f, 0.375f, 0.016f, 0.26f);
            k.Use(Slot.Paint).Twin(hull, 0.300f, 0.488f, 0.300f, 0.418f, 0.020f, 0.22f);   // «лоб» перед кабіною
            k.Use(Slot.Paint).Twin(hull, 0.075f, 0.172f, 0.285f, 0.412f, 0.020f, 0.24f);   // щелепи
            k.Use(Slot.PaintDark).Twin(hull, 0.316f, 0.430f, 0.000f, 0.262f, 0.018f, 0.22f); // борти кабіни
            k.Use(Slot.PaintDark).Twin(hull, 0.018f, 0.128f, -0.260f, -0.040f, 0.018f, 0.24f);
            k.Use(Slot.Steel).Plate(hull, -0.090f, 0.090f, -0.015f, 0.110f, 0.014f, 0.24f);
            k.PushOn(hull, 0f, 0.350f, 0f).Greeble(0f, 0f, 0f, 0.120f, 0.080f, 83, 0.045f, 0.024f).Pop();
            foreach (float s in Sides)
            {
                // Повітрозабірник із ребрами й світлом усередині.
                k.PushOn(hull, 0.262f * s, -0.150f, 0.024f);
                k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.105f, 0.150f, 0.014f, 0.005f);
                k.Use(Slot.Glow).Box(0f, 0f, 0.003f, 0.078f, 0.122f, 0.010f, 0.003f);
                k.Use(Slot.Steel).Vent(0f, 0f, 0.012f, 0.088f, 0.130f, 5, 0.016f, 28f);
                k.Pop();
                k.PushOn(hull, 0.225f * s, 0.120f, 0.024f);
                k.Use(Slot.White).Box(0f, 0.050f, 0f, 0.060f, 0.014f, 0.006f, 0.002f).Box(0f, 0.022f, 0f, 0.060f, 0.014f, 0.006f, 0.002f);
                k.Use(Slot.Orange).Box(0f, -0.035f, 0.002f, 0.034f, 0.022f, 0.010f, 0.003f);
                k.Pop();
            }
            // Ніс: сенсор у сталевому кільці.
            k.Push(0f, 0.445f, 0.012f);
            k.Use(Slot.Steel).Cylinder(0.082f, 0.066f, 0.050f, 24, 0.010f, -0.010f);
            k.Use(Slot.Rubber).Cylinder(0.052f, 0.050f, 0.046f, 20, 0.004f);
            k.Use(Slot.Glow).Push(0f, 0.040f, 0f).Ball(0.034f, 18, 8, 0f, 90f).Pop();
            k.Pop();
            k.Pop();

            // Кабіна: гранований ліхтар, нахилений до носа.
            k.Push(0f, 0.105f, 0.190f, 15f);
            k.Use(Slot.White).Block(0f, -0.030f, 0f, 0.320f, 0.420f, 0.285f, 0.375f, 0.062f, 0.018f);
            k.Use(Slot.Rubber).Block(0f, 0.026f, 0f, 0.262f, 0.345f, 0.258f, 0.340f, 0.010f, 0.002f);
            k.Push(0f, 0.032f, 0f).Canopy(0.246f, 0.326f, 0.120f, 0.145f, 0.110f, -0.052f, 0.016f).Pop();
            foreach (float s in Sides)
                foreach (float z in new[] { -0.120f, 0.030f }) k.Use(Slot.Steel).Box(0.140f * s, 0.022f, z, 0.020f, 0.020f, 0.050f, 0.005f);
            k.Pop();

            // Хребет: гребінь із вогниками, два кілі.
            k.Push(0f, 0.150f, -0.170f, -6f);
            k.Use(Slot.White).Side(0.052f, 0.010f, -0.170f, -0.010f, 0.120f, 0.000f, 0.095f, 0.058f, -0.120f, 0.046f);
            k.Use(Slot.Gold).Box(0f, 0.052f, 0.040f, 0.024f, 0.018f, 0.060f, 0.004f);
            k.Use(Slot.Orange).Box(0f, 0.048f, -0.055f, 0.022f, 0.016f, 0.036f, 0.004f);
            k.Pop();
            foreach (float s in Sides)
            {
                k.Push(0.105f * s, 0.125f, -0.250f, 0f, -8f * s, -24f * s);
                k.Use(Slot.PaintLight).Side(0.026f, 0.007f, -0.110f, -0.020f, 0.110f, -0.030f, 0.030f, 0.130f, -0.130f, 0.260f, -0.170f, 0.255f);
                k.Use(Slot.Paint).Side(0.034f, 0.006f, -0.080f, 0.000f, 0.070f, -0.006f, 0.010f, 0.090f, -0.090f, 0.150f);
                k.Use(Slot.White).Side(0.032f, 0.005f, -0.100f, 0.195f, -0.062f, 0.180f, -0.135f, 0.264f, -0.168f, 0.260f);
                k.Pop();

                // Вусики-антени.
                k.Use(Slot.Steel).Push(0.090f * s, 0.105f, 0.345f, 26f, 0f, -20f * s).Cylinder(0.018f, 0.014f, 0.040f, 12, 0.004f).Pop();
                k.Use(Slot.Rubber).Tube(0.009f, 8, new Vector3(0.095f * s, 0.120f, 0.355f), new Vector3(0.140f * s, 0.250f, 0.430f), new Vector3(0.190f * s, 0.290f, 0.590f));
                k.Use(Slot.Glow).Push(0.190f * s, 0.290f, 0.595f).Ball(0.018f, 10, 6).Pop();

                Arm(k, new Vector3(0.170f * s, 0.045f, 0.130f), new Vector3(0.345f * s, 0.090f, 0.215f), s);
                Arm(k, new Vector3(0.150f * s, 0.045f, -0.190f), new Vector3(0.300f * s, 0.090f, -0.295f), s);

                // Підібгані лапи з кігтями.
                Leg(k, s, 0.085f, 0.120f);
                Leg(k, s, -0.105f, -0.060f);
            }
        }

        /// <summary>Кронштейн гвинта: шарнір, балка з накладкою, кабель.</summary>
        private static void Arm(MeshKit k, Vector3 from, Vector3 to, float s)
        {
            Vector3 d = to - from;
            k.Push(from, Quaternion.LookRotation(d).eulerAngles);
            k.Push(0f, 0f, 0f, 0f, 0f, 90f).Hub(0.046f, 0.095f, Slot.Steel, Slot.SteelDark, false, 5).Pop();
            k.Use(Slot.SteelDark).Box(0f, 0f, d.magnitude * 0.5f, 0.070f, 0.050f, d.magnitude + 0.04f, 0.012f);
            k.Use(Slot.Paint).Box(0f, 0.026f, d.magnitude * 0.52f, 0.080f, 0.026f, d.magnitude * 0.72f, 0.009f);
            k.Use(Slot.Steel).Bolt(0f, 0.039f, d.magnitude * 0.30f, 0.008f, 0.005f).Bolt(0f, 0.039f, d.magnitude * 0.72f, 0.008f, 0.005f);
            k.Hose(0.009f, Slot.Orange, new Vector3(0.030f * s, -0.010f, -0.010f), new Vector3(0.056f * s, -0.036f, d.magnitude * 0.35f), new Vector3(0.050f * s, -0.034f, d.magnitude * 0.75f), new Vector3(0.026f * s, -0.012f, d.magnitude));
            k.Pop();
        }

        private static void Leg(MeshKit k, float s, float z, float lean)
        {
            Vector3 hip = new Vector3(0.120f * s, -0.130f, z), knee = new Vector3(0.250f * s, -0.175f, z + lean * 0.5f), claw = new Vector3(0.205f * s, -0.330f, z + lean);
            k.Use(Slot.SteelDark).Push(hip).Ball(0.030f, 12, 7).Pop();
            k.Use(Slot.Steel).Strut(hip, knee, 0.026f);
            k.Use(Slot.Paint).Strut(Vector3.Lerp(hip, knee, 0.25f) + Vector3.up * 0.012f, Vector3.Lerp(hip, knee, 0.85f) + Vector3.up * 0.012f, 0.030f);
            k.Use(Slot.SteelDark).Push(knee).Ball(0.024f, 12, 7).Pop();
            k.Use(Slot.SteelDark).Strut(knee, claw, 0.020f);
            k.Use(Slot.White).Push(claw, Quaternion.FromToRotation(Vector3.up, claw - knee).eulerAngles).Cylinder(0.014f, 0.002f, 0.055f, 8, 0f).Pop();
        }

        private static void BuildAbdomen(MeshKit k)
        {
            // Черевце лежить уздовж −Z: темна основа й броньовані півкільця через одне фарбою та золотом.
            k.Push(0f, 0f, 0f, -90f);
            k.Use(Slot.Rubber).Bellows(0.092f, 0.110f, -0.050f, 0.110f, 4, 0.12f, 20);
            var core = new Form(Form.At(0.030f, 0.105f, 0.105f, 0.105f, 2.1f), Form.At(0.120f, 0.152f, 0.150f, 0.150f, 2.2f), Form.At(0.240f, 0.160f, 0.158f, 0.158f, 2.2f), Form.At(0.380f, 0.128f, 0.126f, 0.126f, 2.2f), Form.At(0.500f, 0.074f, 0.074f, 0.074f, 2.1f), Form.At(0.560f, 0.046f, 0.046f, 0.046f, 2f));
            k.Use(Slot.Rubber).Loft(core, 24, 2);
            float[] edges = { 0.045f, 0.140f, 0.235f, 0.330f, 0.420f, 0.505f };
            for (int i = 0; i < 5; i++)
            {
                Slot paint = i % 2 == 0 ? Slot.Paint : Slot.Gold;
                k.Use(paint).Plate(core, 0.030f, 0.470f, edges[i] + 0.006f, edges[i + 1] - 0.006f, 0.022f, 0.10f, 0f, 0f, 0f, 0.007f);
                k.Use(paint).Plate(core, 0.530f, 0.970f, edges[i] + 0.006f, edges[i + 1] - 0.006f, 0.022f, 0.10f, 0f, 0f, 0f, 0.007f);
                k.PushOn(core, 0f, (edges[i] + edges[i + 1]) * 0.5f, 0.004f).Use(Slot.Glow).Box(0f, 0f, 0f, 0.022f, 0.040f, 0.014f, 0.003f).Pop();
            }
            // Жало з трьох ступенів.
            k.Use(Slot.Steel).Cylinder(0.054f, 0.044f, 0.040f, 18, 0.008f, 0.530f);
            k.Use(Slot.SteelDark).Cylinder(0.038f, 0.030f, 0.045f, 16, 0.006f, 0.562f);
            k.Use(Slot.Glow).Cylinder(0.024f, 0.003f, 0.170f, 14, 0f, 0.600f);
            for (int i = 0; i < 3; i++) k.Use(Slot.Steel).Push(0f, 0.565f, 0f, 0f, 60f + i * 120f, 0f).Side(0.010f, 0.002f, 0.030f, 0.000f, 0.050f, 0.030f, 0.014f, 0.110f, 0.024f, 0.030f).Pop();
            k.Pop();
        }

        private static void BuildGun(MeshKit k)
        {
            k.Use(Slot.Steel).Ball(0.078f, 20, 12);
            k.Use(Slot.Rubber).Push(0f, 0.045f, 0f).Torus(0.066f, 0.016f, 22, 8).Pop();
            // Корпус турелі зі щоками й коробом живлення.
            k.Use(Slot.SteelDark).Box(0f, -0.050f, 0.060f, 0.176f, 0.098f, 0.190f, 0.018f);
            k.Use(Slot.Paint).Box(0.096f, -0.050f, 0.050f, 0.022f, 0.080f, 0.150f, 0.008f).Box(-0.096f, -0.050f, 0.050f, 0.022f, 0.080f, 0.150f, 0.008f);
            k.Use(Slot.Orange).Box(0f, 0.004f, 0.095f, 0.070f, 0.014f, 0.040f, 0.004f);
            k.Push(0f, -0.050f, -0.036f, 0f, 180f, 0f).Greeble(0f, 0f, 0f, 0.150f, 0.080f, 91, 0.045f, 0.026f).Pop();
            foreach (float s in Sides) k.Use(Slot.Steel).Push(0.108f * s, -0.050f, 0.050f, 0f, 90f * s, 0f).Studs(0f, 0f, 0f, 0.110f, 0.050f, 0.007f).Pop();
            // Приціл між стволами.
            k.Use(Slot.Rubber).Push(0f, -0.012f, 0.150f, 90f).Cylinder(0.022f, 0.020f, 0.050f, 14, 0.004f).Use(Slot.Hot).Cylinder(0.013f, 0.012f, 0.055f, 12, 0.002f).Pop();
            foreach (float x in new[] { -0.058f, 0.058f })
            {
                k.Push(x, -0.058f, 0.140f, 90f);
                k.Use(Slot.Steel).Cylinder(0.030f, 0.024f, 0.270f, 18, 0.004f);
                k.Use(Slot.SteelDark).Cylinder(0.040f, 0.038f, 0.050f, 18, 0.006f);
                for (int i = 0; i < 3; i++) k.Use(Slot.Glow).Cylinder(0.034f, 0.034f, 0.014f, 18, 0.003f, 0.072f + i * 0.034f).Use(Slot.SteelDark).Cylinder(0.038f, 0.038f, 0.010f, 18, 0.003f, 0.090f + i * 0.034f);
                k.Use(Slot.SteelDark).Push(0f, 0.215f, 0f).Pipe(0.042f, 0.025f, 0.130f, 20, 0.007f, 0.10f).Pop();
                k.Use(Slot.Steel).Cylinder(0.045f, 0.045f, 0.012f, 20, 0.003f, 0.228f).Cylinder(0.045f, 0.045f, 0.012f, 20, 0.003f, 0.310f);
                for (int i = 0; i < 4; i++) k.Use(Slot.Rubber).Push(0f, 0.276f, 0f, 0f, 45f + i * 90f, 0f).Box(0f, 0f, 0.040f, 0.012f, 0.040f, 0.008f, 0.002f).Pop();
                k.Pop();
            }
        }

        private static void BuildDuct(MeshKit k, float side)
        {
            const float r = 0.262f;
            // Кільце-обтічник справжнього перерізу: зовні фарба, всередині темне, по краях світні обідки.
            k.Use(Slot.Paint).Lathe(new[] { new Vector2(r - 0.006f, -0.056f), new Vector2(r + 0.026f, -0.046f), new Vector2(r + 0.036f, 0f), new Vector2(r + 0.028f, 0.046f), new Vector2(r - 0.004f, 0.060f) }, 40);
            k.Use(Slot.SteelDark).Lathe(new[] { new Vector2(r - 0.004f, 0.060f), new Vector2(r - 0.016f, 0.046f), new Vector2(r - 0.018f, -0.044f), new Vector2(r - 0.006f, -0.056f) }, 40);
            k.Use(Slot.White).Push(0f, 0.058f, 0f).Torus(r + 0.004f, 0.011f, 40, 8).Pop();
            k.Use(Slot.Glow).Push(0f, 0.036f, 0f).Torus(r - 0.017f, 0.007f, 40, 6).Pop();
            k.Use(Slot.Glow).Push(0f, -0.058f, 0f).Torus(r + 0.004f, 0.010f, 40, 6).Pop();
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 60f + 30f, 0f);
                k.Use(i % 3 == 0 ? Slot.Gold : Slot.Steel).Box(0f, 0.002f, r + 0.034f, 0.058f, 0.082f, 0.018f, 0.006f);
                k.Use(Slot.SteelDark).Stud(0f, 0.018f, r + 0.043f, 0.008f, 0.005f).Stud(0f, -0.018f, r + 0.043f, 0.008f, 0.005f);
                k.Pop();
            }
            // Стійки двигуна й сам двигун із ребрами.
            for (int i = 0; i < 3; i++) k.Use(Slot.SteelDark).Push(0f, -0.036f, 0f, 0f, i * 120f, 0f).Box(0f, 0f, r * 0.5f, 0.026f, 0.018f, r, 0.005f).Pop();
            k.Use(Slot.SteelDark).Cylinder(0.050f, 0.056f, 0.062f, 20, 0.010f, -0.066f);
            for (int i = 0; i < 10; i++) k.Use(Slot.Steel).Push(0f, -0.034f, 0f, 0f, i * 36f, 0f).Box(0f, 0f, 0.056f, 0.008f, 0.040f, 0.010f, 0.002f).Pop();
            k.Use(Slot.Glow).Cylinder(0.026f, 0.020f, 0.012f, 14, 0.003f, -0.076f);
            // Кріплення до кронштейна.
            k.Push(-r * 0.90f * side, 0f, -0.02f).Use(Slot.SteelDark).Box(-0.030f * side, 0f, 0f, 0.060f, 0.078f, 0.110f, 0.014f).Pop();
        }

        private static void BuildRotor(MeshKit k)
        {
            k.Use(Slot.SteelDark).Cylinder(0.042f, 0.030f, 0.046f, 18, 0.010f);
            k.Use(Slot.Orange).Push(0f, 0.044f, 0f).Ball(0.018f, 12, 6, 0f, 90f).Pop();
            for (int i = 0; i < 4; i++)
            {
                // Лопать: закручена, з білим кінчиком.
                k.Push(0f, 0.022f, 0f, 0f, i * 90f, 0f);
                k.Use(Slot.Steel).Box(0f, 0f, 0.046f, 0.022f, 0.014f, 0.040f, 0.004f);
                k.Push(0f, 0f, 0.060f, 0f, 0f, 24f).Use(Slot.Rubber).Slab(new[] { new Vector2(-0.018f, 0f), new Vector2(0.024f, 0f), new Vector2(0.034f, 0.085f), new Vector2(0.026f, 0.148f), new Vector2(-0.020f, 0.148f), new Vector2(-0.028f, 0.070f) }, -0.004f, 0.008f, 0.002f).Pop();
                k.Push(0f, 0f, 0.208f, 0f, 0f, 24f).Use(Slot.White).Slab(new[] { new Vector2(-0.020f, 0f), new Vector2(0.026f, 0f), new Vector2(0.020f, 0.024f), new Vector2(-0.016f, 0.024f) }, -0.004f, 0.008f, 0.002f).Pop();
                k.Pop();
            }
        }
    }
}
