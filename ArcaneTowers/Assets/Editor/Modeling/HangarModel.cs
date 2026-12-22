using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Ангар за головним меню. Посередині — платформа із загоном, за нею шестикутна брама, під стелею ферми з
    /// лампами, обабіч роборуки, що сканують Меха й зварюють деталі, турелі й мехи на зберіганні, ящики. Осі конструктора: Y — угору, Z — до глядача.
    /// Верх платформи — на висоті 0, бо юніти завжди стоять на нульовій висоті; підлога нижча на Deck.
    /// </summary>
    public static class HangarModel
    {
        private const float Deck = 0.36f;
        private const float HalfWidth = 11.5f, Back = -12.5f, Front = 11f, Ceiling = 8.4f;
        private const float ArmX = 5.3f, ArmZ = -3.1f, JigX = 4.85f, JigZ = -1.35f; // роборуки й візки з деталями
        private const string Prefab = "Assets/Prefabs/Arena/Hangar.prefab";

        private static readonly Vector2 Center = new Vector2(200f, 0f); // далеко від поля бою, щоб не потрапляти в кадр

        // ---------- Сцена меню ----------

        /// <summary>Ангар, загін у ньому й скрипт, що все це оживляє.</summary>
        public static MenuStage CreateStage(CameraRig rig)
        {
            var root = new GameObject("MenuStage");
            root.transform.SetPositionAndRotation(Field.Point(Center), Field.Facing(Vector2.down));
            GameObject hangar = ModelBuilder.SavePrefab(Build("Assets/Art/Models/Hangar"), Prefab);
            var room = (GameObject)PrefabUtility.InstantiatePrefab(hangar, root.transform);

            Light[] lamps =
            {
                Lamp(root, "RimLeft", 2.2f, 5.0f, -3.6f, new Color(0.45f, 0.82f, 1f), 11f, 7f),
                Lamp(root, "RimRight", -2.2f, 4.8f, -3.6f, new Color(0.70f, 0.60f, 1f), 11f, 7f),
                Lamp(root, "Door", 0f, 3.6f, -10.2f, new Color(0.25f, 0.70f, 1f), 16f, 9f)
            };
            Lamp(root, "Warm", -2.4f, 2.8f, 5f, new Color(1f, 0.82f, 0.62f), 6f, 10f);
            Lamp(root, "Deck", 0f, 0.9f, 3.4f, new Color(0.25f, 0.80f, 1f), 1.6f, 4.5f);
            CreateDust(root.transform);

            MenuStage stage = root.AddComponent<MenuStage>();
            UnitView mech = Actor(root, "Mech", 0f, 0f, 1.12f);
            UnitView[] squad = { Actor(root, "Ninja", 2.3f, 0.5f, 1.05f), Actor(root, "Trooper", -2.3f, 0.5f, 1.05f), Actor(root, "Drone", 2.9f, -3.4f, 0.8f), Actor(root, "Drone", -3.1f, -3.8f, 0.8f) };
            SetField(stage, "rig", rig);
            SetField(stage, "mech", mech);
            SetList(stage, "squad", squad);
            SetList(stage, "spinning", new Object[] { Find(room, "RingA"), Find(room, "RingB") });
            SetList(stage, "flicker", lamps);

            var data = new SerializedObject(stage);
            SetShot(data.FindProperty("wide"), root.transform, new Vector3(0f, 2.3f, 12.2f), new Vector3(0f, 1.15f, 0f), 30f);
            SetShot(data.FindProperty("tall"), root.transform, new Vector3(0f, 2.7f, 13.2f), new Vector3(0f, 1.62f, 0f), 45f);
            SerializedProperty yaws = data.FindProperty("squadYaw");
            float[] values = { 168f, 194f, 170f, 188f };
            yaws.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) yaws.GetArrayElementAtIndex(i).floatValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            return stage;
        }

        private static void SetShot(SerializedProperty shot, Transform root, Vector3 position, Vector3 target, float fov)
        {
            shot.FindPropertyRelative("position").vector3Value = root.TransformPoint(position);
            shot.FindPropertyRelative("target").vector3Value = root.TransformPoint(target);
            shot.FindPropertyRelative("fov").floatValue = fov;
        }

        private static UnitView Actor(GameObject root, string name, float x, float z, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Units/{name}_Player.prefab");
            var view = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform)).GetComponent<UnitView>();
            view.transform.localPosition = new Vector3(x, 0f, z);
            view.transform.localScale = Vector3.one * scale;
            return view;
        }

        private static Light Lamp(GameObject root, string name, float x, float y, float z, Color color, float intensity, float range)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(x, y, z);
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private static Transform Find(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            throw new System.ArgumentException("Немає деталі " + name);
        }

        /// <summary>Порошинки у світлі ламп.</summary>
        private static void CreateDust(Transform root)
        {
            var system = new GameObject("Dust").AddComponent<ParticleSystem>();
            system.transform.SetParent(root, false);
            system.transform.localPosition = new Vector3(0f, 2.6f, 0.5f);
            ParticleSystem.MainModule main = system.main;
            main.loop = main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.85f, 1f, 0.7f), new Color(0.8f, 0.7f, 1f, 0.35f));
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 11f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 5.5f, 11f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.16f;
            noise.frequency = 0.25f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Palette.Glow("Dust", FxAssets.Soft(), 2.2f, 0.2f);
        }

        // ---------- Модель ----------

        private static Material Room => Palette.Dimmed(Team.Player, "Hangar", new Color(0.25f, 0.30f, 0.46f));
        private static Material Ground => Palette.Dimmed(Team.Player, "HangarFloor", new Color(0.105f, 0.135f, 0.225f));
        private static Material Metal => Palette.Dimmed(Team.Player, "Platform", new Color(0.36f, 0.43f, 0.62f));
        private static Material Tools => Palette.Dimmed(Team.Player, "Tools", new Color(0.55f, 0.52f, 0.58f));
        private static Material Stored => Palette.Dimmed(Team.Player, "Stored", new Color(0.26f, 0.31f, 0.44f));

        public static GameObject Build(string folder)
        {
            var model = new ModelBuilder("Hangar");
            BuildFloor(model.Bone("Floor", "", 0f, -Deck, 0f, 0f, 0f, 0f, Ground));
            BuildPlatform(model.Bone("Platform", "", 0f, 0f, 0f, 0f, 0f, 0f, Metal));
            BuildDoor(model.Bone("Door", "", 0f, 3.75f, Back, 0f, 0f, 0f, Room));
            BuildWalls(model.Bone("Walls", "", 0f, -Deck, 0f, 0f, 0f, 0f, Room));
            BuildCeiling(model.Bone("Ceiling", "", 0f, 0f, 0f, 0f, 0f, 0f, Room));
            MeshKit gear = model.Bone("Gear", "", 0f, -Deck, 0f, 0f, 0f, 0f, Tools);
            for (int i = 0; i < 2; i++)
            {
                BuildArm(model, gear, i, i == 0 ? -ArmX : ArmX, ArmZ);
                BuildJig(gear, i == 0 ? -JigX : JigX, JigZ, i == 0 ? -20f : 20f);
            }
            BuildCargo(gear);

            MeshKit dashes = model.Bone("RingA", "", 0f, 0.012f, 0f);
            for (int i = 0; i < 36; i++)
            {
                dashes.Push(0f, 0f, 0f, 0f, i * 10f, 0f);
                dashes.Use(Slot.Glow).Box(0f, 0f, 1.92f, i % 3 == 0 ? 0.20f : 0.07f, 0.012f, i % 3 == 0 ? 0.07f : 0.04f, 0f);
                dashes.Pop();
            }
            MeshKit arcs = model.Bone("RingB", "", 0f, 0.10f, 0f);
            for (int i = 0; i < 4; i++)
            {
                arcs.Push(0f, 0f, 0f, 0f, i * 90f, 0f);
                arcs.Use(Slot.Glow).Torus(3.78f, 0.022f, 20, 6, 52f);
                arcs.Use(Slot.Steel).Torus(3.90f, 0.05f, 20, 6, 52f, 0.6f);
                arcs.Pop();
            }

            GameObject hangar = model.Finish(folder + "/Hangar.asset", Palette.BlueMaterial, 1.3f, false, 1f);
            foreach (MeshRenderer r in hangar.GetComponentsInChildren<MeshRenderer>())
                if (r.name != "Platform" && r.name != "Gear" && !r.name.StartsWith("Arm")) r.shadowCastingMode = ShadowCastingMode.Off; // стіни й стеля не затуляють «сонце»

            for (int i = 0; i < 2; i++) AddArm(hangar, i, folder);
            AddStored(hangar.transform);
            AddLightShapes(hangar.transform, folder);
            return hangar;
        }

        private static void BuildFloor(MeshKit k)
        {
            var random = new System.Random(7);
            k.Use(Slot.Rubber).Box(0f, -0.2f, -1f, HalfWidth * 2f + 1f, 0.2f, 26f, 0f);
            const float radius = 1.02f;
            for (int q = -8; q <= 8; q++)
                for (int r = -8; r <= 6; r++)
                {
                    float x = q * radius * 1.5f, z = (r + Mathf.Abs(q) % 2 * 0.5f) * radius * Mathf.Sqrt(3f);
                    if (Mathf.Abs(x) > HalfWidth || z < Back || new Vector2(x, z).magnitude < 3f || (Mathf.Abs(x) < 1.4f && z < 0f)) continue;
                    double tone = random.NextDouble();
                    k.Use(tone < 0.55 ? Slot.FloorB : tone < 0.92 ? Slot.FloorA : Slot.FloorC);
                    k.Push(x, -0.12f, z);
                    k.Ngon(6, radius - 0.025f, radius - 0.025f, 0.12f, 0.022f, 30f);
                    if (new Vector2(x, z).magnitude > 5.3f && Mathf.Abs(x) > 2.8f)
                    {
                        k.Push(0f, 0.12f, 0f);
                        ArenaModel.PlateDetail(k, random.NextDouble() * 0.85, (float)tone);
                        k.Pop();
                    }
                    k.Pop();
                }

            // Доріжка від брами до платформи: рейки й попереджувальні смуги.
            for (int i = 0; i < 8; i++)
            {
                float z = -4.2f - i * 1.05f;
                k.Use(i % 2 == 0 ? Slot.FloorC : Slot.FloorA).Box(0f, -0.05f, z, 2.5f, 0.12f, 1.0f, 0.02f);
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Use(Slot.SteelDark).Box(1.52f * s, -0.02f, z, 0.42f, 0.12f, 1.03f, 0.02f);
                    k.Use(Slot.Steel).Box(1.52f * s, 0.055f, z, 0.12f, 0.05f, 1.05f, 0.01f);
                    k.Push(1.96f * s, 0.005f, z, -90f, 90f, 0f).Hazard(0f, 0f, 0f, 1.03f, 0.24f, 5, 0.02f).Pop();
                    foreach (float b in new[] { -0.36f, 0.36f }) k.Use(Slot.SteelDark).Box(1.52f * s, 0.045f, z + b, 0.30f, 0.05f, 0.09f, 0.012f).Use(Slot.Steel).Bolt(1.41f * s, 0.07f, z + b, 0.022f, 0.012f).Bolt(1.63f * s, 0.07f, z + b, 0.022f, 0.012f);
                    k.Use(Slot.SteelDark).Bolt(1.12f * s, 0.01f, z - 0.38f, 0.03f, 0.012f).Bolt(1.12f * s, 0.01f, z + 0.38f, 0.03f, 0.012f);
                }
                if (i % 2 == 1) // стрілки до платформи
                    foreach (float s in new[] { -1f, 1f }) k.Use(Slot.PaintDark).Push(0.24f * s, 0.012f, z, 0f, -36f * s, 0f).Box(0f, 0f, 0f, 0.62f, 0.012f, 0.17f, 0.003f).Pop();
            }
            // Пунктир довкола платформи.
            for (int i = 0; i < 40; i++)
            {
                k.Push(0f, 0.006f, 0f, 0f, i * 9f, 0f);
                if (i % 2 == 0) k.Use(Slot.Gold).Box(0f, 0f, 4.55f, 0.52f, 0.02f, 0.13f, 0.004f);
                k.Pop();
            }
            // Кабелі живлення від платформи до стін.
            foreach (float s in new[] { -1f, 1f })
            {
                k.Hose(0.085f, Slot.Rubber, new Vector3(3.6f * s, 0.10f, 2.2f), new Vector3(5.0f * s, 0.06f, 3.1f), new Vector3(6.4f * s, 0.06f, 2.6f), new Vector3(8.2f * s, 0.06f, 3.3f), new Vector3(11f * s, 0.06f, 3.0f));
                k.Hose(0.060f, Slot.Orange, new Vector3(3.8f * s, 0.10f, 1.8f), new Vector3(5.2f * s, 0.05f, 2.5f), new Vector3(6.8f * s, 0.05f, 2.1f), new Vector3(8.4f * s, 0.05f, 2.7f), new Vector3(11f * s, 0.05f, 2.5f));
                k.Use(Slot.Steel).Box(5.9f * s, 0.07f, 2.62f, 0.12f, 0.16f, 0.62f, 0.02f).Box(8.0f * s, 0.07f, 2.95f, 0.12f, 0.16f, 0.72f, 0.02f);
            }
        }

        private static void BuildPlatform(MeshKit k)
        {
            k.Use(Slot.SteelDark).Ngon(48, 4.12f, 3.98f, 0.15f, 0.03f, 0f, -Deck);
            k.Use(Slot.Paint).Ngon(48, 3.92f, 3.72f, 0.14f, 0.03f, 0f, -0.215f);
            k.Use(Slot.Glow).Ngon(48, 3.66f, 3.66f, 0.03f, 0f, 0f, -0.08f);
            k.Use(Slot.SteelDark).Ngon(48, 3.60f, 3.55f, 0.045f, 0.012f, 0f, -0.06f);
            for (int i = 0; i < 16; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 22.5f, 0f);
                // Клин верхньої плити.
                float a = 10.6f * Mathf.Deg2Rad;
                k.Use(i % 2 == 0 ? Slot.FloorC : Slot.FloorA).Slab(new[]
                {
                    new Vector2(-Mathf.Sin(a) * 3.46f, Mathf.Cos(a) * 3.46f), new Vector2(Mathf.Sin(a) * 3.46f, Mathf.Cos(a) * 3.46f),
                    new Vector2(Mathf.Sin(a) * 2.12f, Mathf.Cos(a) * 2.12f), new Vector2(-Mathf.Sin(a) * 2.12f, Mathf.Cos(a) * 2.12f)
                }, -0.03f, 0.03f, 0.008f);
                k.Use(Slot.Steel).Bolt(-0.42f, 0f, 3.28f, 0.035f, 0.012f).Bolt(0.42f, 0f, 3.28f, 0.035f, 0.012f).Bolt(-0.27f, 0f, 2.26f, 0.030f, 0.012f).Bolt(0.27f, 0f, 2.26f, 0.030f, 0.012f);
                if (i % 4 == 0) // світлова решітка у плиті
                {
                    k.Use(Slot.SteelDark).Box(0f, 0.002f, 2.78f, 0.56f, 0.012f, 0.50f, 0.004f);
                    k.Use(Slot.Glow).Box(0f, 0.004f, 2.78f, 0.46f, 0.012f, 0.40f, 0f);
                    for (int j = 0; j < 5; j++) k.Use(Slot.Steel).Box(0f, 0.012f, 2.78f - 0.16f + j * 0.08f, 0.50f, 0.012f, 0.030f, 0.002f);
                }
                else if (i % 4 == 2) // шеврони до центру
                {
                    for (int j = 0; j < 2; j++)
                        foreach (float s in new[] { -1f, 1f }) k.Use(Slot.Paint).Push(0.115f * s, 0.002f, 2.68f + j * 0.24f, 0f, -34f * s, 0f).Box(0f, 0f, 0f, 0.29f, 0.010f, 0.075f, 0.002f).Pop();
                }
                else // накладка з гвинтами
                {
                    k.Use(Slot.FloorB).Box(0f, 0.003f, 2.80f, 0.70f, 0.012f, 0.46f, 0.005f);
                    foreach (float bx in new[] { -0.30f, 0.30f }) k.Use(Slot.SteelDark).Bolt(bx, 0.009f, 2.63f, 0.022f, 0.010f).Bolt(bx, 0.009f, 2.97f, 0.022f, 0.010f);
                }
                k.Push(0f, 0f, 0f, 0f, 11.25f, 0f); // на стику клинів — болти обода й ніша з механізмами
                k.Push(0f, -0.285f, 4.055f, -20f).Greeble(0f, 0f, 0f, 0.95f, 0.10f, 40 + i, 0.07f, 0.03f).Pop();
                k.Use(Slot.Steel).Bolt(0f, -0.075f, 3.80f, 0.035f, 0.018f);
                k.Pop();
                if (i % 2 == 0)
                {
                    foreach (float bx in new[] { -0.18f, 0.18f }) k.Use(Slot.SteelDark).Bolt(bx, 0.038f, 3.78f, 0.026f, 0.014f);
                    // Затискачі з лампами на краю.
                    k.Use(Slot.Steel).Block(0f, -0.20f, 3.84f, 0.62f, 0.34f, 0.46f, 0.22f, 0.24f, 0.03f);
                    k.Use(Slot.Glow).Box(0f, 0.03f, 3.90f, 0.26f, 0.05f, 0.10f, 0.01f);
                }
                else
                {
                    k.Push(0f, -0.145f, 3.845f, -35f).Hazard(0f, 0f, 0f, 0.92f, 0.11f, 9, 0.02f).Pop();
                }
                k.Pop();
            }
            k.Use(Slot.FloorB).Ngon(48, 2.06f, 2.06f, 0.024f, 0.008f, 0f, -0.03f);
            k.Use(Slot.Paint);
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, -0.004f, 0f, 0f, i * 60f + 30f, 0f);
                k.Box(0f, 0f, 1.36f, 1.54f, 0.012f, 0.10f, 0.003f);
                k.Pop();
            }
        }

        /// <summary>Брама: шестикутна рама, шість пелюсток діафрагми й маточина. Центр — у нулі, лицем до +Z.</summary>
        private static void BuildDoor(MeshKit k)
        {
            float side = Mathf.Tan(30f * Mathf.Deg2Rad);
            k.Use(Slot.Rubber).Box(0f, 0f, -0.35f, 9.6f, 8.6f, 0.2f, 0f);
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, 0f, 0f, 0f, 0f, i * 60f);
                // Рама.
                k.Use(Slot.SteelDark).Box(0f, 4.15f, 0.30f, 4.95f, 0.90f, 1.10f, 0.10f);
                k.Use(Slot.Paint).Box(0f, 4.22f, 0.88f, 3.9f, 0.46f, 0.14f, 0.05f);
                k.Use(Slot.Glow).Box(0f, 3.76f, 0.62f, 4.1f, 0.09f, 0.09f, 0.01f);
                k.Use(Slot.Gold).Box(-1.35f, 4.22f, 0.97f, 0.5f, 0.12f, 0.03f, 0.01f).Box(1.35f, 4.22f, 0.97f, 0.5f, 0.12f, 0.03f, 0.01f);
                k.Greeble(0f, 4.22f, 0.95f, 1.7f, 0.30f, 90 + i, 0.16f, 0.07f);
                for (int b = -4; b <= 4; b++) k.Use(Slot.Steel).Stud(b * 0.46f, 3.90f, 0.86f, 0.040f, 0.03f).Stud(b * 0.46f, 4.54f, 0.86f, 0.040f, 0.03f);
                foreach (float s in new[] { -1f, 1f }) k.Piston(new Vector3(1.75f * s, 3.95f, 0.62f), new Vector3(1.05f * s, 3.05f, 0.34f), 0.085f);

                // Пелюстка.
                const float outer = 3.66f, inner = 0.86f, gap = 0.05f;
                k.Push(0f, 0f, 0.05f);
                k.Use(i % 2 == 0 ? Slot.FloorC : Slot.PaintDark).Prism(new[]
                {
                    new Vector2(-inner * side + gap, inner), new Vector2(-outer * side + gap, outer), new Vector2(outer * side - gap, outer), new Vector2(inner * side - gap, inner)
                }, 0.30f, 0.05f);
                k.Use(Slot.Steel).Push(0f, 0f, 0.18f).Prism(new[]
                {
                    new Vector2(-1.55f * side + 0.05f, 1.75f), new Vector2(-3.1f * side + 0.05f, 3.3f), new Vector2(3.1f * side - 0.05f, 3.3f), new Vector2(1.55f * side - 0.05f, 1.75f)
                }, 0.14f, 0.04f, 0.94f).Pop();
                k.Use(Slot.SteelDark).Vent(0f, 2.62f, 0.27f, 1.5f, 0.62f, 4, 0.05f, 30f);
                k.Hazard(0f, 1.42f, 0.17f, 1.10f, 0.16f, 8, 0.02f);
                k.Use(Slot.Paint).Box(0f, 2.05f, 0.27f, 0.90f, 0.20f, 0.04f, 0.015f).Use(Slot.White).Digits("0" + (i + 1), 0f, 2.05f, 0.295f, 0.13f, 0.012f);
                foreach (float s in new[] { -1f, 1f })
                {
                    for (int b = 0; b < 4; b++) k.Use(Slot.Steel).Stud((0.92f + b * 0.27f) * s, 1.98f + b * 0.40f, 0.26f, 0.034f, 0.026f);
                    k.Use(Slot.Glow).Box(1.28f * s, 3.14f, 0.265f, 0.22f, 0.05f, 0.03f, 0.008f);
                }
                k.Pop();
                k.Pop();

                k.Push(0f, 0f, 0f, 0f, 0f, i * 60f + 30f);
                k.Use(Slot.Glow).Box(0f, 2.5f, 0.10f, 0.045f, 3.0f, 0.10f, 0f); // шов між пелюстками світиться
                k.Use(Slot.Steel).Block(0f, 4.35f, 0.45f, 0.95f, 1.35f, 0.70f, 1.15f, 0.75f, 0.08f);
                k.Use(Slot.White).Box(0f, 4.72f, 1.06f, 0.46f, 0.34f, 0.08f, 0.03f);
                k.Pop();
            }
            k.Push(0f, 0f, 0.12f, 90f);
            k.Use(Slot.SteelDark).Ngon(6, 1.06f, 0.96f, 0.34f, 0.05f, 30f);
            k.Use(Slot.Glow).Torus(0.66f, 0.045f, 36, 8);
            k.Push(0f, 0.34f, 0f);
            k.Use(Slot.Glow).Torus(0.62f, 0.035f, 36, 8);
            k.Use(Slot.Steel).Cylinder(0.50f, 0.44f, 0.12f, 28, 0.03f);
            k.Use(Slot.Paint).Ngon(6, 0.30f, 0.26f, 0.18f, 0.03f, 30f);
            k.Pop().Pop();
        }

        private static void BuildWalls(MeshKit k)
        {
            float top = Ceiling + Deck;
            // Задня стіна: панелі обабіч брами.
            k.Use(Slot.SteelDark).Box(0f, top * 0.5f, Back - 0.75f, HalfWidth * 2f + 1f, top + 0.4f, 0.5f, 0f);
            foreach (float s in new[] { -1f, 1f })
                for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (5.95f + i * 2.25f) * s, y = 1.1f + row * 2.2f;
                        k.Use((row + i) % 3 == 0 ? Slot.FloorA : Slot.FloorB).Box(x, y, Back - 0.35f, 2.16f, 2.1f, 0.4f, 0.07f);
                        if ((row * 2 + i) % 4 == 1) k.Use(Slot.Rubber).Vent(x, y, Back - 0.12f, 1.5f, 1.2f, 6, 0.08f, 28f);
                        else if ((row * 2 + i) % 4 == 3) k.Greeble(x, y, Back - 0.16f, 1.6f, 1.4f, 300 + row * 8 + i, 0.30f, 0.12f);
                        k.Use(Slot.Steel).Studs(x, y, Back - 0.15f, 1.94f, 1.86f, 0.045f);
                        if ((row + i * 2) % 5 == 2) k.Use(Slot.Glow).Box(x, y - 0.72f, Back - 0.13f, 1.3f, 0.06f, 0.05f, 0.01f);
                    }
            foreach (float s in new[] { -1f, 1f })
            {
                // Світлова колона й труби поруч із брамою.
                k.Use(Slot.Steel).Block(5.02f * s, 0f, Back + 0.1f, 0.52f, 0.6f, 0.52f, 0.6f, top, 0.06f);
                k.Use(Slot.Glow).Box(5.02f * s, top * 0.5f, Back + 0.43f, 0.12f, top - 1.6f, 0.06f, 0.01f);

                k.Push(HalfWidth * s, 0f, 0f, 0f, -90f * s, 0f); // X — уздовж стіни, Z — усередину
                for (int i = -4; i <= 3; i++)
                {
                    float x = i * 3.1f + 0.6f;
                    k.Use(Slot.SteelDark).Box(x, top * 0.5f, -0.35f, 3.06f, top, 0.5f, 0.05f);
                    k.Use(Slot.FloorB).Box(x, 1.35f, -0.05f, 2.5f, 2.2f, 0.24f, 0.08f);
                    k.Use(i % 2 == 0 ? Slot.PaintDark : Slot.FloorA).Box(x, 4.15f, -0.05f, 2.5f, 2.9f, 0.24f, 0.08f);
                    if (i % 2 == 0) k.Use(Slot.Rubber).Vent(x, 4.15f, 0.10f, 1.9f, 1.9f, 7, 0.09f, 28f);
                    else k.Use(Slot.Glow).Box(x, 5.2f, 0.09f, 1.7f, 0.08f, 0.05f, 0.01f).Box(x, 3.1f, 0.09f, 1.7f, 0.05f, 0.05f, 0.01f);
                    k.Use(Slot.Gold).Box(x, 0.42f, 0.09f, 1.6f, 0.10f, 0.04f, 0.01f);
                    // Пілон зі світлом.
                    k.Use(Slot.Steel).Block(x + 1.55f, 0f, 0.12f, 0.56f, 0.72f, 0.46f, 0.56f, top, 0.06f, 0f, -0.1f);
                    k.Use(Slot.Glow).Box(x + 1.55f, 3.4f, 0.43f, 0.11f, 4.4f, 0.08f, 0.01f);
                }
                k.Use(Slot.Orange).Tube(0.09f, 10, new Vector3(-12f, 6.5f, 0.25f), new Vector3(-4f, 6.45f, 0.25f), new Vector3(4f, 6.5f, 0.25f), new Vector3(12f, 6.45f, 0.25f));
                k.Use(Slot.Steel).Tube(0.13f, 10, new Vector3(-12f, 6.85f, 0.2f), new Vector3(0f, 6.85f, 0.2f), new Vector3(12f, 6.85f, 0.2f));
                k.Pop();
            }
        }

        private static void BuildCeiling(MeshKit k)
        {
            k.Use(Slot.Rubber).Box(0f, Ceiling + 0.75f, -1f, HalfWidth * 2f + 1f, 0.2f, 26f, 0f);
            for (int i = 0; i < 8; i++)
            {
                float z = Back + 0.9f + i * 3.1f;
                // Ферма: два пояси й розкоси.
                k.Use(Slot.SteelDark).Box(0f, Ceiling + 0.45f, z, HalfWidth * 2f, 0.24f, 0.42f, 0.03f).Box(0f, Ceiling - 0.35f, z, HalfWidth * 2f, 0.20f, 0.34f, 0.03f);
                k.Use(Slot.Steel);
                for (int j = -7; j <= 7; j++)
                {
                    k.Push(j * 1.5f, Ceiling + 0.05f, z, 0f, 0f, j % 2 == 0 ? 52f : -52f);
                    k.Box(0f, 0f, 0f, 0.11f, 1.10f, 0.11f, 0.01f);
                    k.Pop();
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Use(Slot.Steel).Box(3.9f * s, Ceiling - 0.53f, z, 3.3f, 0.16f, 0.52f, 0.04f);
                    k.Use(Slot.Hot).Box(3.9f * s, Ceiling - 0.625f, z, 3.0f, 0.05f, 0.24f, 0.01f);
                }
            }
            // Кран-балка над доріжкою.
            foreach (float s in new[] { -1f, 1f }) k.Use(Slot.Gold).Box(0.75f * s, Ceiling - 0.62f, -1f, 0.24f, 0.30f, 24f, 0.03f);
            k.Use(Slot.SteelDark).Box(0f, Ceiling - 0.95f, -7.4f, 2.1f, 0.5f, 1.2f, 0.08f);
            k.Use(Slot.Paint).Box(0f, Ceiling - 1.02f, -6.76f, 1.3f, 0.30f, 0.10f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
                k.Use(Slot.Rubber).Tube(0.045f, 8, new Vector3(0.5f * s, Ceiling - 1.1f, -7.4f), new Vector3(0.42f * s, Ceiling - 1.9f, -7.4f), new Vector3(0f, Ceiling - 2.5f, -7.4f));
            k.Use(Slot.Gold).Push(0f, Ceiling - 2.72f, -7.4f, 90f).Torus(0.20f, 0.07f, 18, 8).Pop();
        }

        /// <summary>
        /// Роборука обслуговування: нерухома основа (частина обладнання), поворотний стіл, два плеча й голівка —
        /// кожне на своїй кістці, рухає їх ServiceArm.
        /// </summary>
        private static void BuildArm(ModelBuilder model, MeshKit gear, int index, float x, float z)
        {
            gear.Push(x, 0f, z);
            gear.Use(Slot.SteelDark).Ngon(12, 0.96f, 0.84f, 0.18f, 0.05f);
            gear.Use(Slot.Steel).Cylinder(0.72f, 0.68f, 0.09f, 32, 0.02f, 0.18f);
            for (int i = 0; i < 12; i++)
            {
                gear.Push(0f, 0f, 0f, 0f, i * 30f, 0f);
                gear.Use(Slot.Steel).Bolt(0f, 0.18f, 0.77f, 0.045f, 0.03f);
                if (i % 3 == 0) gear.Push(0f, 0.09f, 0.895f, -18f).Hazard(0f, 0f, 0f, 0.38f, 0.11f, 4, 0.02f).Pop();
                gear.Pop();
            }
            gear.Pop();

            string name = "Arm" + index;
            MeshKit k = model.Bone(name + "Turn", "", x, -Deck + 0.27f, z, 0f, 0f, 0f, Tools);
            k.Use(Slot.SteelDark).Cylinder(0.56f, 0.50f, 0.22f, 32, 0.04f);
            k.Use(Slot.Glow).Cylinder(0.565f, 0.565f, 0.030f, 32, 0f, 0.05f);
            k.Use(Slot.Orange).Block(0f, 0.22f, 0f, 0.88f, 0.84f, 0.78f, 0.70f, 0.22f, 0.05f);
            foreach (float s in new[] { -1f, 1f }) // щоки плечового шарніра
            {
                k.Use(Slot.Orange).Push(0.33f * s, 0f, 0f).Side(0.13f, 0.03f, -0.34f, 0.40f, 0.34f, 0.40f, 0.30f, 0.86f, 0.15f, 1.08f, -0.15f, 1.08f, -0.30f, 0.86f).Pop();
                k.Use(Slot.White).Push(0.402f * s, 0.56f, 0f, 0f, 90f * s, 0f).Digits("0" + (index + 1), 0f, 0f, 0f, 0.13f, 0.012f).Pop();
            }
            k.Push(0f, 0.91f, 0f, 0f, 0f, 90f).Hub(0.20f, 0.94f, Slot.Steel, Slot.PaintDark, true, 8).Pop();
            k.Hose(0.045f, Slot.Rubber, new Vector3(0.30f, 0.30f, -0.36f), new Vector3(0.52f, 0.60f, -0.50f), new Vector3(0.50f, 1.0f, -0.30f));

            k = model.Bone(name + "Low", name + "Turn", 0f, 0.91f, 0f, 0f, 0f, 0f, Tools);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Use(Slot.Orange).Push(0.185f * s, 0f, 0f).Side(0.11f, 0.03f, -0.22f, -0.10f, 0.22f, -0.10f, 0.25f, 0.30f, 0.15f, 1.75f, 0.17f, 2.12f, -0.17f, 2.12f, -0.15f, 1.75f, -0.25f, 0.30f).Pop();
                k.Use(Slot.SteelDark).Push(0.245f * s, 1.02f, 0f, 0f, 90f * s, 0f).Box(0f, 0f, 0f, 0.16f, 0.90f, 0.03f, 0.010f).Use(Slot.Steel).Studs(0f, 0f, 0.012f, 0.11f, 0.80f, 0.022f).Pop();
            }
            k.Use(Slot.Steel).Cylinder(0.085f, 0.085f, 1.8f, 14, 0.01f, 0.15f);
            k.Piston(new Vector3(0f, 0.22f, 0.30f), new Vector3(0f, 1.62f, 0.27f), 0.075f);
            k.Hose(0.050f, Slot.Rubber, new Vector3(0.10f, 0.15f, -0.26f), new Vector3(0.16f, 0.95f, -0.44f), new Vector3(0.10f, 1.85f, -0.30f));
            k.Hose(0.035f, Slot.Orange, new Vector3(-0.08f, 0.15f, -0.26f), new Vector3(-0.12f, 0.95f, -0.38f), new Vector3(-0.08f, 1.85f, -0.30f));

            k = model.Bone(name + "High", name + "Low", 0f, 2.05f, 0f, 0f, 0f, 0f, Tools);
            k.Push(0f, 0f, 0f, 0f, 0f, 90f).Hub(0.22f, 0.58f, Slot.Steel, Slot.PaintDark, true, 8).Pop();
            k.Use(Slot.Orange).Side(0.24f, 0.035f, -0.17f, 0.10f, 0.19f, 0.10f, 0.17f, 0.55f, 0.10f, 1.60f, -0.10f, 1.60f, -0.22f, 0.55f);
            foreach (float s in new[] { -1f, 1f })
                k.Push(0.122f * s, 0.82f, -0.02f, 0f, 90f * s, 0f).Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.15f, 0.66f, 0.02f, 0.008f).Use(Slot.Glow).Box(0f, 0.12f, 0.012f, 0.035f, 0.28f, 0.012f, 0.003f).Use(Slot.Steel).Studs(0f, 0f, 0.010f, 0.10f, 0.58f, 0.018f).Pop();
            k.Use(Slot.SteelDark).Box(0f, 0.32f, -0.24f, 0.26f, 0.34f, 0.16f, 0.03f).Push(0f, 0.32f, -0.325f, 0f, 180f, 0f).Vent(0f, 0f, 0f, 0.18f, 0.24f, 4, 0.02f, 20f).Pop();
            k.Hose(0.032f, Slot.Rubber, new Vector3(0f, 0.55f, -0.24f), new Vector3(0f, 1.05f, -0.28f), new Vector3(0f, 1.62f, -0.14f));

            k = model.Bone(name + "Head", name + "High", 0f, 1.72f, 0f, 0f, 0f, 0f, Tools);
            k.Push(0f, 0f, 0f, 0f, 0f, 90f).Hub(0.13f, 0.34f, Slot.Steel, Slot.PaintDark, true, 6).Pop();
            k.Use(Slot.SteelDark).Cylinder(0.12f, 0.12f, 0.12f, 20, 0.02f, 0.10f);
            k.Use(Slot.Gold).Cylinder(0.128f, 0.128f, 0.035f, 20, 0.006f, 0.16f);
            k.Use(Slot.Orange).Block(0f, 0.20f, 0f, 0.22f, 0.22f, 0.15f, 0.15f, 0.14f, 0.025f);
            foreach (float s in new[] { -1f, 1f }) k.Use(Slot.Steel).Strut(new Vector3(0.09f * s, 0.20f, 0.02f), new Vector3(0.055f * s, 0.46f, 0.02f), 0.022f);
            k.Use(Slot.Steel).Push(0f, 0.34f, 0f).Pipe(0.055f, 0.030f, 0.18f, 16, 0.006f, 0.12f).Pop();
            k.Use(Slot.Hot).Cylinder(0.026f, 0.014f, 0.14f, 12, 0.003f, 0.42f);
            k.Use(Slot.Glow).Box(0f, 0.27f, 0.105f, 0.07f, 0.035f, 0.02f, 0.004f);
            model.Point(name + "Tip", name + "Head", 0f, 0.58f, 0f);
        }

        /// <summary>Оживити руку: кістки, промінь сканера й обхід робочих точок.</summary>
        private static void AddArm(GameObject hangar, int index, string folder)
        {
            string name = "Arm" + index;
            float s = index == 0 ? -1f : 1f;
            Transform tip = Find(hangar, name + "Tip");
            MeshLibrary library = MeshLibrary.Open(folder + "/HangarBeam.asset");
            Material light = Palette.Glow("Scan", FxAssets.ScanBeam(), 0.9f, 0.1f, 0.6f);
            light.SetColor("_Color", new Color(0.35f, 0.95f, 1f));
            GameObject beam = Plane(tip, "Beam", library.Store(Shaft()), light);
            library.Close();
            beam.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            beam.transform.localRotation = Quaternion.Euler(180f, 90f, 0f); // вершиною до інструмента, площиною вздовж руху
            beam.transform.localScale = new Vector3(0.115f, 1.15f / 8f, 1f);

            ServiceArm arm = Find(hangar, name + "Turn").gameObject.AddComponent<ServiceArm>();
            SetField(arm, "turn", arm.transform);
            SetField(arm, "low", Find(hangar, name + "Low"));
            SetField(arm, "high", Find(hangar, name + "High"));
            SetField(arm, "head", Find(hangar, name + "Head"));
            SetField(arm, "tip", tip);
            SetField(arm, "beam", beam.GetComponent<Renderer>());
            SetField(arm, "first", index * 2);
            float jig = -Deck + 0.98f; // верх деталі на візку
            Stops(arm,
                (new Vector3(2.75f * s, 2.55f, -1.5f), 98f, 3.4f, ServiceArm.Work.Scan),
                (new Vector3(JigX * s, jig, JigZ), 158f, 3.0f, ServiceArm.Work.Weld),
                (new Vector3(2.65f * s, 1.55f, -1.7f), 92f, 2.8f, ServiceArm.Work.Scan),
                (new Vector3((JigX + 0.18f) * s, jig, JigZ + 0.08f), 150f, 2.2f, ServiceArm.Work.Weld),
                (new Vector3(4.2f * s, 2.2f, -1.4f), 140f, 0.8f, ServiceArm.Work.Rest));
        }

        private static void Stops(ServiceArm arm, params (Vector3 point, float pitch, float hold, ServiceArm.Work work)[] stops)
        {
            var data = new SerializedObject(arm);
            SerializedProperty list = data.FindProperty("stops");
            list.arraySize = stops.Length;
            for (int i = 0; i < stops.Length; i++)
            {
                SerializedProperty stop = list.GetArrayElementAtIndex(i);
                stop.FindPropertyRelative("point").vector3Value = stops[i].point;
                stop.FindPropertyRelative("pitch").floatValue = stops[i].pitch;
                stop.FindPropertyRelative("hold").floatValue = stops[i].hold;
                stop.FindPropertyRelative("work").enumValueIndex = (int)stops[i].work;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Візок на колесах із гарматою Меха, яку зварюють роборуки.</summary>
        private static void BuildJig(MeshKit k, float x, float z, float yaw)
        {
            k.Push(x, 0f, z, 0f, yaw, 0f);
            k.Use(Slot.SteelDark).Box(0f, 0.27f, 0f, 1.34f, 0.12f, 0.74f, 0.03f);
            k.Use(Slot.Steel).Box(0f, 0.345f, 0f, 1.24f, 0.035f, 0.64f, 0.012f);
            k.Push(0f, 0.27f, 0.372f).Hazard(0f, 0f, 0f, 1.24f, 0.09f, 13, 0.016f).Pop();
            foreach (float a in new[] { -1f, 1f })
            {
                foreach (float b in new[] { -1f, 1f })
                {
                    k.Push(0.50f * a, 0.125f, 0.30f * b, 90f).Hub(0.125f, 0.09f, Slot.Steel, Slot.Orange, false, 5).Pop();
                    k.Use(Slot.Steel).Box(0.50f * a, 0.20f, 0.30f * b, 0.07f, 0.12f, 0.13f, 0.015f);
                }
                // Ложемент: дві «вилки», на яких лежить гармата.
                k.Use(Slot.Orange).Block(0.42f * a, 0.36f, 0f, 0.12f, 0.46f, 0.10f, 0.34f, 0.16f, 0.02f);
                foreach (float b in new[] { -1f, 1f }) k.Use(Slot.Orange).Block(0.42f * a, 0.50f, 0.16f * b, 0.10f, 0.09f, 0.08f, 0.06f, 0.20f, 0.02f, 0f, 0.03f * b);
            }
            k.Push(-0.86f, 0.76f, 0f, 0f, 0f, -90f); // гармата вздовж X: Y конструктора — уздовж ствола
            k.Use(Slot.PaintDark).Cylinder(0.20f, 0.22f, 0.20f, 24, 0.03f);
            k.Use(Slot.Paint).Cylinder(0.235f, 0.235f, 0.42f, 24, 0.03f, 0.20f);
            k.Use(Slot.Gold).Cylinder(0.24f, 0.24f, 0.05f, 24, 0.01f, 0.26f);
            k.Use(Slot.SteelDark).Cylinder(0.17f, 0.16f, 0.80f, 24, 0.02f, 0.62f);
            for (int i = 0; i < 4; i++) k.Use(i % 2 == 0 ? Slot.Glow : Slot.Steel).Cylinder(0.185f, 0.185f, 0.07f, 24, 0.012f, 0.70f + i * 0.17f);
            k.Use(Slot.Steel).Push(0f, 1.42f, 0f).Pipe(0.18f, 0.12f, 0.22f, 24, 0.02f, 0.18f).Pop();
            for (int i = 0; i < 6; i++) k.Push(0f, 0f, 0f, 0f, i * 60f, 0f).Use(Slot.Steel).Box(0f, 0.41f, 0.236f, 0.07f, 0.28f, 0.025f, 0.008f).Pop();
            k.Pop();
            k.Hose(0.030f, Slot.Orange, new Vector3(-0.62f, 0.95f, -0.10f), new Vector3(-0.85f, 0.75f, -0.32f), new Vector3(-0.60f, 0.40f, -0.30f));
            k.Pop();
        }

        private static void BuildCargo(MeshKit k)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Crate(k, 4.2f * s, 0f, -8.6f, 1.25f, 12f * s, Slot.Paint);
                Crate(k, 4.0f * s, 1.25f, -8.7f, 0.95f, -9f * s, Slot.Steel);
                Crate(k, 5.7f * s, 0f, -9.0f, 1.45f, -6f * s, Slot.PaintDark);
                Crate(k, 5.5f * s, 1.45f, -9.0f, 1.0f, 17f * s, Slot.White);
                Crate(k, 8.9f * s, 0f, -1.2f, 1.3f, 20f * s, Slot.Paint);
                Crate(k, 8.7f * s, 0f, 0.5f, 1.05f, -8f * s, Slot.Steel);
                for (int i = 0; i < 4; i++) Barrel(k, (7.5f + i % 2 * 0.85f) * s, -3.4f - i / 2 * 0.85f);
            }
        }

        private static void Crate(MeshKit k, float x, float y, float z, float size, float yaw, Slot color)
        {
            k.Push(new Vector3(x, y + size * 0.5f, z), new Vector3(0f, yaw, 0f), Vector3.one * size);
            k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 0.92f, 0.92f, 0.92f, 0.05f);
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -1f, 1f })
                {
                    k.Use(Slot.Steel).Box(0.44f * a, 0f, 0.44f * b, 0.12f, 1f, 0.12f, 0.025f);
                    k.Box(0f, 0.44f * a, 0.44f * b, 1f, 0.12f, 0.12f, 0.025f).Box(0.44f * a, 0.44f * b, 0f, 0.12f, 0.12f, 1f, 0.025f);
                }
            for (int i = 0; i < 4; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 90f, 0f);
                k.Use(color).Box(0f, 0f, 0.455f, 0.66f, 0.66f, 0.06f, 0.03f);
                k.Use(i % 2 == 0 ? Slot.Glow : Slot.Gold).Box(0f, -0.20f, 0.49f, 0.36f, 0.05f, 0.02f, 0.005f);
                k.Use(Slot.Steel).Studs(0f, 0f, 0.485f, 0.56f, 0.56f, 0.024f);
                k.Use(Slot.SteelDark).Box(0f, 0.16f, 0.488f, 0.34f, 0.17f, 0.015f, 0.005f).Use(Slot.White).Digits("0" + (i + 1), 0f, 0.16f, 0.497f, 0.10f, 0.008f);
                k.Hazard(0f, -0.02f, 0.487f, 0.50f, 0.055f, 9, 0.010f);
                k.Pop();
            }
            k.Pop();
        }

        private static void Barrel(MeshKit k, float x, float z)
        {
            k.Push(x, 0f, z);
            k.Use(Slot.SteelDark).Cylinder(0.36f, 0.36f, 1.05f, 20, 0.05f);
            k.Use(Slot.Orange).Cylinder(0.375f, 0.375f, 0.22f, 20, 0.02f, 0.20f).Cylinder(0.375f, 0.375f, 0.10f, 20, 0.02f, 0.80f);
            k.Use(Slot.Glow).Cylinder(0.37f, 0.37f, 0.10f, 20, 0f, 0.54f);
            for (int i = 0; i < 3; i++) k.Use(Slot.Steel).Push(0f, 0.02f + i * 0.49f, 0f).Torus(0.365f, 0.022f, 24, 6).Pop();
            k.Use(Slot.Steel).Cylinder(0.30f, 0.28f, 0.03f, 20, 0.008f, 1.05f).Bolt(0.16f, 1.07f, 0f, 0.05f, 0.04f);
            k.Use(Slot.SteelDark).Bolt(-0.14f, 1.07f, 0.08f, 0.035f, 0.03f);
            k.Pop();
        }

        /// <summary>Техніка на зберіганні: ті самі моделі, що в бою, але приглушені.</summary>
        private static void AddStored(Transform parent)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Store(parent, "Units/Mech_Player", 7.6f * s, -9.6f, 1.15f, -24f * s);
                Store(parent, "Towers/SideTower_Player", 7.9f * s, -6.4f, 0.95f, -40f * s);
            }
        }

        private static void Store(Transform parent, string prefab, float x, float z, float scale, float yaw)
        {
            GameObject copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}.prefab"), parent, false);
            copy.name = "Stored";
            foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
            foreach (Transform part in copy.GetComponentsInChildren<Transform>(true))
                if (part != null && (part.name == "Ruin" || part.name == "Shield")) Object.DestroyImmediate(part.gameObject); // руїни й увімкнений щит тут зайві
            foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Stored;
            copy.transform.localPosition = new Vector3(x, -Deck, z);
            copy.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            copy.transform.localScale = Vector3.one * scale;
        }

        // ---------- Світлові площини: неон підлоги, екрани, промені ламп ----------

        private static void AddLightShapes(Transform parent, string folder)
        {
            MeshLibrary library = MeshLibrary.Open(folder + "/HangarExtra.asset");

            var neon = new QuadMesh();
            const float y = -Deck + 0.02f;
            foreach (float s in new[] { -1f, 1f })
            {
                neon.Line(0.08f, y, new Vector2(2.35f * s, Back + 0.6f), new Vector2(2.35f * s, -4.3f));
                neon.Line(0.08f, y, new Vector2(4.75f * s, 0f), new Vector2(6.6f * s, 0f), new Vector2(8.0f * s, 2.4f), new Vector2(8.0f * s, 9f));
                neon.Line(0.06f, y, new Vector2(3.4f * s, 3.4f), new Vector2(4.6f * s, 5.4f), new Vector2(4.6f * s, 10f));
            }
            Plane(parent, "Neon", library.Store(neon.ToMesh("Neon")), Palette.Special("Flow_Player", "Arena/Flow", m => { }));

            var screens = new QuadMesh();
            foreach (float s in new[] { -1f, 1f })
                screens.Panel(new Vector3(7.7f * s, 5.4f, Back + 0.9f), Quaternion.Euler(10f, -16f * s, 0f), 3.9f, 2.05f);
            Plane(parent, "Screens", library.Store(screens.ToMesh("Screens")), Palette.Special("Holo_Player", "Arena/Holo", m => { }));

            Mesh shaft = library.Store(Shaft());
            Material light = Palette.Glow("Shaft", FxAssets.Shaft(), 0.34f, 0f, 1.4f);
            light.SetColor("_Color", new Color(0.55f, 0.80f, 1f));
            foreach (Vector3 p in new[] { new Vector3(0f, 0f, -0.6f), new Vector3(3.9f, 0f, -5.6f), new Vector3(-3.9f, 0f, -5.6f) })
            {
                GameObject beam = Plane(parent, "Shaft", shaft, light);
                beam.transform.localPosition = new Vector3(p.x, -Deck, p.z);
                beam.transform.localScale = new Vector3(p.x == 0f ? 1.25f : 0.8f, (Ceiling - 0.3f + Deck) / 8f, 1f);
            }
            library.Close();
        }

        private static GameObject Plane(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>Промінь лампи: трапеція висотою 8, угорі вузька, внизу широка; м'які краї дає текстура.</summary>
        private static Mesh Shaft()
        {
            const int columns = 8, rows = 10;
            var vertices = new Vector3[(columns + 1) * (rows + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float up = r / (float)rows, across = c / (float)columns;
                    int v = r * (columns + 1) + c;
                    vertices[v] = new Vector3((across - 0.5f) * Mathf.Lerp(6.2f, 1.5f, up), up * 8f, 0f);
                    uv[v] = new Vector2(across, up);
                    if (r == rows || c == columns) continue;
                    int t = (r * columns + c) * 6;
                    triangles[t] = v; triangles[t + 1] = v + columns + 1; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + columns + 1; triangles[t + 5] = v + columns + 2;
                }
            var mesh = new Mesh { name = "Shaft", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return FxAssets.White(mesh);
        }
    }
}
