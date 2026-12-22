using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Мех-01 «Руйнівник»: важкий двоногий робот. Яйцеподібний броньований корпус зі скляною кабіною, рейкові
    /// гармати на плечах, спарені стволи замість рук, ноги з гідравлікою й пазуристими ступнями. Кожна кістка описана
    /// у своїй системі координат: нуль — суглоб, навколо якого вона обертається. Під плитами видно «нутрощі» —
    /// темний каркас, поршні, шланги, прилади.
    /// </summary>
    public static class MechModel
    {
        public const float ThighLength = 0.74f;
        public const float ShinLength = 0.76f;
        public const float HipHeight = 1.62f;
        public const float AnkleHeight = 0.20f;
        public const float HipWidth = 0.42f;

        private static readonly float[] Sides = { -1f, 1f };

        public static ModelBuilder Build(string name)
        {
            var model = new ModelBuilder(name);
            BuildHips(model.Bone("Hips", "", 0f, HipHeight, 0f));
            BuildTorso(model.Bone("Torso", "Hips", 0f, 0.20f, 0f));

            foreach (string side in new[] { "L", "R" })
            {
                float s = side == "L" ? -1f : 1f;
                MeshKit arm = model.Bone("Arm" + side, "Torso", 0.84f * s, 0.62f, 0.02f);
                MeshKit barrels = model.Bone("Barrels" + side, "Arm" + side, 0.12f * s, -0.33f, 0.60f);
                model.Point("Muzzle" + side + "1", "Barrels" + side, 0f, 0.092f, 0.68f);
                model.Point("Muzzle" + side + "2", "Barrels" + side, 0f, -0.092f, 0.68f);
                MeshKit pod = model.Bone("Pod" + side, "Torso", 0.36f * s, 0.88f, -0.22f);
                model.Point("PodMuzzle" + side, "Pod" + side, 0.03f * s, 0.20f, 0.92f);

                // Ноги в стійці трохи зігнуті: стегно вперед, гомілка назад.
                MeshKit thigh = model.Bone("Thigh" + side, "Hips", HipWidth * s, -0.06f, 0f, -30f);
                MeshKit shin = model.Bone("Shin" + side, "Thigh" + side, 0f, -ThighLength, 0f, 56f);
                MeshKit foot = model.Bone("Foot" + side, "Shin" + side, 0f, -ShinLength, 0f, -26f);

                // Ліва половина — дзеркало правої: деталі описуємо один раз.
                foreach (MeshKit kit in new[] { arm, barrels, pod, thigh, shin, foot })
                    if (s < 0f) kit.PushMirror();
                BuildArm(arm, side == "L");
                BuildBarrels(barrels);
                BuildPod(pod);
                BuildThigh(thigh);
                BuildShin(shin);
                BuildFoot(foot);
            }
            return model;
        }

        // ---------- Таз ----------

        private static void BuildHips(MeshKit k)
        {
            var pelvis = new Form(
                Form.At(-0.34f, 0.10f, 0.13f, 0.12f, 3f), Form.At(-0.24f, 0.17f, 0.20f, 0.18f, 3.2f),
                Form.At(-0.08f, 0.24f, 0.25f, 0.23f, 3.2f), Form.At(0.06f, 0.26f, 0.24f, 0.23f, 3f), Form.At(0.13f, 0.24f, 0.22f, 0.22f, 2.4f));
            k.Use(Slot.SteelDark).Loft(pelvis, 28, 3);

            // Щиток спереду — клином униз, ззаду — менший; між ними видно механізми.
            k.Use(Slot.Paint).Plate(pelvis, -0.105f, 0.105f, -0.27f, 0.05f, 0.035f, 0.30f, 0.07f, 0f, 0.006f, 0.010f);
            k.Use(Slot.PaintLight).Plate(pelvis, -0.045f, 0.045f, -0.20f, -0.02f, 0.014f, 0.25f, 0.04f, 0f, 0.040f, 0.005f);
            k.Use(Slot.PaintDark).Plate(pelvis, 0.41f, 0.59f, -0.24f, 0.04f, 0.030f, 0.30f, 0.05f, 0f, 0.006f);
            k.PushOn(pelvis, 0f, 0.03f, 0.045f).Use(Slot.Orange).Box(0f, 0f, 0f, 0.13f, 0.028f, 0.014f, 0.004f).Pop();
            foreach (float s in Sides)
            {
                k.PushOn(pelvis, 0.155f * s, -0.07f, 0f).Greeble(0f, 0f, 0f, 0.13f, 0.20f, 11 + (int)s, 0.065f, 0.035f).Pop();
                k.PushOn(pelvis, 0.35f * s, -0.07f, 0f).Greeble(0f, 0f, 0f, 0.12f, 0.20f, 21 + (int)s, 0.065f, 0.035f).Pop();
                // Вісь стегна з кільцями.
                k.Push(0.24f * s, -0.06f, 0f, 0f, 0f, -90f * s);
                k.Use(Slot.Steel).Cylinder(0.150f, 0.135f, 0.12f, 26, 0.018f, -0.05f);
                k.Use(Slot.Rubber).Torus(0.140f, 0.018f, 26, 8, 360f);
                k.Use(Slot.Gold).Cylinder(0.142f, 0.142f, 0.012f, 26, 0.002f, 0.045f);
                k.Pop();
                k.Hose(0.020f, Slot.Rubber, new Vector3(0.16f * s, 0.05f, 0.20f), new Vector3(0.28f * s, 0.10f, 0.22f), new Vector3(0.36f * s, 0.05f, 0.14f), new Vector3(0.35f * s, -0.02f, 0.08f));
            }

            // Поворотне кільце під корпусом: зубчастий вінець.
            k.Use(Slot.Steel).Cylinder(0.27f, 0.30f, 0.05f, 32, 0.012f, 0.115f);
            k.Use(Slot.SteelDark);
            for (int i = 0; i < 24; i++) k.Push(0f, 0.165f, 0f, 0f, i * 15f, 0f).Box(0f, 0f, 0.285f, 0.032f, 0.05f, 0.05f, 0.006f).Pop();
            k.Use(Slot.Rubber).Cylinder(0.27f, 0.27f, 0.07f, 28, 0.01f, 0.15f);
        }

        // ---------- Корпус ----------

        private static readonly Form Hull = new Form(
            Form.At(0.03f, 0.27f, 0.27f, 0.25f, 2.6f), Form.At(0.14f, 0.40f, 0.44f, 0.37f, 3.0f),
            Form.At(0.32f, 0.52f, 0.58f, 0.46f, 3.3f), Form.At(0.52f, 0.565f, 0.565f, 0.49f, 3.3f),
            Form.At(0.72f, 0.52f, 0.42f, 0.47f, 3.1f), Form.At(0.86f, 0.42f, 0.26f, 0.40f, 2.8f),
            Form.At(0.94f, 0.27f, 0.12f, 0.28f, 2.5f));

        private static void BuildTorso(MeshKit k)
        {
            k.Use(Slot.Steel).Cylinder(0.31f, 0.33f, 0.05f, 30, 0.012f, -0.01f);
            k.Use(Slot.SteelDark).Loft(Hull, 40, 3);

            // --- Черево: темніші плити з центральним клином ---
            k.Use(Slot.PaintDark).Plate(Hull, -0.052f, 0.052f, 0.065f, 0.235f, 0.030f, 0.20f, 0f, 0f, 0f, 0.008f);
            foreach (float s in Sides)
            {
                Plate(k, Slot.PaintDark, s, 0.062f, 0.150f, 0.075f, 0.255f, 0.030f, 0.24f);
                Plate(k, Slot.Paint, s, 0.160f, 0.255f, 0.075f, 0.275f, 0.030f, 0.24f);
                Plate(k, Slot.PaintDark, s, 0.268f, 0.375f, 0.085f, 0.300f, 0.028f, 0.24f);
            }

            // --- «Підборіддя»: світний прилад у масивній рамі ---
            k.PushOn(Hull, 0f, 0.315f, 0.010f);
            k.Use(Slot.Steel).Prism(new[] { new Vector2(-0.15f, -0.075f), new Vector2(0.15f, -0.075f), new Vector2(0.19f, 0f), new Vector2(0.16f, 0.085f), new Vector2(-0.16f, 0.085f), new Vector2(-0.19f, 0f) }, 0.10f, 0.014f, 0.88f);
            k.Use(Slot.Rubber).Box(0f, 0.004f, 0.050f, 0.20f, 0.105f, 0.014f, 0.004f);
            k.Use(Slot.Glow).Box(0f, 0.004f, 0.058f, 0.105f, 0.070f, 0.014f, 0.006f);
            k.Use(Slot.Hot).Box(-0.080f, 0.004f, 0.058f, 0.026f, 0.055f, 0.012f, 0.004f).Box(0.080f, 0.004f, 0.058f, 0.026f, 0.055f, 0.012f, 0.004f);
            k.Use(Slot.SteelDark).Studs(0f, 0f, 0.046f, 0.27f, 0.085f, 0.010f);
            k.Pop();

            // --- Груди: великі плити обабіч кабіни, на них — вставки, лампи й решітки ---
            foreach (float s in Sides)
            {
                Plate(k, Slot.Paint, s, 0.066f, 0.196f, 0.285f, 0.640f, 0.040f, 0.20f, 0.02f);
                Plate(k, Slot.PaintLight, s, 0.086f, 0.176f, 0.405f, 0.500f, 0.012f, 0.22f, 0f, 0f, 0.040f);
                Plate(k, Slot.PaintDark, s, 0.206f, 0.290f, 0.290f, 0.450f, 0.034f, 0.22f);

                k.PushOn(Hull, 0.112f * s, 0.352f, 0.040f);
                k.Use(Slot.Gold).Box(0f, 0f, 0f, 0.155f, 0.078f, 0.018f, 0.006f);
                k.Use(Slot.Rubber).Box(0f, 0f, 0.008f, 0.130f, 0.056f, 0.012f, 0.002f);
                k.Use(Slot.Orange).Vent(0f, 0f, 0.013f, 0.115f, 0.050f, 3, 0.012f, 0f);
                k.Pop();

                k.PushOn(Hull, 0.160f * s, 0.575f, 0.040f);
                k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.115f, 0.075f, 0.016f, 0.005f);
                k.Use(Slot.Orange).Box(0f, 0f, 0.010f, 0.085f, 0.046f, 0.012f, 0.005f);
                k.Use(Slot.Steel).Studs(0f, 0f, 0.008f, 0.095f, 0.058f, 0.0055f);
                k.Pop();

                // Плече корпусу: кільце кріплення руки.
                k.Push(0.47f * s, 0.62f, 0.02f, 0f, 0f, -90f * s);
                k.Use(Slot.Steel).Cylinder(0.225f, 0.215f, 0.11f, 30, 0.018f);
                k.Use(Slot.SteelDark).Cylinder(0.175f, 0.165f, 0.26f, 26, 0.012f);
                k.Use(Slot.Rubber).Torus(0.180f, 0.022f, 26, 8);
                k.Push(0f, 0.13f, 0f).Use(Slot.Rubber).Bellows(0.165f, 0.160f, 0f, 0.10f, 4, 0.10f, 24).Pop();
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5f;
                    k.Use(Slot.SteelDark).Bolt(Mathf.Sin(a) * 0.197f, 0.108f, Mathf.Cos(a) * 0.197f, 0.014f, 0.010f);
                }
                k.Pop();

                // Комір угорі й плити до спини.
                Plate(k, Slot.Paint, s, 0.098f, 0.232f, 0.680f, 0.872f, 0.036f, 0.24f);
                Plate(k, Slot.White, s, 0.128f, 0.202f, 0.715f, 0.805f, 0.012f, 0.26f, 0f, 0f, 0.036f);
                Plate(k, Slot.Paint, s, 0.242f, 0.352f, 0.735f, 0.880f, 0.034f, 0.24f);
                Plate(k, Slot.PaintDark, s, 0.362f, 0.492f, 0.735f, 0.885f, 0.034f, 0.22f);
                Plate(k, Slot.Paint, s, 0.300f, 0.392f, 0.315f, 0.700f, 0.036f, 0.20f);
                k.PushOn(Hull, 0.345f * s, 0.52f, 0.036f);
                k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.13f, 0.21f, 0.010f, 0.003f);
                k.Use(Slot.Steel).Vent(0f, 0f, 0.008f, 0.115f, 0.19f, 5, 0.022f, 24f);
                k.Pop();
            }

            BuildCockpit(k);
            BuildEngine(k);
            BuildRoof(k);
        }

        /// <summary>Плита броні по обидва боки корпусу: s — бік, u — від переду (0) до спини (0.5).</summary>
        private static void Plate(MeshKit k, Slot paint, float s, float u0, float u1, float y0, float y1, float thickness, float cut,
            float tipBottom = 0f, float tipTop = 0f, float lift = 0f) =>
            k.Use(paint).Plate(Hull, s > 0f ? u0 : -u1, s > 0f ? u1 : -u0, y0, y1, thickness, cut, tipBottom, tipTop, lift, 0.009f);

        /// <summary>Кабіна: масивна світла рама в гнізді корпусу, гранований скляний ліхтар із перемичками, замки, лампи.</summary>
        private static void BuildCockpit(MeshKit k)
        {
            k.Push(0f, 0.615f, 0.475f, -40f);
            k.Use(Slot.SteelDark).Prism(Octagon(0.275f, 0.270f, 0.11f, 0f), 0.16f, 0.014f, 0.96f);
            k.Use(Slot.White).Prism(Octagon(0.240f, 0.238f, 0.09f, 0f), 0.215f, 0.018f, 0.94f);
            k.Use(Slot.Rubber).Prism(Octagon(0.190f, 0.190f, 0.06f, 0f), 0.226f, 0.004f, 1f);
            k.Push(0f, 0.005f, 0.108f, 90f).Canopy(0.330f, 0.335f, 0.200f, 0.190f, 0.135f, 0.020f, 0.022f).Pop();
            foreach (float s in Sides)
            {
                k.Use(Slot.Paint).Box(0.232f * s, 0.085f, 0.095f, 0.050f, 0.115f, 0.040f, 0.010f);
                k.Use(Slot.Steel).Box(0.232f * s, -0.090f, 0.095f, 0.044f, 0.070f, 0.034f, 0.008f);
                k.Use(Slot.Orange).Box(0.232f * s, -0.010f, 0.098f, 0.026f, 0.046f, 0.030f, 0.005f);
                k.Use(Slot.Steel).Stud(0.155f * s, 0.212f, 0.106f, 0.012f, 0.007f).Stud(0.155f * s, -0.212f, 0.106f, 0.012f, 0.007f);
            }
            k.Use(Slot.Glow).Box(0f, -0.213f, 0.104f, 0.18f, 0.020f, 0.014f, 0.005f);
            k.Pop();
        }

        private static Vector2[] Octagon(float x, float y, float cut, float shiftY) => new[]
        {
            new Vector2(-x + cut, -y + shiftY), new Vector2(x - cut, -y + shiftY), new Vector2(x, -y + cut + shiftY), new Vector2(x, y - cut + shiftY),
            new Vector2(x - cut, y + shiftY), new Vector2(-x + cut, y + shiftY), new Vector2(-x, y - cut + shiftY), new Vector2(-x, -y + cut + shiftY)
        };

        /// <summary>Реактор на спині: блок із приладами, світна решітка, радіатори, два вихлопи, шланги.</summary>
        private static void BuildEngine(MeshKit k)
        {
            k.Use(Slot.SteelDark).Block(0f, 0.16f, -0.52f, 0.46f, 0.26f, 0.56f, 0.24f, 0.60f, 0.035f, 0f, 0.05f);
            foreach (float s in Sides) // кожух реактора
            {
                k.Use(Slot.Paint).Block(0.275f * s, 0.20f, -0.50f, 0.085f, 0.27f, 0.105f, 0.23f, 0.50f, 0.018f, 0f, 0.05f);
                k.Use(Slot.White).Block(0.275f * s, 0.695f, -0.45f, 0.090f, 0.20f, 0.070f, 0.15f, 0.035f, 0.008f);
            }
            k.Push(0f, 0.46f, -0.655f, -5f, 180f, 0f);
            k.Greeble(0f, -0.21f, -0.005f, 0.44f, 0.12f, 5, 0.075f, 0.045f);
            k.Use(Slot.Steel).Prism(Octagon(0.175f, 0.145f, 0.05f, 0f), 0.05f, 0.010f, 0.94f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0.022f, 0.27f, 0.215f, 0.012f, 0.003f);
            k.Use(Slot.Glow).Box(0f, 0f, 0.026f, 0.235f, 0.180f, 0.010f, 0.004f);
            k.Use(Slot.SteelDark).Vent(0f, 0f, 0.040f, 0.265f, 0.205f, 5, 0.026f, 28f);
            k.Use(Slot.Steel).Studs(0f, 0f, 0.026f, 0.305f, 0.20f, 0.010f);
            foreach (float s in Sides)
            {
                // Ребристі радіатори обабіч.
                k.Use(Slot.Rubber).Box(0.212f * s, 0.01f, 0.012f, 0.060f, 0.29f, 0.03f, 0.005f);
                k.Use(Slot.Steel);
                for (int i = 0; i < 7; i++) k.Box(0.212f * s, -0.115f + i * 0.042f, 0.032f, 0.055f, 0.017f, 0.050f, 0.003f);
            }
            k.Pop();
            foreach (float s in Sides)
            {
                // Вихлопні труби: гнуте коліно, теплозахисний кожух, розпечене нутро.
                k.Push(0.21f * s, 0.74f, -0.60f, -24f, 0f, -6f * s);
                k.Use(Slot.SteelDark).Cylinder(0.105f, 0.095f, 0.07f, 20, 0.014f, -0.03f);
                k.Use(Slot.Steel).Pipe(0.080f, 0.058f, 0.36f, 20, 0.012f, 0.16f);
                k.Use(Slot.Gold).Cylinder(0.084f, 0.084f, 0.022f, 20, 0.005f, 0.06f);
                k.Use(Slot.Orange).Cylinder(0.054f, 0.054f, 0.012f, 16, 0f, 0.205f);
                k.Use(Slot.SteelDark);
                for (int i = 0; i < 6; i++) k.Push(0f, 0.20f, 0f, 0f, i * 60f, 0f).Box(0f, 0f, 0.083f, 0.030f, 0.13f, 0.016f, 0.005f).Pop();
                k.Use(Slot.Steel).Cylinder(0.090f, 0.090f, 0.026f, 20, 0.006f, 0.285f);
                k.Pop();
                k.Hose(0.026f, Slot.Rubber, new Vector3(0.25f * s, 0.26f, -0.60f), new Vector3(0.40f * s, 0.22f, -0.62f), new Vector3(0.50f * s, 0.34f, -0.46f), new Vector3(0.49f * s, 0.47f, -0.26f));
                k.Hose(0.018f, Slot.Orange, new Vector3(0.25f * s, 0.20f, -0.58f), new Vector3(0.36f * s, 0.13f, -0.56f), new Vector3(0.45f * s, 0.20f, -0.40f), new Vector3(0.43f * s, 0.29f, -0.25f));
            }
        }

        /// <summary>Дах: люк, перископ, антени, кріплення гармат.</summary>
        private static void BuildRoof(MeshKit k)
        {
            k.Push(0f, 0.925f, -0.10f);
            k.Use(Slot.Steel).Ngon(8, 0.185f, 0.170f, 0.035f, 0.010f, 22.5f);
            k.Use(Slot.PaintDark).Ngon(8, 0.140f, 0.125f, 0.035f, 0.012f, 22.5f, 0.030f);
            for (int i = 0; i < 8; i++) k.Use(Slot.SteelDark).Push(0f, 0.035f, 0f, 0f, i * 45f, 0f).Bolt(0f, 0f, 0.150f, 0.011f, 0.008f).Pop();
            k.Use(Slot.White).Box(0f, 0.072f, 0f, 0.13f, 0.014f, 0.022f, 0.005f);
            k.Use(Slot.Steel).Torus(0.050f, 0.009f, 18, 6);
            k.Pop();

            // Датчик-перископ і дві антени.
            k.Push(0.13f, 0.90f, 0.10f, 0f, 14f, 0f);
            k.Use(Slot.SteelDark).Cylinder(0.030f, 0.026f, 0.06f, 14, 0.006f);
            k.Use(Slot.Steel).Box(0f, 0.085f, 0f, 0.085f, 0.060f, 0.075f, 0.012f);
            k.Use(Slot.Glow).Box(0f, 0.086f, 0.038f, 0.055f, 0.028f, 0.010f, 0.004f);
            k.Pop();
            k.Push(-0.13f, 0.90f, -0.30f, -10f);
            k.Use(Slot.Steel).Cylinder(0.026f, 0.020f, 0.07f, 12, 0.006f);
            k.Use(Slot.Rubber).Cylinder(0.011f, 0.005f, 0.60f, 8, 0f, 0.05f);
            k.Use(Slot.Glow).Push(0f, 0.65f, 0f).Ball(0.018f, 10, 6).Pop();
            k.Pop();
            k.Push(-0.07f, 0.90f, -0.33f, -16f, 0f, 6f).Use(Slot.Rubber).Cylinder(0.008f, 0.004f, 0.36f, 8, 0f).Pop();
        }

        // ---------- Рука-гармата ----------

        private static void BuildArm(MeshKit k, bool numbered)
        {
            k.Push(0f, 0f, 0f, 0f, 0f, -90f).Hub(0.165f, 0.26f, Slot.Steel, Slot.PaintDark).Pop();

            // Наплічник: темна основа й плити поверх; камера дивиться згори, тому найбагатший — верх.
            k.Push(0.12f, 0.02f, 0f, 0f, 0f, -8f);
            var shell = Form.Egg(new Vector3(0f, -0.10f, 0f), 0.275f, 0.375f, 0.10f, 0.400f, 0.390f, 3.4f, 0f, 90f);
            k.Use(Slot.SteelDark).Loft(shell, 36, 1);
            k.Use(Slot.Paint);
            k.Plate(shell, -0.120f, 0.120f, -0.075f, 0.165f, 0.032f, 0.16f, 0f, 0f, 0f, 0.009f);  // перед
            k.Plate(shell, 0.380f, 0.620f, -0.075f, 0.165f, 0.032f, 0.16f, 0f, 0f, 0f, 0.009f);   // зад
            k.Plate(shell, 0.128f, 0.372f, -0.075f, 0.170f, 0.040f, 0.14f, 0f, 0f, 0f, 0.010f);   // зовнішній бік
            k.Use(Slot.PaintDark).Plate(shell, 0.170f, 0.330f, -0.045f, 0.105f, 0.014f, 0.22f, 0f, 0f, 0.040f);
            k.PushOn(shell, 0.5f, 0.040f, 0.032f); // ззаду — решітка й габаритний вогник
            k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.20f, 0.105f, 0.016f, 0.006f);
            k.Use(Slot.Steel).Vent(-0.030f, 0f, 0.010f, 0.105f, 0.085f, 4, 0.016f, 22f);
            k.Use(Slot.Orange).Box(0.062f, 0f, 0.010f, 0.036f, 0.060f, 0.012f, 0.005f);
            k.Pop();
            k.Use(Slot.White).Band(shell, -0.088f, 0.030f, 0.050f);
            // Верхня кришка — пласка плита з номером або смугами.
            k.Use(Slot.Paint).Slab(new[] { new Vector2(-0.16f, -0.31f), new Vector2(0.13f, -0.31f), new Vector2(0.205f, -0.23f), new Vector2(0.205f, 0.23f), new Vector2(0.13f, 0.32f), new Vector2(-0.16f, 0.32f), new Vector2(-0.225f, 0.23f), new Vector2(-0.225f, -0.23f) }, 0.165f, 0.120f, 0.030f);
            k.Push(-0.005f, 0.288f, 0.01f, -90f, 180f, 0f); // читається ззаду — звідти дивиться гравець
            k.Use(Slot.White);
            if (numbered) k.Digits("01", 0f, 0f, 0f, 0.21f, 0.010f);
            else k.Box(0f, 0.055f, 0f, 0.34f, 0.035f, 0.010f, 0.003f).Box(0f, 0f, 0f, 0.34f, 0.035f, 0.010f, 0.003f).Box(0f, -0.055f, 0f, 0.34f, 0.035f, 0.010f, 0.003f);
            k.Pop();
            foreach (float z in new[] { -0.235f, 0.250f })
                foreach (float x in new[] { -0.15f, 0.13f }) k.Use(Slot.Steel).Bolt(x, 0.284f, z, 0.014f, 0.010f);

            // Помаранчева решітка спереду, габаритний ліхтар збоку.
            k.PushOn(shell, 0f, 0.030f, 0.032f);
            k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.225f, 0.110f, 0.016f, 0.006f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0.006f, 0.190f, 0.080f, 0.012f, 0.002f);
            k.Use(Slot.Orange);
            for (int i = 0; i < 5; i++) k.Push(-0.070f + i * 0.035f, 0f, 0.012f, 0f, 0f, -18f).Box(0f, 0f, 0f, 0.015f, 0.070f, 0.010f, 0.003f).Pop();
            k.Pop();
            k.PushOn(shell, 0.25f, 0.020f, 0.052f);
            k.Use(Slot.Steel).Push(0f, 0f, 0f, 90f).Cylinder(0.040f, 0.036f, 0.018f, 18, 0.005f).Pop();
            k.Use(Slot.Glow).Push(0f, 0f, 0.012f, 90f).Cylinder(0.025f, 0.020f, 0.014f, 16, 0.004f).Pop();
            k.Pop();
            k.Pop();

            // Плече: дві тяги, поршень, кабель живлення.
            k.Use(Slot.SteelDark).Box(0.06f, -0.17f, -0.10f, 0.055f, 0.26f, 0.075f, 0.014f).Box(0.18f, -0.17f, -0.10f, 0.055f, 0.26f, 0.075f, 0.014f);
            k.Use(Slot.Steel).Box(0.12f, -0.15f, 0.06f, 0.15f, 0.20f, 0.12f, 0.022f);
            k.Piston(new Vector3(0.12f, -0.02f, 0.15f), new Vector3(0.12f, -0.20f, 0.33f), 0.032f);
            k.Hose(0.022f, Slot.Rubber, new Vector3(0f, -0.06f, -0.13f), new Vector3(-0.09f, -0.16f, -0.26f), new Vector3(-0.09f, -0.30f, -0.25f), new Vector3(-0.03f, -0.36f, -0.12f));

            BuildGun(k);
        }

        /// <summary>Корпус гармати вздовж осі Z: заокруглений блок із плитами, котушками й решітками.</summary>
        private static void BuildGun(MeshKit k)
        {
            var body = new Form(
                Form.At(0.00f, 0.115f, 0.115f, 0.120f, 3.2f), Form.At(0.07f, 0.155f, 0.150f, 0.155f, 3.8f),
                Form.At(0.45f, 0.180f, 0.165f, 0.175f, 4.0f), Form.At(0.80f, 0.170f, 0.160f, 0.165f, 3.8f), Form.At(0.90f, 0.150f, 0.145f, 0.150f, 3.4f));
            k.Push(0.12f, -0.33f, -0.33f, 90f); // Y форми дивиться вперед, «перед» форми — донизу
            k.Use(Slot.SteelDark).Loft(body, 32, 2);
            k.Use(Slot.Paint).Plate(body, 0.375f, 0.625f, 0.10f, 0.50f, 0.028f, 0.16f, 0f, 0f, 0f, 0.008f);
            k.Use(Slot.PaintDark).Plate(body, 0.390f, 0.610f, 0.525f, 0.80f, 0.024f, 0.18f, 0f, 0f, 0f, 0.008f);
            foreach (float s in Sides)
            {
                float a = s > 0f ? 0.155f : -0.355f, b = s > 0f ? 0.355f : -0.155f;
                k.Use(Slot.Paint).Plate(body, a, b, 0.12f, 0.34f, 0.026f, 0.22f, 0f, 0f, 0f, 0.008f);
                // Енергокотушки у віконці.
                k.PushOn(body, 0.25f * s, 0.54f, 0.002f);
                k.Use(Slot.Steel).Box(0f, 0f, 0f, 0.180f, 0.335f, 0.034f, 0.010f);
                k.Use(Slot.Rubber).Box(0f, 0f, 0.012f, 0.125f, 0.285f, 0.020f, 0.004f);
                k.Use(Slot.Glow);
                for (int i = 0; i < 5; i++) k.Box(0f, -0.108f + i * 0.054f, 0.020f, 0.095f, 0.026f, 0.016f, 0.006f);
                k.Use(Slot.SteelDark).Studs(0f, 0f, 0.015f, 0.152f, 0.310f, 0.009f);
                k.Pop();
            }
            // Низ: прилади, магазин.
            k.PushOn(body, 0f, 0.36f, 0f).Greeble(0f, 0f, 0f, 0.20f, 0.44f, 31, 0.095f, 0.050f).Pop();
            k.PushOn(body, 0f, 0.71f, 0f).Use(Slot.Steel).Box(0f, 0f, 0.030f, 0.17f, 0.15f, 0.085f, 0.016f).Use(Slot.Orange).Box(0f, 0f, 0.074f, 0.10f, 0.022f, 0.008f, 0.003f).Pop();
            // Передній і задній фланці.
            k.Use(Slot.Steel).Push(0f, 0.86f, 0f).Ngon(8, 0.205f, 0.190f, 0.085f, 0.014f, 22.5f).Pop();
            for (int i = 0; i < 8; i++) k.Use(Slot.SteelDark).Push(0f, 0.944f, 0f, 0f, i * 45f, 0f).Bolt(0f, 0f, 0.160f, 0.014f, 0.010f).Pop();
            k.Use(Slot.Paint).Push(0f, -0.030f, 0f).Ngon(8, 0.125f, 0.165f, 0.105f, 0.018f, 22.5f).Pop();
            k.Use(Slot.Steel).Cylinder(0.078f, 0.090f, 0.030f, 20, 0.008f, -0.048f);
            k.Use(Slot.Orange).Cylinder(0.044f, 0.050f, 0.012f, 16, 0.003f, -0.056f);
            k.Pop();
        }

        private static void BuildBarrels(MeshKit k)
        {
            foreach (float y in new[] { 0.092f, -0.092f })
            {
                k.Push(0f, y, 0f, 90f, 0f, 0f);
                k.Use(Slot.SteelDark).Cylinder(0.082f, 0.078f, 0.13f, 22, 0.012f);
                k.Use(Slot.Steel).Cylinder(0.060f, 0.056f, 0.56f, 20, 0.008f);
                // Кожух охолодження: поздовжні ребра між двома кільцями.
                k.Use(Slot.Steel).Cylinder(0.080f, 0.080f, 0.026f, 22, 0.006f, 0.175f).Cylinder(0.080f, 0.080f, 0.026f, 22, 0.006f, 0.395f);
                k.Use(Slot.SteelDark);
                for (int i = 0; i < 8; i++) k.Push(0f, 0.30f, 0f, 0f, i * 45f, 0f).Box(0f, 0f, 0.068f, 0.018f, 0.21f, 0.020f, 0.004f).Pop();
                k.Use(Slot.Glow).Cylinder(0.063f, 0.063f, 0.012f, 20, 0f, 0.225f).Cylinder(0.063f, 0.063f, 0.012f, 20, 0f, 0.295f).Cylinder(0.063f, 0.063f, 0.012f, 20, 0f, 0.365f);
                // Дульне гальмо з прорізами.
                k.Push(0f, 0.45f, 0f);
                k.Use(Slot.SteelDark).Pipe(0.090f, 0.058f, 0.22f, 24, 0.014f, 0.16f);
                k.Use(Slot.Steel).Cylinder(0.096f, 0.096f, 0.022f, 24, 0.006f, 0.020f);
                k.Use(Slot.Rubber);
                foreach (float a in new[] { 0f, 90f, 180f, 270f }) k.Push(0f, 0.115f, 0f, 0f, a + 45f, 0f).Box(0f, 0f, 0.086f, 0.030f, 0.075f, 0.012f, 0.003f).Pop();
                k.Use(Slot.Glow).Cylinder(0.055f, 0.055f, 0.012f, 18, 0f, 0.062f);
                k.Pop();
                k.Pop();
            }
            // Стяжка між стволами.
            k.Use(Slot.Gold).Box(0f, 0f, 0.185f, 0.050f, 0.16f, 0.050f, 0.010f);
            k.Use(Slot.Steel).Box(0f, 0f, 0.41f, 0.060f, 0.14f, 0.040f, 0.010f);
            k.Hose(0.012f, Slot.Orange, new Vector3(0.075f, 0.03f, 0.02f), new Vector3(0.105f, 0f, 0.12f), new Vector3(0.100f, 0f, 0.26f), new Vector3(0.045f, 0f, 0.40f));
        }

        // ---------- Рейкова гармата на плечі ----------

        private static void BuildPod(MeshKit k)
        {
            // Лафет.
            k.Use(Slot.SteelDark).Block(0f, -0.06f, 0f, 0.20f, 0.26f, 0.15f, 0.20f, 0.14f, 0.018f);
            k.Push(0.03f, 0.10f, 0f, 0f, 0f, 90f).Hub(0.075f, 0.25f, Slot.Steel, Slot.SteelDark, false, 5).Pop();
            k.Piston(new Vector3(0.03f, -0.02f, 0.13f), new Vector3(0.03f, 0.10f, 0.30f), 0.022f);

            k.Push(0.03f, 0.20f, 0.10f, -4f);
            // Казенник і дві напрямні, між якими світиться розрядна камера.
            k.Use(Slot.Paint).Box(0f, 0.005f, -0.26f, 0.235f, 0.235f, 0.36f, 0.030f);
            k.Use(Slot.PaintLight).Box(0f, 0.122f, -0.26f, 0.13f, 0.018f, 0.25f, 0.006f);
            k.Use(Slot.SteelDark).Box(0f, 0f, 0.22f, 0.130f, 0.140f, 0.70f, 0.012f);
            k.Use(Slot.Glow).Box(0f, 0f, 0.25f, 0.146f, 0.046f, 0.46f, 0.010f);
            foreach (float y in new[] { 0.082f, -0.082f })
            {
                k.Use(Slot.Steel).Block(0f, y - 0.034f, 0.27f, 0.200f, 0.88f, 0.185f, 0.86f, 0.068f, 0.014f);
                k.Use(Slot.SteelDark);
                for (int i = 0; i < 5; i++) k.Box(0f, y * 1.38f, 0.02f + i * 0.125f, 0.120f, 0.020f, 0.052f, 0.005f);
            }
            // Стяжні скоби.
            k.Use(Slot.Paint).Box(0f, 0f, 0.030f, 0.225f, 0.255f, 0.075f, 0.016f).Box(0f, 0f, 0.495f, 0.218f, 0.245f, 0.060f, 0.014f);
            k.Use(Slot.Orange).Box(0f, 0.130f, 0.030f, 0.10f, 0.010f, 0.030f, 0.003f);
            // Дуло.
            k.Use(Slot.SteelDark).Box(0f, 0f, 0.675f, 0.215f, 0.235f, 0.110f, 0.020f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0.732f, 0.135f, 0.135f, 0.010f, 0.003f);
            k.Use(Slot.Glow).Box(0f, 0f, 0.735f, 0.095f, 0.095f, 0.012f, 0.010f);
            // Задня частина: конденсатори й кабель до корпусу.
            k.Push(0f, 0.005f, -0.445f, 0f, 180f, 0f).Greeble(0f, 0f, 0f, 0.19f, 0.19f, 44, 0.07f, 0.045f).Pop();
            foreach (float y in new[] { 0.055f, -0.045f }) k.Push(0.135f, y, -0.36f, 90f).Use(Slot.Gold).Cylinder(0.036f, 0.036f, 0.20f, 16, 0.008f).Use(Slot.Rubber).Cylinder(0.038f, 0.038f, 0.022f, 16, 0.004f, 0.03f).Cylinder(0.038f, 0.038f, 0.022f, 16, 0.004f, 0.15f).Pop();
            k.Pop();
            k.Hose(0.020f, Slot.Rubber, new Vector3(0.02f, 0.22f, -0.38f), new Vector3(-0.02f, 0.14f, -0.48f), new Vector3(-0.05f, 0.00f, -0.42f), new Vector3(-0.06f, -0.06f, -0.28f));
        }

        // ---------- Ноги ----------

        private static void BuildThigh(MeshKit k)
        {
            k.Push(0f, 0f, 0f, 0f, 0f, 90f).Hub(0.180f, 0.32f, Slot.Steel, Slot.Paint, true, 8).Pop();

            var frame = new Form(
                Form.At(-0.70f, 0.115f, 0.115f, 0.105f, 3f), Form.At(-0.52f, 0.145f, 0.150f, 0.125f, 3.2f),
                Form.At(-0.28f, 0.165f, 0.180f, 0.150f, 3.2f), Form.At(-0.12f, 0.150f, 0.165f, 0.145f, 3f));
            k.Use(Slot.SteelDark).Loft(frame, 26, 2);
            // Передня плита з накладкою, бічні плити, смуга заклепок.
            k.Use(Slot.Paint).Plate(frame, -0.165f, 0.165f, -0.635f, -0.185f, 0.042f, 0.18f, 0.03f, 0.03f, 0.004f, 0.010f);
            k.Use(Slot.PaintLight).Plate(frame, -0.088f, 0.088f, -0.560f, -0.300f, 0.014f, 0.22f, 0.02f, 0f, 0.046f);
            k.Use(Slot.PaintDark).Plate(frame, 0.190f, 0.345f, -0.590f, -0.225f, 0.034f, 0.22f, 0f, 0f, 0.004f, 0.009f);
            k.Use(Slot.PaintDark).Plate(frame, -0.345f, -0.190f, -0.560f, -0.250f, 0.022f, 0.22f, 0f, 0f, 0.002f);
            k.PushOn(frame, 0.268f, -0.41f, 0.038f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.085f, 0.180f, 0.010f, 0.003f);
            k.Use(Slot.Steel).Vent(0f, 0f, 0.006f, 0.072f, 0.160f, 5, 0.014f, 20f);
            k.Pop();
            k.PushOn(frame, 0f, -0.245f, 0.046f).Use(Slot.Orange).Box(0f, 0f, 0.002f, 0.10f, 0.022f, 0.010f, 0.004f).Pop();
            k.PushOn(frame, 0f, -0.44f, 0.060f).Use(Slot.Steel).Studs(0f, 0f, 0f, 0.115f, 0.20f, 0.009f).Pop();

            // Гідравліка ззаду й шланг.
            k.Piston(new Vector3(0.075f, -0.13f, -0.165f), new Vector3(0.065f, -0.66f, -0.150f), 0.036f, Slot.Steel, 0.54f);
            k.Piston(new Vector3(-0.075f, -0.13f, -0.165f), new Vector3(-0.065f, -0.66f, -0.150f), 0.036f, Slot.Steel, 0.54f);
            k.Hose(0.017f, Slot.Rubber, new Vector3(0.12f, -0.16f, 0.12f), new Vector3(0.215f, -0.24f, 0.08f), new Vector3(0.225f, -0.48f, 0.05f), new Vector3(0.15f, -0.68f, 0.03f));
        }

        private static void BuildShin(MeshKit k)
        {
            // Коліно: великий шарнір і щиток.
            k.Push(0f, 0f, 0f, 0f, 0f, 90f).Hub(0.140f, 0.36f, Slot.Steel, Slot.PaintDark, true, 6).Pop();
            var cap = Form.Egg(new Vector3(0f, -0.02f, 0.02f), 0.150f, 0.180f, 0.190f, 0.185f, 0.12f, 3f, -75f, 75f);
            k.Use(Slot.White).Plate(cap, -0.17f, 0.17f, -0.165f, 0.125f, 0.034f, 0.26f, 0.02f, 0.02f, 0f, 0.010f);
            k.Use(Slot.Paint).Plate(cap, -0.075f, 0.075f, -0.110f, 0.070f, 0.012f, 0.25f, 0f, 0f, 0.034f);

            var boot = new Form(
                Form.At(-0.73f, 0.155f, 0.180f, 0.175f, 3f), Form.At(-0.62f, 0.190f, 0.225f, 0.215f, 3.4f),
                Form.At(-0.40f, 0.180f, 0.205f, 0.230f, 3.4f), Form.At(-0.22f, 0.145f, 0.160f, 0.185f, 3.2f), Form.At(-0.10f, 0.115f, 0.125f, 0.125f, 3f));
            k.Use(Slot.SteelDark).Loft(boot, 28, 2);
            // Щиток гомілки з двох шарів, литкові плити з «зябрами», що світяться.
            k.Use(Slot.Paint).Plate(boot, -0.150f, 0.150f, -0.690f, -0.225f, 0.040f, 0.18f, 0f, 0.03f, 0.004f, 0.010f);
            k.Use(Slot.PaintDark).Plate(boot, -0.075f, 0.075f, -0.615f, -0.330f, 0.014f, 0.22f, 0.02f, 0.02f, 0.044f);
            foreach (float s in Sides)
            {
                float a = s > 0f ? 0.170f : -0.360f, b = s > 0f ? 0.360f : -0.170f;
                k.Use(Slot.Paint).Plate(boot, a, b, -0.680f, -0.245f, 0.034f, 0.20f, 0f, 0f, 0.002f, 0.010f);
                k.PushOn(boot, 0.262f * s, -0.455f, 0.036f);
                k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.130f, 0.235f, 0.014f, 0.005f);
                k.Use(Slot.Glow).Box(0f, 0f, 0.003f, 0.090f, 0.195f, 0.012f, 0.004f);
                k.Use(Slot.Steel).Vent(0f, 0f, 0.013f, 0.105f, 0.205f, 4, 0.020f, 26f);
                k.Pop();
                k.Use(Slot.PaintDark).Plate(boot, s > 0f ? 0.378f : -0.455f, s > 0f ? 0.455f : -0.378f, -0.660f, -0.290f, 0.030f, 0.24f, 0f, 0f, 0.002f);
                k.PushOn(boot, 0.245f * s, -0.635f, 0.036f).Use(Slot.Steel).Studs(0f, 0f, 0f, 0.17f, 0.03f, 0.009f).Pop();
            }
            k.PushOn(boot, 0f, -0.655f, 0.044f).Hazard(0f, 0f, 0.002f, 0.215f, 0.038f, 6).Pop();
            // Ззаду: поршень п'яти й прилади.
            k.PushOn(boot, 0.5f, -0.42f, 0f).Greeble(0f, 0f, 0f, 0.115f, 0.30f, 57, 0.075f, 0.040f).Pop();
            k.Piston(new Vector3(0f, -0.12f, -0.150f), new Vector3(0f, -0.70f, -0.265f), 0.038f, Slot.Steel, 0.5f);
            k.Push(0f, -ShinLength, 0f, 0f, 0f, 90f).Hub(0.105f, 0.36f, Slot.Steel, Slot.SteelDark, false, 5).Pop();
        }

        private static void BuildFoot(MeshKit k)
        {
            // Міст ступні з бронею зверху.
            k.Use(Slot.SteelDark).Block(0f, -0.135f, 0.00f, 0.40f, 0.44f, 0.26f, 0.26f, 0.16f, 0.030f);
            k.Use(Slot.Paint).Block(0f, -0.075f, 0.165f, 0.335f, 0.20f, 0.225f, 0.10f, 0.115f, 0.024f, 0f, -0.055f);
            k.Use(Slot.Orange).Box(0f, -0.030f, 0.262f, 0.115f, 0.020f, 0.014f, 0.004f);
            foreach (float s in Sides)
            {
                k.Use(Slot.PaintDark).Block(0.195f * s, -0.150f, -0.02f, 0.065f, 0.30f, 0.050f, 0.20f, 0.125f, 0.016f, -0.02f * s, 0f);
                Toe(k, 0.150f * s, 0.215f, 13f * s, 1f, true);
            }
            Toe(k, 0f, 0.250f, 0f, 0.92f, false);
            Toe(k, 0f, -0.190f, 180f, 0.80f, true);
        }

        /// <summary>Палець-пазур: шарнір, фаланга з бронею, сталевий кіготь, гумова підошва.</summary>
        private static void Toe(MeshKit k, float x, float z, float turn, float size, bool armour)
        {
            k.Push(new Vector3(x, -0.20f, z), new Vector3(0f, turn, 0f), Vector3.one * size);
            k.Push(0f, 0.085f, 0f, 0f, 0f, 90f).Hub(0.062f, 0.165f, Slot.Steel, Slot.SteelDark, false, 4).Pop();
            k.Push(0f, 0f, 0f, 0f, -90f, 0f); // контур у площині «вперед — угору»
            k.Use(Slot.SteelDark).Prism(new[] { new Vector2(-0.03f, 0.022f), new Vector2(0.20f, 0.018f), new Vector2(0.23f, 0.070f), new Vector2(0.10f, 0.125f), new Vector2(-0.02f, 0.130f) }, 0.130f, 0.012f);
            k.Use(Slot.Steel).Prism(new[] { new Vector2(0.17f, 0.012f), new Vector2(0.345f, 0.000f), new Vector2(0.330f, 0.030f), new Vector2(0.245f, 0.085f), new Vector2(0.180f, 0.100f) }, 0.118f, 0.014f);
            k.Use(armour ? Slot.Paint : Slot.White).Prism(new[] { new Vector2(0.035f, 0.108f), new Vector2(0.175f, 0.062f), new Vector2(0.200f, 0.092f), new Vector2(0.115f, 0.150f), new Vector2(0.020f, 0.160f) }, 0.150f, 0.014f);
            k.Use(Slot.Rubber).Prism(new[] { new Vector2(-0.05f, 0f), new Vector2(0.21f, 0f), new Vector2(0.19f, 0.030f), new Vector2(-0.04f, 0.030f) }, 0.150f, 0.006f);
            for (int i = 0; i < 4; i++) k.Prism(new[] { new Vector2(-0.030f + i * 0.058f, -0.006f), new Vector2(0.002f + i * 0.058f, -0.006f), new Vector2(0.000f + i * 0.058f, 0.012f), new Vector2(-0.028f + i * 0.058f, 0.012f) }, 0.156f, 0.003f);
            k.Pop();
            k.Pop();
        }
    }
}
