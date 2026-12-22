using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Піхота. Скелет однаковий (таз, груди, голова, руки й ноги з двох кісток, зброя), а броня різна: «Спектр» —
    /// кремезний штурмовик із плазмовою гвинтівкою, «Тінь» — стрункий кібер-ніндзя з енергокатаною. Тіло — плавні
    /// форми темного костюма, поверх них лягають вигнуті бронеплити, ремені, підсумки, прилади. Зброя висить на
    /// грудях окремою кісткою, а руки самі дотягуються до точок хвату (GripR, GripL).
    /// </summary>
    public static class SoldierModel
    {
        public const float ThighLength = 0.40f, ShinLength = 0.38f;
        public const float UpperArmLength = 0.30f, ForearmLength = 0.29f;
        public const float AnkleHeight = 0.11f;

        private static readonly float[] Sides = { -1f, 1f };

        /// <summary>Скелет: порожні кістки на своїх місцях. shoulder, hipWidth — пів ширини плечей і таза.</summary>
        private static ModelBuilder Skeleton(string name, float hipHeight, float shoulder, float hipWidth)
        {
            var model = new ModelBuilder(name);
            model.Bone("Hips", "", 0f, hipHeight, 0f);
            model.Bone("Chest", "Hips", 0f, 0.15f, 0f);
            model.Bone("Head", "Chest", 0f, 0.50f, 0.02f);
            foreach (string side in new[] { "L", "R" })
            {
                float s = side == "L" ? -1f : 1f;
                model.Bone("UpperArm" + side, "Chest", shoulder * s, 0.38f, 0f, -14f, 0f, 9f * s);
                model.Bone("Pad" + side, "Chest", shoulder * s, 0.38f, 0f, 0f, 0f, 6f * s); // наплічник іде за рукою лише частково
                model.Bone("Forearm" + side, "UpperArm" + side, 0f, -UpperArmLength, 0f, -55f);
                model.Bone("Hand" + side, "Forearm" + side, 0f, -ForearmLength, 0f);
                model.Bone("Thigh" + side, "Hips", hipWidth * s, -0.03f, 0f, -14f);
                model.Bone("Shin" + side, "Thigh" + side, 0f, -ThighLength, 0f, 28f);
                model.Bone("Foot" + side, "Shin" + side, 0f, -ShinLength, 0f, -14f);
            }
            model.Bone("Weapon", "Chest", 0.10f, 0.12f, 0.34f, 12f, -28f, 0f);
            return model;
        }

        /// <summary>Конструктор кістки; для лівого боку — дзеркальний, щоб деталі описувати один раз.</summary>
        private static MeshKit Mirrored(ModelBuilder model, string bone, bool left)
        {
            MeshKit kit = model.Kit(bone);
            return left ? kit.PushMirror() : kit.Push(Vector3.zero);
        }

        /// <summary>Підсумок на ремені: корпус, клапан, защіпка.</summary>
        private static void Pouch(MeshKit k, Form form, float u, float y, float width, float height, float depth, Slot flap)
        {
            k.PushOn(form, u, y, 0.012f);
            k.Use(Slot.SteelDark).Box(0f, 0f, depth * 0.5f, width, height, depth, 0.010f);
            k.Use(flap).Block(0f, height * 0.08f, depth * 0.52f, width * 1.08f, depth * 1.12f, width * 1.02f, depth * 0.96f, height * 0.48f, 0.007f);
            k.Use(Slot.Gold).Box(0f, height * 0.10f, depth * 1.09f, width * 0.26f, height * 0.20f, 0.008f, 0.002f);
            k.Pop();
        }

        // ================= Спектр =================

        public static ModelBuilder Trooper(string name)
        {
            ModelBuilder model = Skeleton(name, 0.86f, 0.36f, 0.155f);
            BuildTrooperHips(model.Kit("Hips"));
            BuildTrooperChest(model.Kit("Chest"));
            BuildTrooperHead(model.Kit("Head"));
            foreach (string side in new[] { "L", "R" })
            {
                bool left = side == "L";
                BuildTrooperArm(Mirrored(model, "UpperArm" + side, left), Mirrored(model, "Forearm" + side, left), Mirrored(model, "Hand" + side, left));
                BuildTrooperPad(Mirrored(model, "Pad" + side, left));
                BuildTrooperLeg(Mirrored(model, "Thigh" + side, left), Mirrored(model, "Shin" + side, left), Mirrored(model, "Foot" + side, left));
            }
            BuildRifle(model);
            return model;
        }

        private static void BuildTrooperHips(MeshKit k)
        {
            var pelvis = new Form(
                Form.At(-0.17f, 0.060f, 0.075f, 0.075f, 2.4f), Form.At(-0.10f, 0.140f, 0.115f, 0.125f, 2.6f),
                Form.At(0.00f, 0.172f, 0.130f, 0.140f, 2.6f), Form.At(0.09f, 0.158f, 0.120f, 0.125f, 2.5f));
            k.Use(Slot.Rubber).Loft(pelvis, 24, 2);
            k.Use(Slot.Paint).Plate(pelvis, -0.090f, 0.090f, -0.140f, 0.012f, 0.024f, 0.28f, 0.03f);
            k.Use(Slot.PaintLight).Plate(pelvis, -0.042f, 0.042f, -0.105f, -0.028f, 0.009f, 0.25f, 0.015f, 0f, 0.024f);
            k.Use(Slot.Paint).Twin(pelvis, 0.155f, 0.320f, -0.115f, 0.010f, 0.026f, 0.24f, 0.02f, 0f, 0.012f);
            k.Use(Slot.PaintDark).Plate(pelvis, 0.415f, 0.585f, -0.110f, 0.010f, 0.022f, 0.26f, 0.02f);

            // Ремінь із пряжкою й підсумками.
            k.Use(Slot.SteelDark).Band(pelvis, 0.045f, 0.058f, 0.020f);
            k.PushOn(pelvis, 0f, 0.045f, 0.020f);
            k.Use(Slot.Steel).Box(0f, 0f, 0f, 0.100f, 0.064f, 0.020f, 0.007f);
            k.Use(Slot.Glow).Box(0f, 0f, 0.012f, 0.046f, 0.024f, 0.008f, 0.003f);
            k.Use(Slot.SteelDark).Studs(0f, 0f, 0.010f, 0.076f, 0.042f, 0.006f);
            k.Pop();
            foreach (float s in Sides)
            {
                Pouch(k, pelvis, 0.125f * s, 0.030f, 0.066f, 0.088f, 0.042f, Slot.PaintDark);
                Pouch(k, pelvis, 0.250f * s, 0.030f, 0.074f, 0.096f, 0.046f, Slot.PaintDark);
                Pouch(k, pelvis, 0.375f * s, 0.030f, 0.070f, 0.088f, 0.042f, Slot.SteelDark);
            }
            k.PushOn(pelvis, 0.5f, 0.030f, 0.012f); // балон із запасом плазми
            k.Push(-0.055f, 0f, 0.035f, 0f, 0f, -90f).Use(Slot.Steel).Cylinder(0.032f, 0.032f, 0.110f, 16, 0.008f).Use(Slot.Glow).Cylinder(0.0335f, 0.0335f, 0.016f, 16, 0.002f, 0.047f).Pop();
            k.Pop();
        }

        private static void BuildTrooperChest(MeshKit k)
        {
            // Живіт: гнучкий костюм і три сегменти броні.
            var waist = new Form(Form.At(-0.08f, 0.138f, 0.108f, 0.112f, 2.5f), Form.At(0.00f, 0.142f, 0.112f, 0.115f, 2.5f), Form.At(0.10f, 0.165f, 0.130f, 0.128f, 2.6f));
            k.Use(Slot.Rubber).Loft(waist, 24, 2);
            for (int i = 0; i < 3; i++) k.Use(i == 1 ? Slot.PaintDark : Slot.SteelDark).Plate(waist, -0.105f - 0.008f * i, 0.105f + 0.008f * i, -0.052f + i * 0.050f, -0.008f + i * 0.050f, 0.016f, 0.32f);

            // Кіраса: темна основа, поверх — грудні, реберні й спинні плити.
            var cuirass = new Form(
                Form.At(0.055f, 0.168f, 0.140f, 0.132f, 2.6f), Form.At(0.15f, 0.218f, 0.190f, 0.158f, 2.8f), Form.At(0.26f, 0.264f, 0.205f, 0.175f, 2.9f),
                Form.At(0.355f, 0.254f, 0.168f, 0.168f, 2.8f), Form.At(0.42f, 0.188f, 0.112f, 0.138f, 2.5f), Form.At(0.465f, 0.115f, 0.082f, 0.095f, 2.2f));
            k.Use(Slot.SteelDark).Loft(cuirass, 34, 2);
            k.Use(Slot.Paint).Twin(cuirass, 0.012f, 0.178f, 0.208f, 0.388f, 0.030f, 0.20f, 0.012f, 0f, 0f, 0.009f);
            k.Use(Slot.PaintDark).Twin(cuirass, 0.018f, 0.125f, 0.088f, 0.196f, 0.026f, 0.24f);
            k.Use(Slot.Paint).Twin(cuirass, 0.138f, 0.245f, 0.092f, 0.198f, 0.024f, 0.24f);
            k.Use(Slot.White).Twin(cuirass, 0.060f, 0.140f, 0.312f, 0.366f, 0.009f, 0.28f, 0f, 0f, 0.030f);
            k.Use(Slot.Paint).Twin(cuirass, 0.050f, 0.205f, 0.394f, 0.452f, 0.020f, 0.22f);
            k.Use(Slot.Paint).Twin(cuirass, 0.292f, 0.440f, 0.385f, 0.450f, 0.020f, 0.22f);
            k.Use(Slot.PaintDark).Twin(cuirass, 0.262f, 0.355f, 0.110f, 0.360f, 0.022f, 0.20f);

            // Реактор на грудях.
            k.PushOn(cuirass, 0f, 0.238f, 0.010f).Push(0f, 0f, 0f, 90f);
            k.Use(Slot.Steel).Ngon(6, 0.058f, 0.050f, 0.030f, 0.008f);
            k.Use(Slot.Rubber).Ngon(6, 0.042f, 0.042f, 0.033f, 0.002f);
            k.Use(Slot.Glow).Ngon(6, 0.034f, 0.028f, 0.042f, 0.006f);
            for (int i = 0; i < 6; i++) k.Use(Slot.SteelDark).Push(0f, 0.029f, 0f, 0f, 30f + i * 60f, 0f).Bolt(0f, 0f, 0.0445f, 0.0055f, 0.005f).Pop();
            k.Pop().Pop();

            foreach (float s in Sides)
            {
                // Сигнальні вогники на грудях і плечовий суглоб.
                k.PushOn(cuirass, 0.118f * s, 0.262f, 0.030f);
                k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.070f, 0.030f, 0.010f, 0.003f);
                k.Use(Slot.Orange).Box(-0.018f, 0f, 0.005f, 0.018f, 0.016f, 0.008f, 0.002f).Box(0.006f, 0f, 0.005f, 0.018f, 0.016f, 0.008f, 0.002f);
                k.Use(Slot.Glow).Box(0.027f, 0f, 0.005f, 0.012f, 0.016f, 0.008f, 0.002f);
                k.Pop();
                k.Push(0.235f * s, 0.375f, 0f, 0f, 0f, -90f * s).Use(Slot.Rubber).Bellows(0.088f, 0.078f, 0f, 0.13f, 4, 0.10f, 18).Pop();
                // Шланги від ранця до кіраси.
                k.Hose(0.015f, Slot.Rubber, new Vector3(0.13f * s, 0.10f, -0.20f), new Vector3(0.225f * s, 0.055f, -0.12f), new Vector3(0.240f * s, 0.075f, 0.03f), new Vector3(0.165f * s, 0.105f, 0.135f));
            }
            // Рація на лівому плечі.
            k.Push(-0.165f, 0.415f, 0.115f, -32f, -12f, 0f);
            k.Use(Slot.SteelDark).Box(0f, 0.012f, 0f, 0.070f, 0.034f, 0.050f, 0.008f);
            k.Use(Slot.Orange).Box(0.018f, 0.030f, 0f, 0.016f, 0.008f, 0.020f, 0.002f);
            k.Use(Slot.Steel).Box(-0.014f, 0.030f, 0f, 0.024f, 0.006f, 0.030f, 0.002f);
            k.Pop();

            // Шия.
            k.Use(Slot.Steel).Push(0f, 0.448f, 0.010f).Torus(0.112f, 0.020f, 26, 8).Pop();
            k.Use(Slot.Rubber).Push(0f, 0f, 0.012f).Bellows(0.092f, 0.086f, 0.440f, 0.100f, 4, 0.10f, 20).Pop();
            BuildTrooperPack(k);
        }

        /// <summary>Ранець: енергоблок, два балони з кільцями, сопла знизу, антена.</summary>
        private static void BuildTrooperPack(MeshKit k)
        {
            k.Push(0f, 0.225f, -0.245f);
            k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.300f, 0.330f, 0.150f, 0.022f);
            k.Use(Slot.Paint).Block(0f, 0.135f, 0f, 0.330f, 0.180f, 0.250f, 0.120f, 0.070f, 0.018f);
            k.Use(Slot.White).Box(0f, 0.207f, 0f, 0.150f, 0.010f, 0.050f, 0.003f);
            k.Use(Slot.Paint).Box(0.158f, -0.010f, 0f, 0.030f, 0.230f, 0.125f, 0.010f).Box(-0.158f, -0.010f, 0f, 0.030f, 0.230f, 0.125f, 0.010f);
            foreach (float s in Sides)
            {
                if (s < 0f) k.PushMirror(); else k.Push(Vector3.zero);
                k.Use(Slot.Rubber).Box(0.176f, -0.010f, 0f, 0.008f, 0.160f, 0.070f, 0.002f);
                k.Use(Slot.Steel).Push(0.180f, -0.010f, 0f, 0f, 90f, 0f).Vent(0f, 0f, 0f, 0.060f, 0.145f, 5, 0.012f, 24f).Pop();
                k.Push(0.086f, -0.140f, -0.098f);
                k.Use(Slot.Steel).Cylinder(0.052f, 0.052f, 0.265f, 22, 0.020f);
                k.Use(Slot.Gold).Cylinder(0.055f, 0.055f, 0.016f, 22, 0.004f, 0.035f).Cylinder(0.055f, 0.055f, 0.016f, 22, 0.004f, 0.205f);
                k.Use(Slot.Glow).Cylinder(0.0535f, 0.0535f, 0.034f, 22, 0.002f, 0.105f);
                k.Use(Slot.SteelDark).Cylinder(0.022f, 0.018f, 0.030f, 12, 0.005f, 0.262f);
                k.Pop();
                k.Use(Slot.Rubber).Tube(0.011f, 8, new Vector3(0.086f, 0.150f, -0.098f), new Vector3(0.080f, 0.185f, -0.090f), new Vector3(0.050f, 0.190f, -0.060f), new Vector3(0.040f, 0.170f, -0.030f));
                // Сопла.
                k.Push(0.086f, -0.165f, -0.030f, 180f);
                k.Use(Slot.SteelDark).Pipe(0.044f, 0.032f, 0.070f, 18, 0.008f, 0.050f);
                k.Use(Slot.Orange).Cylinder(0.030f, 0.030f, 0.010f, 14, 0f, 0.022f);
                k.Pop();
                k.Pop();
            }
            k.Push(0f, -0.010f, -0.078f, 0f, 180f, 0f).Greeble(0f, 0f, 0f, 0.060f, 0.250f, 71, 0.050f, 0.030f).Pop();
            k.Push(0.120f, 0.170f, 0.020f, -9f);
            k.Use(Slot.Steel).Cylinder(0.016f, 0.012f, 0.045f, 10, 0.004f);
            k.Use(Slot.Rubber).Cylinder(0.007f, 0.004f, 0.310f, 8, 0f, 0.035f);
            k.Use(Slot.Glow).Push(0f, 0.350f, 0f).Ball(0.012f, 8, 5).Pop();
            k.Pop();
            k.Pop();
        }

        private static void BuildTrooperHead(MeshKit k)
        {
            var dome = Form.Egg(new Vector3(0f, 0.185f, -0.012f), 0.190f, 0.212f, 0.190f, 0.222f, 0.224f, 2.3f, -55f, 90f);
            var jaw = new Form(Form.At(-0.012f, 0.100f, 0.150f, 0.105f, 2.4f, -0.005f), Form.At(0.050f, 0.150f, 0.206f, 0.165f, 2.6f, -0.008f), Form.At(0.125f, 0.182f, 0.226f, 0.208f, 2.5f, -0.012f));
            k.Use(Slot.Paint).Loft(dome, 38, 1);
            k.Use(Slot.SteelDark).Loft(jaw, 30, 3);

            // Візор: гумова рамка, суцільне підсвічене скло, важкий козирок.
            k.Use(Slot.Rubber).Plate(dome, -0.222f, 0.222f, 0.112f, 0.268f, 0.018f, 0.30f, 0.030f);
            k.Use(Slot.Glass).Plate(dome, -0.198f, 0.198f, 0.132f, 0.250f, 0.012f, 0.34f, 0.026f, 0f, 0.018f, 0.004f);
            k.Use(Slot.Paint).Plate(dome, -0.185f, 0.185f, 0.262f, 0.318f, 0.036f, 0.24f, 0f, 0.018f, 0f, 0.009f);
            k.Use(Slot.White).Plate(dome, -0.046f, 0.046f, 0.270f, 0.330f, 0.010f, 0.22f, 0f, 0.010f, 0.036f);

            // Щелепа: світлий підборідник із решіткою, фільтри, вилиці.
            k.Use(Slot.White).Plate(jaw, -0.090f, 0.090f, 0.000f, 0.106f, 0.026f, 0.24f, 0f, 0.010f, 0f, 0.008f);
            k.PushOn(jaw, 0f, 0.052f, 0.026f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.078f, 0.056f, 0.008f, 0.002f);
            k.Use(Slot.Steel).Vent(0f, 0f, 0.005f, 0.066f, 0.048f, 3, 0.010f, 20f);
            k.Pop();
            k.Use(Slot.Paint).Twin(jaw, 0.112f, 0.250f, 0.004f, 0.112f, 0.020f, 0.24f);
            foreach (float s in Sides)
            {
                k.PushOn(jaw, 0.102f * s, 0.030f, 0.016f).Push(0f, 0f, 0f, 90f);
                k.Use(Slot.SteelDark).Cylinder(0.030f, 0.026f, 0.030f, 16, 0.006f);
                k.Use(Slot.Gold).Cylinder(0.018f, 0.016f, 0.036f, 14, 0.004f);
                k.Pop().Pop();

                // Навушник із кільцем і вогником.
                k.Push(0.182f * s, 0.170f, -0.030f, 0f, 0f, -90f * s);
                k.Use(Slot.SteelDark).Cylinder(0.068f, 0.060f, 0.038f, 24, 0.010f);
                k.Use(Slot.Steel).Push(0f, 0.034f, 0f).Torus(0.044f, 0.008f, 22, 6).Pop();
                k.Use(Slot.Rubber).Cylinder(0.034f, 0.032f, 0.044f, 18, 0.004f);
                k.Use(Slot.Glow).Cylinder(0.016f, 0.013f, 0.050f, 12, 0.003f);
                k.Pop();
                // Обтічник уздовж скроні.
                k.PushOn(dome, 0.300f * s, 0.262f, 0.004f, 0f).Use(Slot.PaintDark).Box(0f, 0f, 0.008f, 0.120f, 0.034f, 0.020f, 0.007f).Pop();
            }
            // Гребінь через маківку: смуга навколо тієї самої форми, поставленої на бік.
            var side = Form.Egg(Vector3.zero, 0.212f, 0.190f, 0.190f, 0.222f, 0.224f, 2.3f);
            k.Push(0f, 0.185f, -0.012f, 0f, 0f, 90f);
            k.Use(Slot.White).Plate(side, 0.110f, 0.300f, -0.026f, 0.026f, 0.018f, 0f, 0f, 0f, 0f, 0.006f);
            k.Use(Slot.PaintDark).Plate(side, 0.308f, 0.440f, -0.026f, 0.026f, 0.016f, 0f, 0f, 0f, 0f, 0.006f);
            k.Pop();
            k.Use(Slot.PaintDark).Plate(dome, 0.375f, 0.625f, 0.040f, 0.150f, 0.022f, 0.22f, 0f, 0.01f);
            // Антена й ліхтарик.
            k.Push(0.205f, 0.195f, -0.050f, -24f, 0f, -5f).Use(Slot.Rubber).Cylinder(0.008f, 0.004f, 0.230f, 8, 0f).Use(Slot.Steel).Cylinder(0.013f, 0.010f, 0.030f, 10, 0.003f).Pop();
            k.Push(-0.198f, 0.258f, 0.060f, 90f).Use(Slot.SteelDark).Cylinder(0.022f, 0.022f, 0.080f, 14, 0.005f, -0.04f).Use(Slot.Hot).Cylinder(0.016f, 0.015f, 0.006f, 12, 0.001f, 0.038f).Pop();
        }

        private static void BuildTrooperArm(MeshKit upper, MeshKit fore, MeshKit hand)
        {
            var arm = new Form(Form.At(-0.305f, 0.052f, 0.055f, 0.055f, 2.2f), Form.At(-0.20f, 0.064f, 0.069f, 0.066f, 2.2f), Form.At(-0.09f, 0.073f, 0.079f, 0.077f, 2.2f), Form.At(0.02f, 0.066f, 0.070f, 0.070f, 2.2f), Form.At(0.065f, 0.030f, 0.035f, 0.035f, 2f));
            upper.Use(Slot.Rubber).Loft(arm, 18, 2);
            upper.Use(Slot.PaintDark).Plate(arm, 0.055f, 0.445f, -0.240f, -0.110f, 0.016f, 0.22f);
            upper.Use(Slot.SteelDark).Band(arm, -0.268f, 0.026f, 0.010f);

            // Передпліччя: гофрований лікоть, наруч із двох плит, екранчик.
            fore.Use(Slot.Rubber).Bellows(0.057f, 0.060f, -0.060f, 0.115f, 4, 0.10f, 16);
            var elbow = Form.Egg(Vector3.zero, 0.068f, 0.070f, 0.070f, 0.070f, 0.080f, 2.6f, -65f, 65f);
            fore.Use(Slot.White).Plate(elbow, 0.350f, 0.650f, -0.048f, 0.048f, 0.016f, 0.26f);
            var cuff = new Form(Form.At(-0.290f, 0.046f, 0.048f, 0.047f, 2.2f), Form.At(-0.245f, 0.060f, 0.064f, 0.060f, 2.6f), Form.At(-0.145f, 0.074f, 0.082f, 0.077f, 2.7f), Form.At(-0.055f, 0.066f, 0.072f, 0.070f, 2.5f), Form.At(-0.025f, 0.048f, 0.052f, 0.050f, 2.2f));
            fore.Use(Slot.SteelDark).Loft(cuff, 22, 2);
            fore.Use(Slot.Paint).Plate(cuff, 0.045f, 0.455f, -0.252f, -0.055f, 0.020f, 0.18f, 0.010f, 0.010f, 0f, 0.007f);
            fore.Use(Slot.PaintDark).Plate(cuff, -0.440f, -0.060f, -0.235f, -0.075f, 0.014f, 0.20f);
            fore.Use(Slot.Steel).Band(cuff, -0.268f, 0.018f, 0.012f);
            fore.PushOn(cuff, 0.25f, -0.160f, 0.020f);
            fore.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.058f, 0.098f, 0.012f, 0.004f);
            fore.Use(Slot.Glow).Box(0f, 0.018f, 0.006f, 0.040f, 0.044f, 0.007f, 0.002f);
            fore.Use(Slot.Orange).Box(-0.012f, -0.028f, 0.006f, 0.014f, 0.012f, 0.007f, 0.002f);
            fore.Use(Slot.Steel).Box(0.012f, -0.028f, 0.006f, 0.014f, 0.012f, 0.007f, 0.002f);
            fore.Pop();

            hand.Fist(0.138f, Slot.Rubber, Slot.SteelDark);
        }

        /// <summary>Наплічник: основа, велика плита, світла кромка, окрема кришка згори.</summary>
        private static void BuildTrooperPad(MeshKit k)
        {
            k.Push(0.045f, 0.015f, 0f, 0f, 0f, -12f);
            var center = new Vector3(0f, -0.02f, 0f);
            var pad = Form.Egg(center, 0.150f, 0.152f, 0.105f, 0.178f, 0.178f, 2.9f, -40f, 90f);
            k.Use(Slot.SteelDark).Loft(pad, 30, 1);
            k.Use(Slot.Paint).Plate(pad, -0.045f, 0.545f, -0.058f, 0.070f, 0.022f, 0.14f, 0f, 0f, 0f, 0.008f);
            k.Use(Slot.White).Plate(pad, -0.040f, 0.540f, -0.084f, -0.052f, 0.032f, 0f, 0f, 0f, 0f, 0.007f);
            k.Use(Slot.Paint).Loft(Form.Egg(center, 0.166f, 0.170f, 0.105f, 0.196f, 0.196f, 2.9f, 38f, 90f), 30, 1);
            // Смуга через верх кришки й заклепки.
            k.Push(center, new Vector3(0f, 0f, 90f)).Use(Slot.White).Plate(Form.Egg(Vector3.zero, 0.170f, 0.166f, 0.166f, 0.196f, 0.196f, 2.9f), 0.155f, 0.345f, -0.030f, 0.030f, 0.008f, 0.20f, 0f, 0f, 0f, 0.003f).Pop();
            foreach (float s in Sides) k.Use(Slot.SteelDark).Bolt(0.085f, 0.112f, 0.085f * s, 0.010f, 0.007f).Bolt(-0.085f, 0.112f, 0.085f * s, 0.010f, 0.007f);
            k.PushOn(pad, 0.25f, 0.008f, 0.022f); // розпізнавальний знак
            k.Use(Slot.White);
            foreach (float y in new[] { -0.018f, 0.008f })
                foreach (float s in Sides) k.Push(0.020f * s, y, 0.002f, 0f, 0f, -32f * s).Box(0f, 0f, 0f, 0.048f, 0.013f, 0.007f, 0.002f).Pop();
            k.Pop();
            foreach (float u in new[] { 0.045f, 0.455f }) k.PushOn(pad, u, 0.010f, 0.022f).Use(Slot.Orange).Box(0f, 0f, 0f, 0.030f, 0.044f, 0.010f, 0.003f).Pop();
            for (int i = 0; i < 5; i++) k.PushOn(pad, 0.05f + i * 0.10f, -0.068f, 0.032f).Use(Slot.Steel).Stud(0f, 0f, 0f, 0.0065f, 0.005f).Pop();
            k.Pop();
        }

        private static void BuildTrooperLeg(MeshKit thigh, MeshKit shin, MeshKit foot)
        {
            var muscle = new Form(Form.At(-0.400f, 0.070f, 0.076f, 0.074f, 2.2f), Form.At(-0.27f, 0.087f, 0.097f, 0.091f, 2.3f), Form.At(-0.12f, 0.104f, 0.112f, 0.108f, 2.4f), Form.At(0.00f, 0.104f, 0.108f, 0.110f, 2.3f), Form.At(0.05f, 0.060f, 0.065f, 0.065f, 2f));
            thigh.Use(Slot.Rubber).Loft(muscle, 22, 2);
            thigh.Use(Slot.Paint).Plate(muscle, -0.165f, 0.165f, -0.335f, -0.070f, 0.026f, 0.18f, 0.012f, 0.012f, 0f, 0.008f);
            thigh.Use(Slot.PaintLight).Plate(muscle, -0.080f, 0.080f, -0.290f, -0.165f, 0.009f, 0.24f, 0.010f, 0f, 0.026f);
            thigh.Use(Slot.PaintDark).Plate(muscle, 0.185f, 0.365f, -0.310f, -0.085f, 0.022f, 0.20f);
            thigh.Use(Slot.SteelDark).Plate(muscle, -0.365f, -0.190f, -0.290f, -0.130f, 0.012f, 0.22f);
            thigh.Use(Slot.SteelDark).Plate(muscle, 0.405f, 0.595f, -0.270f, -0.090f, 0.014f, 0.24f);
            thigh.Use(Slot.Orange).PushOn(muscle, 0f, -0.112f, 0.026f).Box(0f, 0f, 0.002f, 0.050f, 0.014f, 0.007f, 0.002f).Pop();
            thigh.PushOn(muscle, 0.275f, -0.195f, 0.022f); // кобура-контейнер
            thigh.Use(Slot.SteelDark).Box(0f, 0f, 0.012f, 0.078f, 0.150f, 0.034f, 0.009f);
            thigh.Use(Slot.Steel).Box(0f, 0.030f, 0.030f, 0.056f, 0.050f, 0.010f, 0.004f);
            thigh.Use(Slot.Rubber).Vent(0f, -0.036f, 0.030f, 0.054f, 0.050f, 3, 0.008f, 0f);
            thigh.Pop();

            // Коліно й гомілка.
            shin.Use(Slot.Rubber).Bellows(0.076f, 0.078f, -0.070f, 0.140f, 5, 0.09f, 18);
            var cap = Form.Egg(new Vector3(0f, -0.005f, 0.012f), 0.090f, 0.105f, 0.110f, 0.112f, 0.080f, 2.8f, -72f, 72f);
            shin.Use(Slot.White).Plate(cap, -0.190f, 0.190f, -0.092f, 0.072f, 0.022f, 0.24f, 0.016f, 0.012f, 0f, 0.008f);
            shin.Use(Slot.PaintDark).Plate(cap, -0.090f, 0.090f, -0.050f, 0.030f, 0.008f, 0.26f, 0f, 0f, 0.022f);
            var greave = new Form(Form.At(-0.365f, 0.066f, 0.074f, 0.072f, 2.3f), Form.At(-0.30f, 0.087f, 0.101f, 0.099f, 2.7f), Form.At(-0.18f, 0.095f, 0.105f, 0.118f, 2.7f), Form.At(-0.09f, 0.082f, 0.090f, 0.098f, 2.5f), Form.At(-0.045f, 0.062f, 0.066f, 0.068f, 2.2f));
            shin.Use(Slot.SteelDark).Loft(greave, 24, 2);
            shin.Use(Slot.Paint).Plate(greave, -0.150f, 0.150f, -0.338f, -0.092f, 0.026f, 0.18f, 0f, 0.016f, 0f, 0.008f);
            shin.Use(Slot.Paint).Twin(greave, 0.170f, 0.355f, -0.330f, -0.098f, 0.020f, 0.20f);
            shin.Use(Slot.PaintDark).Plate(greave, 0.385f, 0.615f, -0.300f, -0.090f, 0.022f, 0.24f, 0.010f, 0.010f);
            shin.PushOn(greave, 0f, -0.215f, 0.026f);
            shin.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.040f, 0.150f, 0.010f, 0.003f);
            shin.Use(Slot.Glow).Box(0f, 0f, 0.004f, 0.018f, 0.125f, 0.008f, 0.003f);
            shin.Pop();
            shin.PushOn(greave, 0.262f, -0.215f, 0.020f).Use(Slot.Steel).Vent(0f, 0f, 0.002f, 0.056f, 0.090f, 4, 0.010f, 22f).Pop();
            shin.Use(Slot.Steel).Band(greave, -0.352f, 0.018f, 0.010f);

            // Черевик: підошва з протектором, сталевий носок, щиток на підйомі, п'ята.
            foot.Use(Slot.Rubber).Ball(0.066f, 16, 9);
            foot.Use(Slot.SteelDark).Side(0.158f, 0.018f, -0.085f, -0.090f, 0.205f, -0.090f, 0.225f, -0.060f, 0.185f, -0.022f, 0.095f, 0.004f, 0.050f, 0.048f, -0.060f, 0.050f, -0.090f, -0.010f);
            foot.Use(Slot.Steel).Side(0.170f, 0.014f, 0.120f, -0.082f, 0.222f, -0.082f, 0.240f, -0.058f, 0.200f, -0.018f, 0.128f, 0.000f);
            foot.Use(Slot.Paint).Side(0.170f, 0.012f, 0.010f, -0.030f, 0.108f, -0.050f, 0.112f, 0.006f, 0.062f, 0.056f, 0.015f, 0.062f);
            foot.Use(Slot.PaintDark).Side(0.170f, 0.012f, -0.102f, -0.082f, -0.022f, -0.082f, -0.012f, 0.020f, -0.082f, 0.034f, -0.104f, -0.020f);
            foot.Use(Slot.Rubber).Side(0.176f, 0.006f, -0.100f, -0.104f, 0.222f, -0.104f, 0.244f, -0.080f, -0.106f, -0.076f);
            for (int i = 0; i < 6; i++) foot.Side(0.184f, 0.003f, -0.092f + i * 0.054f, -0.110f, -0.060f + i * 0.054f, -0.110f, -0.062f + i * 0.054f, -0.092f, -0.090f + i * 0.054f, -0.092f);
            foot.Use(Slot.Steel).Push(0f, 0.005f, 0f, 0f, 0f, 90f).Cylinder(0.030f, 0.030f, 0.176f, 14, 0.005f, -0.088f).Pop();
        }

        /// <summary>Плазмова гвинтівка: усе, крім ствола, — деталі за бічним контуром (вперед, угору).</summary>
        private static void BuildRifle(ModelBuilder model)
        {
            MeshKit k = model.Kit("Weapon");
            // Ствольна коробка, накладки, планка з прицілом.
            k.Use(Slot.SteelDark).Side(0.074f, 0.008f, -0.210f, -0.048f, 0.200f, -0.056f, 0.250f, -0.022f, 0.250f, 0.046f, 0.200f, 0.068f, -0.170f, 0.068f, -0.215f, 0.032f);
            k.Use(Slot.Steel).Side(0.086f, 0.007f, -0.120f, -0.012f, 0.110f, -0.020f, 0.150f, 0.012f, 0.130f, 0.056f, -0.100f, 0.056f, -0.135f, 0.026f);
            k.Use(Slot.Paint).Side(0.066f, 0.009f, -0.130f, 0.056f, 0.235f, 0.056f, 0.200f, 0.098f, -0.090f, 0.098f);
            k.Use(Slot.SteelDark).Box(0f, 0.104f, 0.060f, 0.030f, 0.012f, 0.250f, 0.003f);
            for (int i = 0; i < 9; i++) k.Box(0f, 0.113f, -0.050f + i * 0.0275f, 0.034f, 0.010f, 0.013f, 0.002f);
            k.Use(Slot.SteelDark).Side(0.040f, 0.006f, -0.040f, 0.114f, 0.060f, 0.114f, 0.075f, 0.135f, 0.075f, 0.172f, -0.050f, 0.172f, -0.050f, 0.140f);
            k.Use(Slot.Paint).Box(0f, 0.174f, 0.012f, 0.034f, 0.010f, 0.090f, 0.003f);
            k.Use(Slot.Glow).Box(0f, 0.150f, 0.076f, 0.026f, 0.028f, 0.006f, 0.002f);
            k.Use(Slot.Glass).Box(0f, 0.152f, -0.051f, 0.026f, 0.026f, 0.006f, 0.002f);
            foreach (float s in Sides)
            {
                // Світні прорізи камери, болти, перемикач.
                k.Use(Slot.Rubber).Box(0.0425f * s, 0.022f, 0.004f, 0.008f, 0.034f, 0.180f, 0.003f);
                k.Use(Slot.Glow).Box(0.0455f * s, 0.022f, 0.004f, 0.007f, 0.018f, 0.160f, 0.003f);
                foreach (float z in new[] { -0.170f, 0.185f }) k.Use(Slot.Steel).Push(0.036f * s, 0.015f, z, 0f, 90f * s, 0f).Stud(0f, 0f, 0f, 0.009f, 0.006f).Pop();
            }
            k.Use(Slot.Orange).Box(0.040f, -0.030f, -0.070f, 0.008f, 0.012f, 0.030f, 0.002f);

            // Цівка з ребрами охолодження, переднє руків'я.
            k.Use(Slot.SteelDark).Side(0.068f, 0.010f, 0.240f, -0.036f, 0.470f, -0.030f, 0.490f, 0.000f, 0.470f, 0.052f, 0.240f, 0.058f);
            k.Use(Slot.Paint).Side(0.050f, 0.007f, 0.260f, 0.048f, 0.450f, 0.044f, 0.430f, 0.072f, 0.270f, 0.076f);
            for (int i = 0; i < 5; i++) k.Use(Slot.Steel).Box(0f, 0.012f, 0.285f + i * 0.038f, 0.078f, 0.052f, 0.014f, 0.004f);
            k.Use(Slot.Rubber).Side(0.040f, 0.008f, 0.335f, -0.030f, 0.395f, -0.030f, 0.385f, -0.120f, 0.340f, -0.115f);
            for (int i = 0; i < 3; i++) k.Use(Slot.SteelDark).Box(0f, -0.055f - i * 0.022f, 0.364f, 0.044f, 0.008f, 0.052f, 0.002f);

            // Ствол: котушки й дульне гальмо.
            k.Push(0f, 0.015f, 0.46f, 90f);
            k.Use(Slot.Steel).Cylinder(0.026f, 0.024f, 0.270f, 16, 0.004f);
            for (int i = 0; i < 3; i++)
            {
                k.Use(Slot.Glow).Cylinder(0.036f, 0.036f, 0.018f, 18, 0.004f, 0.034f + i * 0.036f);
                k.Use(Slot.SteelDark).Cylinder(0.041f, 0.041f, 0.010f, 18, 0.003f, 0.054f + i * 0.036f);
            }
            k.Use(Slot.SteelDark).Push(0f, 0.150f, 0f).Pipe(0.050f, 0.028f, 0.130f, 20, 0.010f, 0.110f).Pop();
            k.Use(Slot.Steel).Cylinder(0.054f, 0.054f, 0.014f, 20, 0.004f, 0.164f).Cylinder(0.054f, 0.054f, 0.014f, 20, 0.004f, 0.250f);
            k.Use(Slot.Glow);
            for (int i = 0; i < 4; i++) k.Push(0f, 0.214f, 0f, 0f, i * 90f, 0f).Box(0f, 0f, 0.048f, 0.014f, 0.048f, 0.008f, 0.002f).Pop();
            k.Pop();

            // Магазин із віконцем, руків'я зі спусковою скобою.
            k.Use(Slot.Steel).Side(0.050f, 0.008f, 0.050f, -0.050f, 0.128f, -0.050f, 0.158f, -0.190f, 0.082f, -0.200f);
            k.Use(Slot.Rubber).Side(0.056f, 0.005f, 0.076f, -0.186f, 0.158f, -0.176f, 0.164f, -0.204f, 0.080f, -0.214f);
            foreach (float s in Sides) k.Use(Slot.Glow).Push(0.0255f * s, -0.118f, 0.104f, -12f).Box(0f, 0f, 0f, 0.006f, 0.080f, 0.020f, 0.002f).Pop();
            k.Use(Slot.Rubber).Side(0.044f, 0.009f, -0.086f, -0.046f, -0.018f, -0.046f, -0.046f, -0.172f, -0.108f, -0.162f);
            for (int i = 0; i < 4; i++) k.Use(Slot.SteelDark).Push(0f, -0.072f - i * 0.024f, -0.056f - i * 0.005f, 12f).Box(0f, 0f, 0f, 0.048f, 0.007f, 0.066f, 0.002f).Pop();
            k.Use(Slot.Steel).Tube(0.005f, 6, new Vector3(0f, -0.050f, 0.045f), new Vector3(0f, -0.092f, 0.032f), new Vector3(0f, -0.098f, -0.010f), new Vector3(0f, -0.080f, -0.034f));

            // Приклад.
            k.Use(Slot.SteelDark).Side(0.052f, 0.010f, -0.400f, -0.105f, -0.330f, -0.095f, -0.270f, -0.040f, -0.185f, -0.036f, -0.185f, 0.050f, -0.400f, 0.056f);
            k.Use(Slot.Paint).Side(0.060f, 0.008f, -0.375f, 0.020f, -0.220f, 0.016f, -0.205f, 0.066f, -0.375f, 0.070f);
            k.Use(Slot.Rubber).Side(0.062f, 0.008f, -0.430f, -0.112f, -0.396f, -0.112f, -0.396f, 0.066f, -0.430f, 0.066f);
            k.Hose(0.009f, Slot.Orange, new Vector3(0.030f, -0.010f, -0.300f), new Vector3(0.056f, -0.034f, -0.230f), new Vector3(0.058f, -0.030f, -0.150f), new Vector3(0.040f, -0.006f, -0.110f));

            model.Point("GripR", "Weapon", 0f, -0.09f, -0.05f);
            model.Point("GripL", "Weapon", 0f, -0.07f, 0.36f);
            model.Point("Muzzle", "Weapon", 0f, 0.015f, 0.74f);
        }

        // ================= Тінь =================

        public static ModelBuilder Ninja(string name)
        {
            ModelBuilder model = Skeleton(name, 0.88f, 0.275f, 0.125f);
            BuildNinjaHips(model.Kit("Hips"));
            BuildNinjaChest(model.Kit("Chest"));
            model["Head"].localPosition = new Vector3(0f, 0.455f, 0.02f);
            BuildNinjaHead(model.Kit("Head").Push(Vector3.zero, Vector3.zero, Vector3.one * 1.16f));
            foreach (string side in new[] { "L", "R" })
            {
                bool left = side == "L";
                BuildNinjaArm(Mirrored(model, "UpperArm" + side, left), Mirrored(model, "Forearm" + side, left), Mirrored(model, "Hand" + side, left));
                BuildNinjaPad(Mirrored(model, "Pad" + side, left));
                BuildNinjaLeg(Mirrored(model, "Thigh" + side, left), Mirrored(model, "Shin" + side, left), Mirrored(model, "Foot" + side, left));
            }
            BuildKatana(model);
            model.Point("ScarfL", "Chest", -0.055f, 0.40f, -0.13f);
            model.Point("ScarfR", "Chest", 0.055f, 0.40f, -0.13f);
            return model;
        }

        private static void BuildNinjaHips(MeshKit k)
        {
            var pelvis = new Form(
                Form.At(-0.150f, 0.060f, 0.070f, 0.070f, 2.3f), Form.At(-0.08f, 0.125f, 0.102f, 0.112f, 2.4f),
                Form.At(0.01f, 0.142f, 0.112f, 0.120f, 2.4f), Form.At(0.10f, 0.122f, 0.098f, 0.102f, 2.3f));
            k.Use(Slot.Rubber).Loft(pelvis, 22, 2);
            // Пояс: тканина в три оберти, пряжка-восьмикутник, сумочки з кунаями.
            for (int i = 0; i < 3; i++) k.Use(i == 1 ? Slot.PaintDark : Slot.PaintLight).Band(pelvis, 0.030f + i * 0.026f, 0.025f, 0.016f + (i == 1 ? 0.004f : 0f));
            k.PushOn(pelvis, 0f, 0.056f, 0.018f).Push(0f, 0f, 0f, 90f);
            k.Use(Slot.Gold).Ngon(8, 0.046f, 0.040f, 0.016f, 0.005f, 22.5f);
            k.Use(Slot.Glow).Ngon(8, 0.022f, 0.018f, 0.022f, 0.003f, 22.5f);
            k.Pop().Pop();
            // «Хакама»: броньовані фартухи з кількох пластин.
            k.Use(Slot.Paint).Plate(pelvis, -0.092f, 0.092f, -0.120f, 0.012f, 0.012f, 0.16f, 0f, 0f, 0.020f);
            k.Push(0f, -0.115f, 0.128f, -9f);
            k.Use(Slot.Paint).Block(0f, -0.135f, 0f, 0.118f, 0.014f, 0.150f, 0.018f, 0.140f, 0.005f);
            k.Use(Slot.White).Box(0f, -0.128f, 0f, 0.112f, 0.018f, 0.020f, 0.004f);
            k.Use(Slot.Gold).Box(0f, -0.060f, 0.012f, 0.030f, 0.030f, 0.008f, 0.004f);
            k.Pop();
            k.Push(0f, 0.015f, -0.140f, 10f);
            k.Use(Slot.PaintDark).Block(0f, -0.260f, 0f, 0.150f, 0.014f, 0.175f, 0.020f, 0.260f, 0.006f);
            k.Use(Slot.White).Box(0f, -0.250f, 0f, 0.142f, 0.018f, 0.020f, 0.004f);
            k.Pop();
            foreach (float s in Sides)
            {
                for (int i = 0; i < 3; i++) // бічні пластини напустом
                {
                    k.Push((0.152f + i * 0.018f) * s, -0.010f - i * 0.074f, 0f, 0f, 0f, (12f + i * 3f) * s);
                    k.Use(i == 1 ? Slot.PaintDark : Slot.Paint).Box(0f, 0f, 0f, 0.020f, 0.088f, 0.205f - i * 0.012f, 0.006f);
                    k.Use(Slot.White).Box(0.002f * s, -0.038f, 0f, 0.021f, 0.010f, 0.196f - i * 0.012f, 0.002f);
                    k.Pop();
                }
                k.PushOn(pelvis, 0.385f * s, 0.030f, 0.018f);
                k.Use(Slot.SteelDark).Box(0f, 0f, 0.016f, 0.052f, 0.082f, 0.032f, 0.008f);
                for (int i = -1; i <= 1; i++) k.Use(Slot.Steel).Push(i * 0.014f, 0.052f, 0.016f).Cylinder(0.004f, 0.004f, 0.026f, 8, 0.001f).Push(0f, 0.032f, 0f, 90f).Torus(0.007f, 0.0025f, 12, 5).Pop().Pop();
                k.Pop();
            }
        }

        private static void BuildNinjaChest(MeshKit k)
        {
            var body = new Form(
                Form.At(-0.090f, 0.108f, 0.088f, 0.092f, 2.3f), Form.At(0.00f, 0.110f, 0.092f, 0.094f, 2.3f), Form.At(0.09f, 0.142f, 0.118f, 0.112f, 2.4f),
                Form.At(0.18f, 0.190f, 0.150f, 0.138f, 2.6f), Form.At(0.27f, 0.216f, 0.158f, 0.148f, 2.6f), Form.At(0.345f, 0.200f, 0.124f, 0.136f, 2.5f),
                Form.At(0.400f, 0.125f, 0.084f, 0.100f, 2.2f), Form.At(0.450f, 0.074f, 0.066f, 0.072f, 2.1f));
            k.Use(Slot.Rubber).Loft(body, 30, 2);
            // Прес із шести пластинок, ребра, груди, лопатки, хребет.
            for (int i = 0; i < 3; i++) k.Use(Slot.SteelDark).Twin(body, 0.008f, 0.078f - i * 0.004f, -0.045f + i * 0.050f, -0.002f + i * 0.050f, 0.013f, 0.24f);
            for (int i = 0; i < 3; i++) k.Use(i == 1 ? Slot.Steel : Slot.SteelDark).Twin(body, 0.110f, 0.225f, 0.030f + i * 0.050f, 0.070f + i * 0.050f, 0.012f, 0.30f);
            k.Use(Slot.Paint).Twin(body, 0.020f, 0.172f, 0.180f, 0.336f, 0.024f, 0.22f, 0.024f, 0f, 0f, 0.007f);
            k.Use(Slot.White).Twin(body, 0.034f, 0.150f, 0.300f, 0.326f, 0.007f, 0.20f, 0f, 0f, 0.024f);
            k.Use(Slot.Steel).Twin(body, 0.060f, 0.215f, 0.348f, 0.402f, 0.014f, 0.24f);
            k.Use(Slot.Glow).Plate(body, -0.012f, 0.012f, 0.150f, 0.325f, 0.012f, 0.30f, 0.010f, 0.010f);
            k.Use(Slot.Paint).Twin(body, 0.318f, 0.462f, 0.170f, 0.350f, 0.022f, 0.24f, 0.020f);
            for (int i = 0; i < 6; i++) k.Use(i % 2 == 0 ? Slot.Steel : Slot.SteelDark).Plate(body, 0.468f, 0.532f, -0.070f + i * 0.044f, -0.032f + i * 0.044f, 0.016f, 0.28f);

            foreach (float s in Sides)
            {
                k.Push(0.180f * s, 0.370f, 0f, 0f, 0f, -90f * s).Use(Slot.Rubber).Bellows(0.080f, 0.070f, 0f, 0.105f, 4, 0.10f, 16).Pop();
                k.PushOn(body, 0.100f * s, 0.225f, 0.024f).Use(Slot.Gold).Box(0f, 0f, 0f, 0.050f, 0.008f, 0.006f, 0.002f).Pop();
            }

            // Піхви навскіс на спині: лаковані, з обплетенням і золотими наконечниками.
            k.Push(0.02f, 0.20f, -0.205f, 0f, 0f, 42f);
            k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.046f, 0.82f, 0.040f, 0.014f);
            k.Use(Slot.Glow).Box(0f, 0f, -0.021f, 0.010f, 0.56f, 0.004f, 0.001f);
            foreach (float y in new[] { 0.395f, -0.395f }) k.Use(Slot.Gold).Box(0f, y, 0f, 0.058f, 0.050f, 0.050f, 0.010f);
            foreach (float y in new[] { 0.26f, 0.23f, 0.20f, -0.10f, -0.13f }) k.Use(Slot.PaintLight).Box(0f, y, 0f, 0.054f, 0.016f, 0.048f, 0.005f);
            k.Use(Slot.Steel).Box(0f, 0.04f, 0.030f, 0.075f, 0.12f, 0.030f, 0.008f);
            k.Pop();

            // Шарф навколо шиї: три шари складок і вузол (хвости — окрема «тканина»).
            k.Use(Slot.PaintLight).Push(0f, 0.385f, 0.004f, 13f, 0f, 5f).Torus(0.118f, 0.046f, 26, 10, 360f, 0.80f).Pop();
            k.Push(0f, 0.428f, 0.002f, 7f, 0f, -8f).Torus(0.106f, 0.040f, 26, 10, 360f, 0.80f).Pop();
            k.Push(0f, 0.466f, 0.000f, 2f, 0f, 6f).Torus(0.090f, 0.036f, 26, 10, 360f, 0.80f).Pop();
            k.Push(0f, 0.405f, -0.128f, 30f).Box(0f, 0f, 0f, 0.100f, 0.070f, 0.058f, 0.022f).Pop();
        }

        private static void BuildNinjaHead(MeshKit k)
        {
            var skull = Form.Egg(new Vector3(0f, 0.175f, -0.006f), 0.150f, 0.178f, 0.170f, 0.176f, 0.180f, 2.25f, -62f, 90f);
            k.Use(Slot.SteelDark).Loft(skull, 34, 1);

            // Світний візор у темній щілині.
            k.Use(Slot.Rubber).Plate(skull, -0.205f, 0.205f, 0.128f, 0.212f, 0.008f, 0.20f);
            k.Use(Slot.Glow).Plate(skull, -0.165f, 0.165f, 0.156f, 0.188f, 0.010f, 0.34f, 0.012f, -0.008f, 0.008f, 0.003f);

            // Металева маска: дві щоки, ніс-ребро, дихальні прорізи.
            k.Use(Slot.Steel).Twin(skull, 0.012f, 0.178f, 0.030f, 0.142f, 0.022f, 0.26f, -0.020f, 0f, 0f, 0.007f);
            k.Use(Slot.White).Plate(skull, -0.022f, 0.022f, 0.022f, 0.150f, 0.032f, 0.30f, 0f, 0.012f, 0f, 0.006f);
            foreach (float s in Sides)
            {
                k.PushOn(skull, 0.078f * s, 0.076f, 0.022f, -16f * s);
                k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.050f, 0.046f, 0.006f, 0.002f);
                k.Use(Slot.SteelDark).Vent(0f, 0f, 0.003f, 0.046f, 0.042f, 3, 0.007f, 18f);
                k.Pop();
                // Скроневий диск.
                k.Push(0.142f * s, 0.155f, -0.020f, 0f, 0f, -90f * s);
                k.Use(Slot.Paint).Cylinder(0.050f, 0.044f, 0.024f, 20, 0.007f);
                k.Use(Slot.Gold).Push(0f, 0.022f, 0f).Torus(0.028f, 0.005f, 18, 6).Pop();
                k.Use(Slot.Glow).Cylinder(0.012f, 0.010f, 0.030f, 12, 0.002f);
                k.Pop();
                // «Роги» назад, як від вітру: лезо з уступом.
                k.Push(0.136f * s, 0.215f, -0.015f, 0f, 9f * s, -6f * s);
                k.Use(Slot.PaintLight).Side(0.022f, 0.006f, 0.070f, -0.030f, 0.060f, 0.036f, -0.060f, 0.058f, -0.300f, 0.140f, -0.050f, -0.036f);
                k.Use(Slot.White).Side(0.028f, 0.004f, 0.040f, 0.000f, -0.010f, 0.026f, -0.150f, 0.066f, -0.020f, -0.012f);
                k.Pop();
            }

            // Налобник клином, пластини шолома, потилична завіса.
            k.Use(Slot.Paint).Plate(skull, -0.185f, 0.185f, 0.205f, 0.262f, 0.026f, 0.22f, 0.016f, 0.010f, 0f, 0.007f);
            k.Use(Slot.Paint).Twin(skull, 0.020f, 0.225f, 0.270f, 0.334f, 0.014f, 0.18f);
            k.Use(Slot.Paint).Twin(skull, 0.275f, 0.480f, 0.215f, 0.334f, 0.014f, 0.18f);
            for (int i = 0; i < 3; i++) k.Use(i == 1 ? Slot.PaintDark : Slot.Paint).Plate(skull, 0.335f, 0.665f, 0.060f + i * 0.046f, 0.112f + i * 0.046f, 0.024f - i * 0.006f, 0.16f);
            // Герб на чолі.
            k.PushOn(skull, 0f, 0.246f, 0.028f);
            k.Use(Slot.Gold).Prism(new[] { new Vector2(-0.060f, 0.055f), new Vector2(-0.012f, -0.012f), new Vector2(0f, -0.030f), new Vector2(0.012f, -0.012f), new Vector2(0.060f, 0.055f), new Vector2(0.014f, 0.022f), new Vector2(-0.014f, 0.022f) }, 0.012f, 0.003f);
            k.Use(Slot.Glow).Box(0f, 0.004f, 0.008f, 0.012f, 0.018f, 0.006f, 0.002f);
            k.Pop();
            // Гребінь через маківку.
            var side = Form.Egg(Vector3.zero, 0.178f, 0.150f, 0.150f, 0.176f, 0.180f, 2.25f);
            k.Push(0f, 0.175f, -0.006f, 0f, 0f, 90f).Use(Slot.SteelDark).Plate(side, 0.120f, 0.400f, -0.014f, 0.014f, 0.024f, 0f, 0f, 0f, 0f, 0.005f).Pop();
        }

        private static void BuildNinjaArm(MeshKit upper, MeshKit fore, MeshKit hand)
        {
            var arm = new Form(Form.At(-0.305f, 0.046f, 0.048f, 0.048f, 2.1f), Form.At(-0.20f, 0.056f, 0.060f, 0.058f, 2.1f), Form.At(-0.09f, 0.064f, 0.068f, 0.066f, 2.1f), Form.At(0.02f, 0.060f, 0.064f, 0.064f, 2.1f), Form.At(0.06f, 0.028f, 0.032f, 0.032f, 2f));
            upper.Use(Slot.Rubber).Loft(arm, 18, 2);
            upper.Use(Slot.Steel).Plate(arm, 0.070f, 0.430f, -0.225f, -0.150f, 0.012f, 0.24f);
            upper.Use(Slot.SteelDark).Band(arm, -0.262f, 0.018f, 0.009f);
            upper.Use(Slot.SteelDark).Band(arm, -0.238f, 0.014f, 0.007f);

            // Наруч: сталева плита з лезом-плавником, обмотка, кільце.
            fore.Use(Slot.Rubber).Bellows(0.048f, 0.050f, -0.050f, 0.095f, 4, 0.10f, 14);
            var cuff = new Form(Form.At(-0.290f, 0.040f, 0.042f, 0.041f, 2.1f), Form.At(-0.235f, 0.050f, 0.054f, 0.050f, 2.3f), Form.At(-0.135f, 0.060f, 0.066f, 0.062f, 2.4f), Form.At(-0.050f, 0.052f, 0.056f, 0.054f, 2.3f), Form.At(-0.025f, 0.040f, 0.043f, 0.042f, 2.1f));
            fore.Use(Slot.SteelDark).Loft(cuff, 20, 2);
            fore.Use(Slot.Steel).Plate(cuff, 0.030f, 0.470f, -0.225f, -0.060f, 0.016f, 0.20f, 0.014f, 0.014f);
            fore.Use(Slot.Paint).Plate(cuff, 0.130f, 0.370f, -0.200f, -0.085f, 0.009f, 0.24f, 0.010f, 0.010f, 0.016f);
            for (int i = 0; i < 3; i++) fore.Use(Slot.PaintLight).Band(cuff, -0.250f - i * 0.014f, 0.011f, 0.006f);
            fore.PushOn(cuff, 0.25f, -0.140f, 0.025f).Use(Slot.Glow).Box(0f, 0f, 0f, 0.008f, 0.075f, 0.006f, 0.002f).Pop();
            fore.Push(0.026f, -0.150f, -0.062f, 0f, 14f, 0f).Use(Slot.White).Side(0.008f, 0.002f, 0.020f, -0.045f, -0.052f, 0.085f, 0.020f, 0.050f).Pop();

            hand.Fist(0.120f, Slot.Rubber, Slot.Steel);
        }

        /// <summary>Самурайський наплічник: чотири вигнуті пластини напустом, кожна з кромкою й заклепками.</summary>
        private static void BuildNinjaPad(MeshKit k)
        {
            for (int i = 0; i < 4; i++)
            {
                k.Push(0.030f + i * 0.012f, 0.040f - i * 0.046f, 0f, 0f, 0f, -20f + i * 2f);
                var plate = Form.Egg(new Vector3(-0.020f, -0.030f, 0f), 0.104f - i * 0.002f, 0.085f, 0.060f, 0.142f - i * 0.006f, 0.142f - i * 0.006f, 2.7f, -50f, 90f);
                if (i == 0) k.Use(Slot.Paint).Loft(plate, 26, 1);
                else k.Use(i == 2 ? Slot.PaintDark : Slot.Paint).Plate(plate, 0.030f, 0.470f, -0.062f, 0.012f, 0.012f, 0.10f);
                k.Use(Slot.White).Plate(plate, 0.025f, 0.475f, -0.070f, -0.054f, 0.016f, 0f, 0f, 0f, 0f, 0.003f);
                for (int r = 0; r < 4; r++) k.PushOn(plate, 0.08f + r * 0.113f, -0.030f, 0.012f).Use(Slot.Gold).Stud(0f, 0f, 0f, 0.005f, 0.004f).Pop();
                k.Pop();
            }
        }

        private static void BuildNinjaLeg(MeshKit thigh, MeshKit shin, MeshKit foot)
        {
            // Широкі штани, зібрані під коліном.
            var cloth = new Form(Form.At(-0.395f, 0.074f, 0.080f, 0.078f, 2.1f), Form.At(-0.33f, 0.098f, 0.106f, 0.104f, 2.2f), Form.At(-0.20f, 0.110f, 0.118f, 0.118f, 2.3f), Form.At(-0.06f, 0.104f, 0.110f, 0.112f, 2.3f), Form.At(0.04f, 0.062f, 0.066f, 0.068f, 2.1f));
            thigh.Use(Slot.Rubber).Loft(cloth, 22, 2);
            for (int i = 0; i < 7; i++) // складки тканини
            {
                float u = 0.07f + i / 7f;
                thigh.Use(Slot.Rubber).Tube(0.012f, 6, cloth.Point(u, cloth.At(-0.375f)), cloth.Point(u + 0.015f, cloth.At(-0.28f)), cloth.Point(u + 0.035f, cloth.At(-0.17f)), cloth.Point(u + 0.045f, cloth.At(-0.09f)));
            }
            thigh.Use(Slot.SteelDark).Plate(cloth, -0.130f, 0.130f, -0.290f, -0.110f, 0.018f, 0.24f, 0.016f, 0.010f, 0.004f);
            thigh.Use(Slot.Steel).Plate(cloth, -0.070f, 0.070f, -0.255f, -0.150f, 0.008f, 0.26f, 0.010f, 0f, 0.022f);
            thigh.Use(Slot.PaintLight).Band(cloth, -0.350f, 0.018f, 0.010f);
            thigh.Use(Slot.PaintLight).Band(cloth, -0.372f, 0.016f, 0.010f);

            // Коліно — гострий щиток; гомілка — плита з ребром, обмотка на литці.
            shin.Use(Slot.Rubber).Ball(0.068f, 16, 9);
            var cap = Form.Egg(new Vector3(0f, 0f, 0.010f), 0.072f, 0.090f, 0.090f, 0.092f, 0.060f, 2.5f, -72f, 72f);
            shin.Use(Slot.Gold).Plate(cap, -0.180f, 0.180f, -0.070f, 0.058f, 0.016f, 0.26f, 0.018f, 0.020f);
            shin.Use(Slot.Paint).Plate(cap, -0.090f, 0.090f, -0.042f, 0.030f, 0.008f, 0.26f, 0.008f, 0.008f, 0.016f);
            var calf = new Form(Form.At(-0.370f, 0.048f, 0.052f, 0.052f, 2.1f), Form.At(-0.28f, 0.058f, 0.066f, 0.064f, 2.3f), Form.At(-0.16f, 0.068f, 0.076f, 0.086f, 2.4f), Form.At(-0.07f, 0.064f, 0.070f, 0.076f, 2.3f), Form.At(-0.03f, 0.050f, 0.054f, 0.054f, 2.1f));
            shin.Use(Slot.Rubber).Loft(calf, 20, 2);
            shin.Use(Slot.Paint).Plate(calf, -0.170f, 0.170f, -0.345f, -0.075f, 0.018f, 0.20f, 0.010f, 0.024f);
            shin.Use(Slot.White).Plate(calf, -0.040f, 0.040f, -0.325f, -0.080f, 0.012f, 0.28f, 0f, 0.020f, 0.018f);
            shin.Use(Slot.Steel).Twin(calf, 0.195f, 0.330f, -0.300f, -0.100f, 0.012f, 0.24f);
            for (int i = 0; i < 5; i++) shin.Use(i % 2 == 0 ? Slot.PaintLight : Slot.SteelDark).Plate(calf, 0.360f, 0.640f, -0.320f + i * 0.046f, -0.284f + i * 0.046f, 0.010f, 0.10f);

            // Табі: носок із розділеним великим пальцем.
            foot.Use(Slot.Rubber).Ball(0.054f, 14, 8);
            foot.Use(Slot.SteelDark).Side(0.118f, 0.014f, -0.075f, -0.092f, 0.120f, -0.092f, 0.130f, -0.052f, 0.070f, -0.006f, 0.036f, 0.042f, -0.050f, 0.044f, -0.080f, -0.010f);
            foot.Use(Slot.SteelDark).Push(0.022f, 0f, 0f, 0f, 5f, 0f).Side(0.070f, 0.012f, 0.090f, -0.094f, 0.195f, -0.094f, 0.208f, -0.076f, 0.180f, -0.050f, 0.095f, -0.030f).Pop();
            foot.Push(-0.042f, 0f, 0f, 0f, -5f, 0f).Side(0.042f, 0.010f, 0.090f, -0.094f, 0.188f, -0.094f, 0.200f, -0.076f, 0.172f, -0.050f, 0.095f, -0.030f).Pop();
            foot.Use(Slot.Paint).Side(0.126f, 0.010f, 0.000f, -0.034f, 0.090f, -0.056f, 0.098f, -0.022f, 0.052f, 0.040f, 0.006f, 0.050f);
            foot.Use(Slot.PaintDark).Side(0.128f, 0.008f, -0.092f, -0.090f, -0.030f, -0.090f, -0.026f, -0.010f, -0.076f, 0.014f);
            foot.Use(Slot.Rubber).Side(0.132f, 0.005f, -0.092f, -0.110f, 0.125f, -0.110f, 0.128f, -0.090f, -0.096f, -0.088f);
            foot.Side(0.120f, 0.005f, 0.118f, -0.110f, 0.196f, -0.110f, 0.212f, -0.092f, 0.118f, -0.090f);
        }

        /// <summary>Енергокатана. Нуль — середина руків'я, лезо вздовж Z, різальний край униз (−Y).</summary>
        private static void BuildKatana(ModelBuilder model)
        {
            MeshKit k = model.Kit("Weapon");
            k.Push(0f, 0f, -0.17f, 90f);
            k.Use(Slot.Rubber).Cylinder(0.024f, 0.024f, 0.320f, 12, 0.006f);
            for (int i = 0; i < 7; i++) // ромбічне обплетення
                foreach (float s in Sides) k.Use(Slot.PaintLight).Push(0f, 0.040f + i * 0.036f, 0f, 24f * s, 0f, 0f).Torus(0.0245f, 0.0045f, 14, 5).Pop();
            k.Use(Slot.Gold).Cylinder(0.031f, 0.029f, 0.034f, 12, 0.007f, -0.022f).Cylinder(0.029f, 0.030f, 0.020f, 12, 0.005f, 0.296f);
            k.Use(Slot.Gold).Push(0f, 0.316f, 0f).Ngon(8, 0.080f, 0.076f, 0.016f, 0.005f, 22.5f).Pop();
            k.Use(Slot.SteelDark).Push(0f, 0.330f, 0f).Ngon(8, 0.056f, 0.050f, 0.008f, 0.003f, 22.5f).Pop();
            k.Pop();
            // Лезо трохи вигнуте: секції, кожна повернута на пару градусів. Сталевий обушок і світний різальний край.
            float z = 0.17f, y = 0f, angle = 0f;
            const int parts = 9;
            for (int i = 0; i < parts; i++)
            {
                const float length = 0.128f;
                bool tip = i == parts - 1;
                float width = 0.058f - i * 0.0022f;
                k.Push(0f, y, z, -angle);
                k.Use(Slot.Steel).Box(0f, width * 0.30f, length * 0.5f, 0.014f, width * 0.24f, length + 0.010f, 0.003f);
                k.Use(Slot.Hot).Box(0f, width * 0.06f, length * 0.5f, 0.013f, width * 0.28f, length + 0.010f, 0.003f);
                if (tip) k.Use(Slot.Glow).Side(0.012f, 0.002f, -0.005f, -width * 0.62f, length * 0.55f, -width * 0.40f, length * 1.25f, width * 0.36f, -0.005f, width * 0.10f);
                else k.Use(Slot.Glow).Block(0f, -width * 0.64f, length * 0.5f, 0.003f, length + 0.010f, 0.022f, length + 0.010f, width * 0.62f, 0.001f);
                k.Pop();
                z += Mathf.Cos(angle * Mathf.Deg2Rad) * length;
                y += Mathf.Sin(angle * Mathf.Deg2Rad) * length;
                angle += 1.7f;
            }
            model.Point("GripR", "Weapon", 0f, 0f, 0.06f);
            model.Point("GripL", "Weapon", 0f, 0f, -0.09f);
            model.Point("BladeBase", "Weapon", 0f, 0f, 0.26f);
            model.Point("BladeTip", "Weapon", 0f, y, z);
        }
    }
}
