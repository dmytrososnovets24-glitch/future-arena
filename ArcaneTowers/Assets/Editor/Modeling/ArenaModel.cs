using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Арена. Будується одна половина (база гравця), друга — та сама модель, повернута на 180° і перефарбована
    /// в червоне. Осі конструктора: X — упоперек поля, Z — уздовж (до ворога), Y — висота; на полі гри це X, Y і −Z.
    /// Підлога: шестикутні плити, врізані дороги з неоновими краями, береги енергорічки, мости.
    /// Довкола: низькі стіни, ворота-випромінювачі, трибуни з глядачами, прожектори, голоекрани.
    /// </summary>
    public static class ArenaModel
    {
        private const float HexRadius = 1.02f;
        private const float FloorTop = -0.035f;      // плити трохи нижче за дорогу (дорога — рівно 0)
        private const float RoadHalf = 1.25f;
        private const float Bank = 1.34f;            // тут закінчується підлога й починається берег
        private const float BridgeHalf = ArenaLayout.BridgeHalfWidth;
        private const float Rail = BridgeHalf + 0.13f; // від осі мосту до поруччя
        private const float Post = Rail + 0.12f;       // і до стовпа на вході: він трохи далі, щоб Мех не зачепив його ногою
        private const float MeshHalfLength = 16f;

        private static System.Random random;
        private static float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        public static GameObject Build(string folder)
        {
            random = new System.Random(20);
            var root = new GameObject("Arena3D");

            GameObject blue = BuildHalf(folder);
            GameObject red = Object.Instantiate(blue);
            red.name = "HalfRed";
            Recolor(red);
            blue.transform.SetParent(root.transform, false);
            red.transform.SetParent(root.transform, false);
            red.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            BuildRiver(folder).transform.SetParent(root.transform, false);
            root.transform.rotation = Field.Facing(Vector2.up);
            return root;
        }

        // ================= Половина =================

        private static readonly Color StandTint = new Color(0.60f, 0.64f, 0.78f), CrowdTint = new Color(0.78f, 0.80f, 0.92f);

        private static Material Stand(Team team) => Palette.Dimmed(team, "Stand", StandTint);
        private static Material Crowd(Team team) => Palette.Dimmed(team, "Crowd", CrowdTint, 0.30f);
        private static Material Field3D(Team team) => Palette.Dimmed(team, "Field", new Color(0.62f, 0.66f, 0.80f), 0f, 0f);

        private static Material Seams(Team team) => Palette.Special("Seams_" + team, "Arena/Seams", m =>
        {
            m.SetColor("_Color", team == Team.Player ? new Color(0.08f, 0.58f, 1f) : new Color(1.1f, 0.20f, 0.12f));
            m.SetFloat("_Base", 0.42f);
            m.SetFloat("_Wave", 4.5f);
        });

        private static Material Flow(Team team) => Palette.Special("Flow_" + team, "Arena/Flow", m =>
        {
            m.SetColor("_Color", team == Team.Player ? new Color(0.10f, 0.72f, 1.25f) : new Color(1.35f, 0.22f, 0.12f));
            m.SetFloat("_Base", 0.95f);
            m.SetFloat("_Pulse", 5.5f);
            m.SetFloat("_Spacing", 5.5f);
        });

        private static Material Holo(Team team) => Palette.Special("Holo_" + team, "Arena/Holo", m =>
        {
            m.SetColor("_Color", team == Team.Player ? new Color(0.28f, 0.95f, 1.6f) : new Color(1.7f, 0.38f, 0.28f));
            m.SetFloat("_Aspect", 1.9f);
        });

        private static Material Led(Team team) => Palette.Special("Led_" + team, "Arena/Led", m =>
        {
            m.SetTexture("_Text", FxAssets.LedText());
            m.SetColor("_Color", team == Team.Player ? new Color(0.16f, 0.72f, 1.2f) : new Color(1.35f, 0.34f, 0.16f));
        });

        private static void Recolor(GameObject half)
        {
            var map = new Dictionary<Material, Material>
            {
                { Palette.BlueMaterial, Palette.RedMaterial }, { Stand(Team.Player), Stand(Team.Enemy) },
                { Crowd(Team.Player), Crowd(Team.Enemy) }, { Field3D(Team.Player), Field3D(Team.Enemy) },
                { Flow(Team.Player), Flow(Team.Enemy) }, { Holo(Team.Player), Holo(Team.Enemy) },
                { Seams(Team.Player), Seams(Team.Enemy) }, { Led(Team.Player), Led(Team.Enemy) }
            };
            foreach (Renderer r in half.GetComponentsInChildren<Renderer>())
                if (map.TryGetValue(r.sharedMaterial, out Material other)) r.sharedMaterial = other;
        }

        private static GameObject BuildHalf(string folder)
        {
            var model = new ModelBuilder("HalfBlue");
            BuildFloor(model.Bone("Floor", "", 0f, 0f, 0f, 0f, 0f, 0f, Field3D(Team.Player)));
            BuildRoads(model.Bone("Roads", "", 0f, 0f, 0f, 0f, 0f, 0f, Field3D(Team.Player)));
            BuildBanks(model.Bone("Banks", "", 0f, 0f, 0f));
            MeshKit walls = model.Bone("Walls", "", 0f, 0f, 0f);
            MeshKit stands = model.Bone("Stands", "", 0f, 0f, 0f, 0f, 0f, 0f, Stand(Team.Player));
            var crowd = new MeshKit();
            var led = new QuadMesh();

            // Стіна й трибуна з трьох боків. Усередині: X — уздовж стіни, Z — до поля.
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (MeshKit k in new[] { walls, stands, crowd }) k.Push(9f * s, 0f, 0f, 0f, -90f * s, 0f);
                // Після повороту вісь X стіни йде вздовж поля: для лівої стіни до +Z — це −X, для правої — навпаки.
                float along = s < 0f ? -1f : 1f;
                for (int i = 0; i < 7; i++) WallModule(walls, along * (-2.95f - i * 2f), 2f, i);
                BuildStand(stands, crowd, along * -9.4f, 12.6f, 5);
                Ribbon(led, new Vector3(9f * s, 0f, 0f), Quaternion.Euler(0f, -90f * s, 0f), along * -9.4f, 12.6f);
                foreach (MeshKit k in new[] { walls, stands, crowd }) k.Pop();
            }
            foreach (MeshKit k in new[] { walls, stands, crowd }) k.Push(0f, 0f, -MeshHalfLength);
            for (int i = 0; i < 9; i++) WallModule(walls, -8f + i * 2f, 2f, i + 1);
            BuildStand(stands, crowd, 0f, 18.5f, 6);
            Ribbon(led, new Vector3(0f, 0f, -MeshHalfLength), Quaternion.identity, 0f, 18.5f);
            foreach (MeshKit k in new[] { walls, stands, crowd }) k.Pop();

            BuildCorners(walls);
            BuildMasts(model.Bone("Masts", "", 0f, 0f, 0f, 0f, 0f, 0f, Stand(Team.Player)));
            BuildOutside(model.Bone("Outside", "", 0f, 0f, 0f, 0f, 0f, 0f, Stand(Team.Player)));

            GameObject half = model.Finish(folder + "/ArenaHalf.asset", Palette.BlueMaterial, 1.1f, false, 0.95f);

            MeshLibrary extra = MeshLibrary.Open(folder + "/ArenaExtra.asset");
            Add(half, "Crowd", extra.Store(crowd.ToMesh("Crowd")), Crowd(Team.Player), false);
            Add(half, "Neon", extra.Store(BuildNeon()), Flow(Team.Player), false);
            Add(half, "Seams", extra.Store(BuildSeams()), Seams(Team.Player), false);
            Add(half, "Screens", extra.Store(BuildScreens()), Holo(Team.Player), false);
            Add(half, "Led", extra.Store(led.ToMesh("Led")), Led(Team.Player), false);
            extra.Close();
            foreach (MeshRenderer r in half.GetComponentsInChildren<MeshRenderer>())
                if (r.name == "Floor" || r.name == "Roads" || r.name == "Outside") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return half;
        }

        private static GameObject Add(GameObject parent, string name, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ---------- Підлога ----------

        private static void BuildFloor(MeshKit k)
        {
            // Темна основа: її видно в щілинах між плитами.
            k.Use(Slot.Rubber).Box(0f, -0.21f, (-Bank - 16.6f) * 0.5f, 19.2f, 0.18f, 16.6f - Bank, 0f);

            float stepZ = HexRadius * Mathf.Sqrt(3f);
            for (int q = -8; q <= 8; q++)
                for (int r = -11; r <= 1; r++)
                {
                    var center = new Vector2(q * HexRadius * 1.5f, (r + (Mathf.Abs(q) % 2) * 0.5f) * stepZ);
                    List<Vector2> shape = Clip(Hexagon(center, HexRadius - 0.022f));
                    if (shape.Count < 3 || Area(shape) < 0.08f) continue;
                    bool whole = shape.Count == 6 && Area(shape) > 2.4f;
                    float tone = (float)random.NextDouble();
                    k.Use(tone < 0.58f ? Slot.FloorA : tone < 0.94f ? Slot.FloorB : Slot.FloorC);
                    k.Slab(shape.ToArray(), -0.20f, 0.20f + FloorTop, 0.020f);
                    if (!whole || UnderRoad(center, 1.9f)) continue;

                    k.Push(center.x, FloorTop, center.y);
                    PlateDetail(k, random.NextDouble(), tone);
                    k.Pop();
                }

            // Емблема команди посеред половини: шестикутник і шеврони в бік ворога.
            k.Push(0f, FloorTop + 0.002f, -6.2f);
            k.Use(Slot.PaintDark);
            HexOutline(k, 2.35f, 0.15f);
            HexOutline(k, 2.02f, 0.05f);
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    // Половина шеврона: паралелограм від середини до крила.
                    float z = -1.02f + i * 0.74f;
                    var wing = new[] { new Vector2(0.015f, z + 0.30f), new Vector2(0.015f, z + 0.60f), new Vector2(0.94f, z + 0.02f), new Vector2(0.94f, z - 0.28f) };
                    if (s < 0f) { System.Array.Reverse(wing); for (int p = 0; p < 4; p++) wing[p].x = -wing[p].x; }
                    k.Slab(wing, -0.002f, 0.012f, 0.004f);
                }
            k.Pop();
        }

        /// <summary>
        /// Деталі шестикутної плити (нуль — центр верху плити): люк, решітка, накладка з болтами, ромби, маячки.
        /// pick 0..1 вибирає вид; після 0.56 плита лишається гладкою.
        /// </summary>
        public static void PlateDetail(MeshKit k, double pick, float tone)
        {
            if (pick < 0.13) // врізаний люк
            {
                k.Use(Slot.FloorB).Ngon(6, 0.62f, 0.60f, 0.022f, 0.012f, 30f);
                for (int i = 0; i < 6; i++)
                    k.Use(Slot.SteelDark).Bolt(Mathf.Sin(i * 60f * Mathf.Deg2Rad) * 0.48f, 0.020f, Mathf.Cos(i * 60f * Mathf.Deg2Rad) * 0.48f, 0.035f, 0.012f);
            }
            else if (pick < 0.18) // решітка вентиляції
            {
                k.Use(Slot.SteelDark).Box(0f, 0.006f, 0f, 1.02f, 0.020f, 0.66f, 0.01f);
                k.Use(Slot.Rubber).Box(0f, 0.012f, 0f, 0.90f, 0.014f, 0.54f, 0f);
                k.Use(Slot.Steel);
                for (int i = 0; i < 9; i++) k.Box(-0.40f + i * 0.10f, 0.020f, 0f, 0.035f, 0.014f, 0.54f, 0.004f);
                foreach (float x in new[] { -0.47f, 0.47f })
                    foreach (float z in new[] { -0.29f, 0.29f }) k.Use(Slot.Steel).Bolt(x, 0.014f, z, 0.022f, 0.010f);
            }
            else if (pick < 0.34) // накладна плита з болтами
            {
                k.Use(tone < 0.5f ? Slot.FloorB : Slot.FloorA).Ngon(6, 0.80f, 0.79f, 0.016f, 0.008f, 30f);
                for (int i = 0; i < 6; i++) k.Use(Slot.SteelDark).Push(0f, 0f, 0f, 0f, 30f + i * 60f, 0f).Bolt(0f, 0.014f, 0.69f, 0.026f, 0.010f).Pop();
            }
            else if (pick < 0.46) // плита з трьох ромбів
            {
                const float side = 0.86f;
                for (int i = 0; i < 3; i++)
                {
                    k.Push(0f, 0f, 0f, 0f, 30f + i * 120f, 0f);
                    k.Use(i == 0 ? Slot.FloorC : i == 1 ? Slot.FloorA : Slot.FloorB).Slab(new[]
                    {
                        new Vector2(0f, 0.03f), new Vector2(side * 0.866f - 0.026f, side * 0.5f + 0.015f), new Vector2(0f, side), new Vector2(-side * 0.866f + 0.026f, side * 0.5f + 0.015f)
                    }, 0f, 0.014f, 0.006f);
                    k.Pop();
                }
                k.Use(Slot.SteelDark).Bolt(0f, 0.004f, 0f, 0.05f, 0.016f);
            }
            else if (pick < 0.56) // маячки на кутах плити
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Push(0f, 0f, 0f, 0f, 30f + i * 120f, 0f).Push(0f, 0f, 0.74f);
                    k.Use(Slot.SteelDark).Ngon(6, 0.085f, 0.075f, 0.016f, 0.006f);
                    k.Use(Slot.Glow).Ngon(6, 0.045f, 0.040f, 0.024f, 0.004f);
                    k.Pop().Pop();
                }
            }
        }

        private static void HexOutline(MeshKit k, float radius, float width)
        {
            float apothem = radius * Mathf.Cos(30f * Mathf.Deg2Rad);
            for (int i = 0; i < 6; i++)
            {
                k.Push(0f, 0f, 0f, 0f, i * 60f + 30f, 0f);
                k.Box(0f, 0.004f, apothem, radius - 0.02f, 0.012f, width, 0.004f);
                k.Pop();
            }
        }

        private static bool UnderRoad(Vector2 p, float half) =>
            (Mathf.Abs(Mathf.Abs(p.x) - ArenaLayout.LaneX) < half && p.y > -14.4f) || (p.y < -11.4f && p.y > -14.6f) || new Vector2(p.x, p.y + 6.2f).magnitude < 3f;

        private static Vector2[] Hexagon(Vector2 center, float radius)
        {
            var points = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                points[i] = center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
            }
            return points;
        }

        /// <summary>Обрізати плиту по краях половини поля.</summary>
        private static List<Vector2> Clip(Vector2[] shape)
        {
            var result = new List<Vector2>(shape);
            foreach (Vector3 plane in new[] { new Vector3(1f, 0f, 9.4f), new Vector3(-1f, 0f, 9.4f), new Vector3(0f, 1f, -Bank), new Vector3(0f, -1f, 16.4f) })
            {
                var next = new List<Vector2>();
                for (int i = 0; i < result.Count; i++)
                {
                    Vector2 a = result[i], b = result[(i + 1) % result.Count];
                    float da = plane.x * a.x + plane.y * a.y - plane.z, db = plane.x * b.x + plane.y * b.y - plane.z;
                    if (da <= 0f) next.Add(a);
                    if (da * db < 0f) next.Add(Vector2.Lerp(a, b, da / (da - db)));
                }
                result = next;
            }
            // Прибрати точки, що злиплися.
            for (int i = result.Count - 1; i >= 0 && result.Count > 2; i--)
                if ((result[i] - result[(i + 1) % result.Count]).magnitude < 0.05f) result.RemoveAt(i);
            return result;
        }

        private static float Area(List<Vector2> p)
        {
            float sum = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                sum += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(sum) * 0.5f;
        }

        private static void BuildRoads(MeshKit k)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float x = ArenaLayout.LaneX * s;
                // Дорога від мосту до башти: широкі плити з вузькими боковими.
                for (int i = 0; i < 6; i++)
                {
                    float z = -Bank - 0.575f - i * 1.15f;
                    k.Use(i % 2 == 0 ? Slot.FloorC : Slot.FloorA).Box(x, -0.05f, z, 1.72f, 0.10f, 1.12f, 0.018f);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        k.Use(i % 2 == 0 ? Slot.FloorB : Slot.FloorC).Box(x + 1.055f * e, -0.05f, z, 0.36f, 0.10f, 1.12f, 0.018f);
                        foreach (float b in new[] { -0.46f, 0.46f }) k.Use(Slot.SteelDark).Bolt(x + 0.76f * e, 0f, z + b, 0.028f, 0.010f);
                        k.Use(Slot.Rubber).Box(x + 1.055f * e, 0.003f, z, 0.10f, 0.012f, 0.62f, 0.004f);
                        if (i % 2 == 1) // стрілка напрямку: дві половини шеврона
                            k.Use(Slot.PaintDark).Push(x + 0.17f * e, 0.002f, z, 0f, 34f * e, 0f).Box(0f, 0f, 0f, 0.42f, 0.010f, 0.13f, 0.003f).Pop();
                    }
                }
                // Від башти до фортеці — силовий жолоб під прямим кутом.
                k.Use(Slot.FloorC).Box(x, -0.05f, -11.95f, 1.25f, 0.10f, 2.1f, 0.018f);
                k.Use(Slot.FloorB).Box(x * 0.73f, -0.05f, -13f, 2.55f + 1.25f, 0.10f, 1.25f, 0.018f);
                k.Use(Slot.SteelDark);
                for (int i = 0; i < 4; i++) k.Box(x - s * (0.95f + i * 0.62f), 0.004f, -13f, 0.08f, 0.02f, 0.78f, 0.006f);
                // Кабель до фортеці під скобами.
                k.Hose(0.045f, Slot.Rubber, new Vector3(x + 0.30f * s, 0.03f, -11.0f), new Vector3(x + 0.30f * s, 0.03f, -12.4f), new Vector3(x + 0.10f * s, 0.03f, -13.24f), new Vector3(x - 0.90f * s, 0.03f, -13.30f), new Vector3(x - 2.9f * s, 0.03f, -13.30f));
            }
        }

        /// <summary>Берег річки з вогнями й половина мосту.</summary>
        private static void BuildBanks(MeshKit k)
        {
            // Борт жолоба: світла кромка, темна стінка, труба.
            k.Use(Slot.SteelDark).Box(0f, -0.55f, -1.17f, 19.4f, 0.80f, 0.34f, 0.02f);
            k.Use(Slot.Rubber).Push(0f, -0.42f, -0.98f, 0f, 0f, 90f).Cylinder(0.07f, 0.07f, 19f, 10, 0f, -9.5f).Pop();
            // Кромка берега: між мостами й від мостів до стін.
            const float gap = Post + 0.24f; // від осі мосту до краю стовпа
            Curb(k, -ArenaLayout.LaneX + gap, ArenaLayout.LaneX - gap, 4);
            Curb(k, -9.7f, -ArenaLayout.LaneX - gap, 2);
            Curb(k, ArenaLayout.LaneX + gap, 9.7f, 2);

            foreach (float s in new[] { -1f, 1f })
            {
                float x = ArenaLayout.LaneX * s;
                // Настил мосту: дошки з насічкою.
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.225f - i * 0.45f;
                    k.Use(i == 1 ? Slot.Steel : Slot.SteelDark).Box(x, -0.09f, z, 2f * BridgeHalf - 0.04f, 0.18f, 0.43f, 0.025f);
                    k.Use(i == 1 ? Slot.SteelDark : Slot.Steel);
                    for (int j = -3; j <= 3; j++) k.Box(x + j * (BridgeHalf - 0.36f) / 3f, 0.004f, z, 0.26f, 0.014f, 0.09f, 0.004f);
                }
                k.Use(Slot.Rubber).Box(x, -0.30f, -0.7f, 2f * BridgeHalf - 0.4f, 0.26f, 1.5f, 0.03f);
                k.Push(x, 0.003f, -1.255f, -90f, 0f, 0f).Hazard(0f, 0f, 0f, 2f * BridgeHalf - 0.12f, 0.13f, 25, 0.010f).Pop();
                foreach (float e in new[] { -1f, 1f })
                {
                    float rail = x + Rail * e, post = x + Post * e;
                    k.Use(Slot.SteelDark).Block(rail, -0.20f, -0.72f, 0.26f, 1.46f, 0.18f, 1.44f, 0.46f, 0.03f);
                    k.Use(Slot.Paint).Block(rail, 0.255f, -0.72f, 0.20f, 1.30f, 0.14f, 1.26f, 0.07f, 0.02f);
                    k.Use(Slot.Glow).Box(rail - 0.112f * e, 0.10f, -0.72f, 0.03f, 0.05f, 1.10f, 0.006f);
                    // Стовп на вході.
                    k.Use(Slot.SteelDark).Block(post, -0.1f, -1.56f, 0.44f, 0.44f, 0.34f, 0.34f, 0.62f, 0.05f);
                    k.Use(Slot.Paint).Block(post, 0.50f, -1.56f, 0.40f, 0.40f, 0.30f, 0.30f, 0.12f, 0.03f);
                    k.Use(Slot.Glow).Block(post, 0.61f, -1.56f, 0.20f, 0.20f, 0.12f, 0.12f, 0.12f, 0.02f);
                    k.Use(Slot.Gold).Box(post, 0.24f, -1.345f, 0.18f, 0.16f, 0.03f, 0.01f);
                    foreach (float bz in new[] { -1.70f, -1.42f }) k.Use(Slot.Steel).Bolt(post + 0.13f, 0.615f, bz, 0.020f, 0.014f).Bolt(post - 0.13f, 0.615f, bz, 0.020f, 0.014f);
                    for (int b = 0; b < 4; b++) k.Use(Slot.Steel).Push(rail - 0.118f * e, 0.02f, -0.24f - b * 0.32f, 0f, -90f * e, 0f).Stud(0f, 0f, 0f, 0.020f, 0.014f).Pop();
                    k.Use(Slot.Rubber).Push(rail + 0.13f * e, 0.02f, -0.72f, 90f).Cylinder(0.035f, 0.035f, 1.40f, 10, 0f, -0.70f).Pop();
                }
            }
        }

        /// <summary>Кромка берега від from до to з count світлих блоків.</summary>
        private static void Curb(MeshKit k, float from, float to, int count)
        {
            float length = (to - from) / count;
            for (int i = 0; i < count; i++)
            {
                float x = from + (i + 0.5f) * length;
                k.Use(Slot.Steel).Block(x, -0.16f, -1.17f, length - 0.05f, 0.38f, length - 0.09f, 0.30f, 0.20f, 0.03f);
                k.Use(i % 2 == 0 ? Slot.Gold : Slot.SteelDark).Box(x, 0.045f, -1.17f, 0.46f, 0.02f, 0.16f, 0.006f);
                k.Use(Slot.Glow).Box(x, -0.045f, -0.985f, 0.90f, 0.045f, 0.03f, 0.006f);
                foreach (float e in new[] { -1f, 1f }) k.Use(Slot.SteelDark).Bolt(x + (length * 0.5f - 0.13f) * e, 0.038f, -1.17f, 0.030f, 0.014f);
            }
        }

        // ---------- Стіни ----------

        /// <summary>Секція стіни: X — уздовж, Z — до поля, нуль — внутрішній край підлоги.</summary>
        private static void WallModule(MeshKit k, float x, float length, int kind)
        {
            k.Push(x, 0f, 0f);
            float l = length - 0.05f;
            k.Use(Slot.SteelDark).Block(0f, -0.35f, -0.44f, l, 0.96f, l, 0.66f, 1.12f, 0.05f, 0f, -0.08f);
            k.Use(Slot.Steel).Block(0f, 0.74f, -0.52f, l - 0.04f, 0.62f, l - 0.10f, 0.48f, 0.10f, 0.03f);
            // Труба вздовж підніжжя, стики секцій, болти на кришці, поручень.
            k.Use(Slot.Rubber).Push(0f, 0.045f, 0.075f, 0f, 0f, 90f).Cylinder(0.045f, 0.045f, length, 10, 0f, -length * 0.5f).Pop();
            foreach (float e in new[] { -0.62f, 0.62f }) k.Use(Slot.Steel).Box(e, 0.045f, 0.075f, 0.07f, 0.125f, 0.125f, 0.012f);
            k.Use(Slot.Steel).Block(length * 0.5f, -0.30f, -0.40f, 0.12f, 0.98f, 0.09f, 0.70f, 1.10f, 0.02f, 0f, -0.08f);
            foreach (float e in new[] { -0.80f, 0.80f }) k.Use(Slot.SteelDark).Bolt(e, 0.838f, -0.36f, 0.026f, 0.014f).Bolt(e, 0.838f, -0.68f, 0.026f, 0.014f);
            k.Use(Slot.SteelDark).Box(0f, 0.848f, -0.30f, l - 0.55f, 0.016f, 0.035f, 0.004f);
            const float slope = -11.5f;
            switch (kind % 4)
            {
                case 0: // пілон із ліхтарем
                    k.Use(Slot.Paint).Block(0f, -0.10f, -0.34f, 0.86f, 0.98f, 0.62f, 0.66f, 1.14f, 0.08f, 0f, -0.10f);
                    k.Use(Slot.White).Block(0f, 1.02f, -0.44f, 0.50f, 0.52f, 0.40f, 0.40f, 0.08f, 0.025f);
                    k.Push(0f, 0.42f, 0.055f, slope);
                    k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.40f, 0.56f, 0.05f, 0.015f);
                    k.Use(Slot.Glow).Vent(0f, 0f, 0.022f, 0.30f, 0.48f, 5, 0.025f, 0f);
                    k.Use(Slot.Steel).Studs(0f, 0f, 0.022f, 0.36f, 0.52f, 0.016f);
                    k.Pop();
                    foreach (float e in new[] { -1f, 1f })
                    {
                        k.Push(0.355f * e, 0.42f, 0.02f, slope).Use(Slot.PaintDark).Box(0f, 0f, 0f, 0.10f, 0.62f, 0.05f, 0.014f).Use(Slot.Orange).Box(0f, 0.22f, 0.026f, 0.045f, 0.07f, 0.014f, 0.004f).Pop();
                        k.Use(Slot.Steel).Bolt(0.17f * e, 1.098f, -0.30f, 0.026f, 0.014f).Bolt(0.17f * e, 1.098f, -0.58f, 0.026f, 0.014f);
                    }
                    k.Push(0f, 1.10f, -0.44f); // сигнальний маячок
                    k.Use(Slot.SteelDark).Cylinder(0.10f, 0.085f, 0.04f, 16, 0.01f);
                    k.Use(Slot.Glow).Push(0f, 0.04f, 0f).Ball(0.062f, 14, 6, 0f, 90f).Pop();
                    k.Pop();
                    break;
                case 2: // решітка
                    k.Push(0f, 0.28f, -0.045f, slope);
                    k.Use(Slot.Steel).Box(0f, 0f, 0f, 1.30f, 0.50f, 0.06f, 0.02f);
                    k.Use(Slot.Rubber).Box(0f, 0f, 0.012f, 1.16f, 0.42f, 0.045f, 0.008f);
                    k.Use(Slot.SteelDark).Vent(0f, 0f, 0.040f, 1.14f, 0.40f, 6, 0.035f, 30f);
                    k.Use(Slot.Steel).Studs(0f, 0f, 0.030f, 1.24f, 0.45f, 0.018f);
                    k.Pop();
                    k.Push(0f, 0.62f, -0.115f, slope).Hazard(0f, 0f, 0f, 1.30f, 0.07f, 13, 0.012f).Pop();
                    k.Use(Slot.Gold).Box(0f, 0.855f, -0.52f, 0.60f, 0.03f, 0.20f, 0.01f);
                    break;
                default: // суцільна світлова смуга
                    k.Push(0f, 0.36f, -0.055f, slope);
                    k.Use(Slot.PaintDark).Box(0f, 0f, 0f, 1.56f, 0.34f, 0.06f, 0.025f);
                    k.Use(Slot.Rubber).Box(0f, 0f, 0.020f, 1.40f, 0.13f, 0.04f, 0.008f);
                    k.Use(Slot.Glow).Box(0f, 0f, 0.030f, 1.30f, 0.075f, 0.03f, 0.01f);
                    k.Use(Slot.Steel).Studs(0f, 0f, 0.030f, 1.48f, 0.26f, 0.016f);
                    k.Pop();
                    // Під смугою — ніша з механізмами або номер секції.
                    k.Push(0f, 0.115f, -0.005f, slope);
                    if (kind % 4 == 1) k.Greeble(0f, 0f, 0f, 1.30f, 0.13f, 200 + kind, 0.075f, 0.045f);
                    else
                    {
                        k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 1.10f, 0.13f, 0.03f, 0.010f);
                        k.Use(Slot.Orange).Box(-0.42f, 0f, 0.016f, 0.10f, 0.05f, 0.012f, 0.004f).Box(0.42f, 0f, 0.016f, 0.10f, 0.05f, 0.012f, 0.004f);
                    }
                    k.Pop();
                    k.Push(0f, 0.645f, -0.118f, slope).Use(Slot.White).Digits("0" + (kind % 10), 0.60f, 0f, 0f, 0.15f, 0.010f).Use(Slot.Paint).Box(-0.10f, 0f, 0f, 0.90f, 0.045f, 0.010f, 0.003f).Pop();
                    break;
            }
            k.Pop();
        }

        private static void BuildCorners(MeshKit k)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                // Кутова вежа й скіс усередині кута.
                k.Push(9.55f * s, -0.3f, -16.55f, 0f, 45f * s, 0f);
                k.Use(Slot.SteelDark).Ngon(8, 1.05f, 0.86f, 1.75f, 0.08f, 22.5f);
                k.Use(Slot.Paint).Ngon(8, 0.95f, 0.78f, 0.22f, 0.06f, 22.5f, 1.70f);
                k.Use(Slot.Glow).Ngon(8, 0.90f, 0.90f, 0.06f, 0f, 22.5f, 1.63f);
                k.Use(Slot.White).Ngon(8, 0.60f, 0.52f, 0.10f, 0.03f, 22.5f, 1.90f);
                for (int i = 0; i < 8; i++)
                {
                    k.Push(0f, 0f, 0f, 0f, i * 45f + 22.5f, 0f);
                    k.Use(Slot.Steel).Block(0f, 0.05f, 1.00f, 0.16f, 0.12f, 0.12f, 0.10f, 1.55f, 0.02f, 0f, -0.16f);
                    k.Use(Slot.Gold).Block(0f, 1.90f, 0.70f, 0.13f, 0.13f, 0.08f, 0.09f, 0.09f, 0.018f);
                    k.Pop();
                    k.Push(0f, 0.95f, 0f, 0f, i * 45f, 0f).Push(0f, 0f, 0.875f, -6f);
                    k.Use(Slot.Rubber).Box(0f, 0f, 0f, 0.34f, 0.62f, 0.04f, 0.012f);
                    k.Use(i % 2 == 0 ? Slot.Glow : Slot.PaintDark).Box(0f, 0f, 0.012f, 0.24f, 0.50f, 0.04f, 0.010f);
                    k.Use(Slot.SteelDark).Vent(0f, 0f, 0.036f, 0.28f, 0.54f, 5, 0.03f, 24f);
                    k.Pop().Pop();
                }
                // Прожекторна голівка на кутовій вежі.
                k.Push(0f, 2.0f, 0f);
                k.Use(Slot.SteelDark).Cylinder(0.24f, 0.20f, 0.08f, 20, 0.016f);
                k.Use(Slot.Glow).Cylinder(0.16f, 0.16f, 0.05f, 20, 0f, 0.075f);
                k.Use(Slot.Steel).Cylinder(0.21f, 0.17f, 0.05f, 20, 0.012f, 0.125f);
                k.Pop().Pop();
                // Кінець стіни біля річки.
                k.Use(Slot.SteelDark).Block(9.44f * s, -0.35f, -1.62f, 0.98f, 0.70f, 0.72f, 0.60f, 1.30f, 0.06f, 0.06f * s);
                k.Use(Slot.Paint).Block(9.46f * s, 0.93f, -1.62f, 0.78f, 0.62f, 0.62f, 0.48f, 0.12f, 0.04f);
                k.Use(Slot.Gold).Box(8.94f * s, 0.40f, -1.62f, 0.05f, 0.34f, 0.22f, 0.015f);
            }
        }

        // ---------- Трибуни ----------

        private static void BuildStand(MeshKit k, MeshKit crowd, float x, float length, int tiers)
        {
            k.Push(x, 0f, 0f);
            crowd.Push(x, 0f, 0f);
            // Прохід за стіною, парапет із табло, поручень на стійках.
            k.Use(Slot.SteelDark).Box(0f, -0.65f, -1.55f, length, 0.5f, 1.3f, 0.02f);
            k.Use(Slot.Steel).Block(0f, -0.5f, -2.25f, length, 0.34f, length - 0.1f, 0.24f, 1.30f, 0.04f);
            k.Use(Slot.Glow).Box(0f, 0.55f, -2.075f, length - 0.8f, 0.05f, 0.04f, 0.01f);
            k.Use(Slot.Rubber).Box(0f, 0.18f, -2.085f, length - 0.7f, 0.50f, 0.05f, 0.012f); // рама табло
            k.Use(Slot.Steel).Push(0f, 1.02f, -2.27f, 0f, 0f, 90f).Cylinder(0.028f, 0.028f, length - 0.4f, 10, 0f, -length * 0.5f + 0.2f).Pop();
            for (float p = -length * 0.5f + 0.5f; p < length * 0.5f; p += 1.45f)
            {
                k.Use(Slot.SteelDark).Box(p, 0.90f, -2.27f, 0.045f, 0.24f, 0.045f, 0.008f);
                k.Use(Slot.Steel).Box(p + 0.72f, 0.18f, -2.05f, 0.10f, 0.56f, 0.06f, 0.014f);
            }

            for (int t = 0; t < tiers; t++)
            {
                float z = -2.95f - t * 1.0f, top = 0.25f + t * 0.58f;
                k.Use(t % 2 == 0 ? Slot.FloorB : Slot.FloorA).Box(0f, top - 1.2f, z, length, 2.4f, 1.02f, 0.03f);
                k.Use(Slot.PaintDark).Box(0f, top + 0.02f, z + 0.47f, length, 0.05f, 0.07f, 0.01f);
                for (float p = -length * 0.5f + 0.35f; p < length * 0.5f - 0.2f; p += 0.47f)
                {
                    float gap = Mathf.Repeat(p + 20f, 6.3f) - 3.1f;
                    if (Mathf.Abs(gap) < 0.42f) continue; // сходи між секціями
                    // Крісло: сидіння й спинка кольору команди.
                    k.Use(Slot.SteelDark).Box(p, top + 0.10f, z - 0.24f, 0.06f, 0.20f, 0.10f, 0f);
                    k.Use(t % 2 == 0 ? Slot.PaintDark : Slot.Paint).Box(p, top + 0.21f, z - 0.20f, 0.36f, 0.045f, 0.28f, 0f);
                    k.Push(p, top + 0.36f, z - 0.36f, -10f).Box(0f, 0f, 0f, 0.36f, 0.30f, 0.045f, 0f).Pop();
                    if (random.NextDouble() < 0.09) continue;
                    Person(crowd, p + R(-0.05f, 0.05f), top, z + R(-0.02f, 0.14f));
                }
                for (float p = -length * 0.5f; p < length * 0.5f; p += 0.05f) // сходи: дві приступки зі світлою кромкою
                {
                    if (Mathf.Abs(Mathf.Repeat(p + 20f, 6.3f) - 3.1f) > 0.026f) continue;
                    k.Use(Slot.Steel).Box(p, top + 0.10f, z + 0.32f, 0.62f, 0.20f, 0.34f, 0.012f).Box(p, top + 0.29f, z - 0.02f, 0.62f, 0.58f, 0.36f, 0.012f);
                    k.Use(Slot.Glow).Box(p, top + 0.205f, z + 0.475f, 0.52f, 0.022f, 0.03f, 0.004f).Box(p, top + 0.585f, z + 0.145f, 0.52f, 0.022f, 0.03f, 0.004f);
                    foreach (float e in new[] { -0.36f, 0.36f })
                    {
                        k.Use(Slot.Steel).Strut(new Vector3(p + e, top + 0.55f, z + 0.47f), new Vector3(p + e, top + 1.13f, z - 0.53f), 0.050f);
                        k.Use(Slot.SteelDark).Box(p + e, top + 0.30f, z + 0.40f, 0.045f, 0.60f, 0.045f, 0f);
                    }
                    p += 1f;
                }
            }
            // Задня стіна з колонами світла, карнизом і вентиляцією.
            float back = -2.95f - tiers * 1.0f, height = 0.25f + tiers * 0.58f + 1.7f;
            k.Use(Slot.SteelDark).Block(0f, -1.5f, back - 0.1f, length + 0.6f, 0.9f, length + 0.4f, 0.6f, height + 1.5f, 0.06f);
            k.Use(Slot.Steel).Box(0f, height + 0.04f, back - 0.1f, length + 0.5f, 0.16f, 0.8f, 0.04f);
            k.Use(Slot.PaintDark).Box(0f, height - 0.16f, back + 0.30f, length + 0.2f, 0.14f, 0.10f, 0.02f);
            int column = 0;
            for (float p = -length * 0.5f + 1.2f; p < length * 0.5f; p += 2.6f, column++)
            {
                k.Use(Slot.Steel).Box(p, height - 1.0f, back + 0.32f, 0.36f, 1.9f, 0.14f, 0.03f);
                k.Use(Slot.Glow).Box(p, height - 1.0f, back + 0.40f, 0.09f, 1.5f, 0.05f, 0.01f);
                if (p + 1.3f > length * 0.5f) continue;
                k.Use(Slot.PaintDark).Box(p + 1.3f, height - 0.85f, back + 0.28f, 1.70f, 0.90f, 0.08f, 0.03f);
                if (column % 2 == 0) k.Use(Slot.Steel).Vent(p + 1.3f, height - 0.85f, back + 0.34f, 1.40f, 0.62f, 6, 0.04f, 26f);
                else
                {
                    // Герб арени: шестикутник із шевроном.
                    k.Push(p + 1.3f, height - 0.85f, back + 0.33f, 90f).Use(Slot.Paint).Ngon(6, 0.34f, 0.32f, 0.03f, 0.01f, 30f).Use(Slot.White).Ngon(6, 0.24f, 0.23f, 0.04f, 0.006f, 30f).Pop();
                    foreach (float e in new[] { -1f, 1f }) k.Use(Slot.PaintDark).Push(p + 1.3f + 0.065f * e, height - 0.85f, back + 0.375f, 0f, 0f, 36f * e).Box(0f, 0f, 0f, 0.17f, 0.06f, 0.02f, 0.004f).Pop();
                }
            }
            k.Pop();
            crowd.Pop();
        }

        /// <summary>Табло на парапеті: площина лицем до поля; uv.x — у довжинах поля, щоб діоди були квадратні.</summary>
        private static void Ribbon(QuadMesh quads, Vector3 origin, Quaternion rotation, float x, float length)
        {
            float width = length - 0.8f;
            quads.Panel(origin + rotation * new Vector3(x, 0.18f, -2.052f), rotation, width, 0.41f, width);
        }

        /// <summary>
        /// Глядач із плавних форм: ноги, куртка з блискавкою, голова із зачіскою чи шоломом. Хтось підняв руки,
        /// хтось махає світною паличкою чи прапорцем, хтось знімає на телефон.
        /// </summary>
        private static void Person(MeshKit k, float x, float y, float z)
        {
            Slot[] shirts = { Slot.Paint, Slot.Paint, Slot.PaintLight, Slot.White, Slot.PaintDark, Slot.Gold, Slot.Steel, Slot.Paint };
            Slot[] hairs = { Slot.Rubber, Slot.Rubber, Slot.SteelDark, Slot.Gold, Slot.White, Slot.PaintDark };
            int first = k.VertexCount;
            k.Push(new Vector3(x, y, z), new Vector3(0f, R(-22f, 22f), 0f), Vector3.one * R(0.94f, 1.12f));
            Slot shirt = shirts[random.Next(shirts.Length)], skin = random.NextDouble() < 0.80 ? Slot.Extra : Slot.Steel, hair = hairs[random.Next(hairs.Length)];

            foreach (float s in new[] { -1f, 1f })
            {
                k.Use(random.NextDouble() < 0.7 ? Slot.SteelDark : Slot.Rubber).Limb(new Vector3(0.056f * s, 0.02f, 0f), new Vector3(0.056f * s, 0.25f, 0f), 0.052f);
                k.Use(Slot.White).Box(0.056f * s, 0.018f, 0.025f, 0.075f, 0.036f, 0.13f, 0f);
            }
            k.Push(Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.70f));
            k.Use(shirt).Lathe(new[] { new Vector2(0.095f, 0.20f), new Vector2(0.115f, 0.24f), new Vector2(0.128f, 0.36f), new Vector2(0.140f, 0.43f), new Vector2(0.105f, 0.475f), new Vector2(0.045f, 0.495f) }, 8);
            k.Pop();
            k.Use(shirt == Slot.White ? Slot.Paint : Slot.White).Box(0f, 0.335f, 0.088f, 0.026f, 0.21f, 0.012f, 0f);
            k.Use(skin).Push(0f, 0.575f, 0.008f).Ball(0.082f, 8, 5).Pop();

            double style = random.NextDouble();
            if (style < 0.42) k.Use(hair).Push(0f, 0.590f, -0.012f, -14f).Ball(0.090f, 8, 3, 0f, 90f).Pop();       // коротка зачіска
            else if (style < 0.62) // довге волосся
            {
                k.Use(hair).Push(0f, 0.590f, -0.012f, -14f).Ball(0.092f, 8, 3, 0f, 90f).Pop();
                k.Block(0f, 0.44f, -0.062f, 0.13f, 0.045f, 0.16f, 0.055f, 0.17f, 0f);
            }
            else if (style < 0.82) // кепка
            {
                k.Use(Slot.Paint).Push(0f, 0.598f, 0f).Ball(0.088f, 8, 3, 0f, 90f).Pop();
                k.Box(0f, 0.606f, 0.095f, 0.12f, 0.014f, 0.09f, 0f);
            }
            else // шолом із візором
            {
                k.Use(shirt).Push(0f, 0.580f, -0.006f).Ball(0.098f, 8, 4, -20f, 90f).Pop();
                k.Use(Slot.Glow).Box(0f, 0.585f, 0.088f, 0.12f, 0.035f, 0.02f, 0f);
            }

            bool raised = random.NextDouble() < 0.46;
            double item = random.NextDouble();
            foreach (float s in new[] { -1f, 1f })
            {
                float lift = raised ? R(0.17f, 0.24f) : R(-0.13f, -0.02f), forward = raised ? R(-0.02f, 0.07f) : R(0.10f, 0.16f);
                Vector3 shoulder = new Vector3(0.130f * s, 0.435f, 0f);
                Vector3 elbow = shoulder + new Vector3(0.075f * s, raised ? 0.06f : -0.10f, 0.035f);
                Vector3 palm = shoulder + new Vector3((raised ? 0.065f : -0.02f) * s, lift, forward);
                k.Use(shirt).Limb(shoulder, elbow, 0.036f);
                k.Use(style > 0.5 ? shirt : skin).Limb(elbow, palm, 0.030f);
                k.Use(skin).Push(palm).Ball(0.034f, 5, 3).Pop();
                if (s < 0f) continue;
                if (item < 0.20) k.Use(Slot.Glow).Limb(palm, palm + new Vector3(0.04f, 0.24f, 0.05f), 0.018f);       // світна паличка
                else if (item < 0.30 && raised) // прапорець
                {
                    k.Use(Slot.Steel).Limb(palm + Vector3.down * 0.05f, palm + new Vector3(0.05f, 0.46f, 0f), 0.010f);
                    k.Use(Slot.Paint).Push(palm.x + 0.16f, palm.y + 0.37f, palm.z, 0f, 12f, -6f).Box(0f, 0f, 0f, 0.23f, 0.15f, 0.012f, 0f).Use(Slot.White).Box(0f, 0f, 0f, 0.23f, 0.035f, 0.016f, 0f).Pop();
                }
                else if (item > 0.88) k.Use(Slot.Rubber).Box(palm.x, palm.y + 0.03f, palm.z + 0.03f, 0.05f, 0.085f, 0.012f, 0f).Use(Slot.Hot).Box(palm.x, palm.y + 0.03f, palm.z + 0.020f, 0.038f, 0.065f, 0.010f, 0f); // телефон
            }
            k.Pop();
            k.Mark(first, R(0.02f, 1f));
        }

        // ---------- Прожектори, екрани, зовнішнє тло ----------

        private static void BuildMasts(MeshKit k)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                k.Push(11.6f * s, -1f, -18.4f, 0f, Mathf.Atan2(-11.6f * s, 14f) * Mathf.Rad2Deg, 0f);
                k.Use(Slot.SteelDark).Ngon(6, 0.8f, 0.6f, 1.6f, 0.06f);
                k.Use(Slot.Steel).Cylinder(0.16f, 0.12f, 7.4f, 12, 0.02f, 1.4f);
                foreach (float cx in new[] { -0.34f, 0.34f })
                {
                    k.Use(Slot.SteelDark).Strut(new Vector3(cx, 1.4f, 0f), new Vector3(cx * 0.62f, 8.6f, 0f), 0.09f);
                    for (int i = 0; i < 7; i++) k.Use(Slot.Steel).Strut(new Vector3(cx * (1f - i * 0.05f), 1.7f + i * 0.95f, 0f), new Vector3(-cx * (0.95f - i * 0.05f), 2.6f + i * 0.95f, 0f), 0.045f);
                }
                k.Push(0f, 8.6f, 0.2f, 38f);
                k.Use(Slot.SteelDark).Box(0f, 0f, 0f, 2.8f, 1.5f, 0.24f, 0.05f);
                for (int i = 0; i < 9; i++) k.Use(Slot.Steel).Box(-1.2f + i * 0.3f, 0f, -0.16f, 0.05f, 1.3f, 0.12f, 0.01f); // ребра охолодження
                for (int i = -1; i <= 1; i++)
                    foreach (float y in new[] { -0.34f, 0.34f })
                    {
                        k.Push(i * 0.86f, y, 0.13f, 90f);
                        k.Use(Slot.Steel).Pipe(0.32f, 0.26f, 0.10f, 18, 0.02f, 0.06f);
                        k.Use(Slot.Hot).Cylinder(0.25f, 0.25f, 0.05f, 18, 0f);
                        k.Pop();
                    }
                k.Pop().Pop();
            }
        }

        private static void BuildOutside(MeshKit k)
        {
            // Нижня палуба навколо стадіону: великі темні панелі й рідкі вогні.
            k.Use(Slot.FloorB).Box(0f, -2.4f, -20f, 70f, 0.4f, 40f, 0f);
            for (int i = -6; i <= 6; i++)
                for (int j = 0; j < 7; j++)
                {
                    var p = new Vector2(i * 5.2f, -2.6f - j * 5.2f);
                    if (Mathf.Abs(p.x) < 10f && p.y > -18f) continue;
                    k.Use((i + j) % 2 == 0 ? Slot.FloorA : Slot.FloorB).Box(p.x, -2.15f, p.y, 5.0f, 0.14f, 5.0f, 0.05f);
                    if ((i * 3 + j * 5) % 4 == 0) k.Use(Slot.Glow).Box(p.x, -2.07f, p.y + 2.1f, 1.6f, 0.03f, 0.10f, 0.01f);
                }
        }

        /// <summary>Голоекран над трибуною за фортецею.</summary>
        private static Mesh BuildScreens()
        {
            var quads = new QuadMesh();
            quads.Panel(new Vector3(0f, 6.2f, -25.2f), Quaternion.Euler(16f, 0f, 0f), 9.5f, 5f);
            return quads.ToMesh("Screens");
        }

        /// <summary>Світна площина трохи нижче за плити: крізь щілини видно сітку шестикутників.</summary>
        private static Mesh BuildSeams()
        {
            var quads = new QuadMesh();
            quads.Panel(new Vector3(0f, FloorTop - 0.022f, (-Bank - 16.4f) * 0.5f), Quaternion.Euler(-90f, 0f, 0f), 18.8f, 16.4f - Bank);
            return quads.ToMesh("Seams");
        }

        // ---------- Неон ----------

        private static Mesh BuildNeon()
        {
            var quads = new QuadMesh();
            const float w = 0.085f, y = 0.012f;
            foreach (float s in new[] { -1f, 1f })
            {
                float x = ArenaLayout.LaneX * s;
                foreach (float e in new[] { -1f, 1f }) // край дороги; біля мосту дорога ширшає до стовпів
                    quads.Line(w, y, new Vector2(x + RoadHalf * e, -8.15f), new Vector2(x + RoadHalf * e, -2.75f), new Vector2(x + Post * e, -2.05f), new Vector2(x + Post * e, -1.40f));
                // Від фортеці до башти: зовнішня й внутрішня лінії жолоба.
                quads.Line(w, y, new Vector2(2.15f * s, -13.66f), new Vector2(5.66f * s, -13.66f), new Vector2(5.66f * s, -10.85f));
                quads.Line(w, y, new Vector2(2.15f * s, -12.34f), new Vector2(4.34f * s, -12.34f), new Vector2(4.34f * s, -10.85f));
                // Обвід поля.
                quads.Line(0.10f, FloorTop + 0.012f, new Vector2(0f, -15.62f), new Vector2(8.0f * s, -15.62f), new Vector2(8.62f * s, -15.0f), new Vector2(8.62f * s, -1.75f));
            }
            return quads.ToMesh("Neon");
        }

        // ================= Річка й ворота =================

        private static GameObject BuildRiver(string folder)
        {
            var model = new ModelBuilder("River");
            MeshKit k = model.Bone("Channel", "", 0f, 0f, 0f);
            k.Use(Slot.Rubber).Box(0f, -0.95f, 0f, 46f, 0.2f, 2.4f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                // За ворітьми жолоб триває повз трибуни.
                foreach (float e in new[] { -1f, 1f })
                    k.Use(Slot.SteelDark).Block(16.6f * s, -1.2f, 1.45f * e, 12f, 0.8f, 12f, 0.5f, 1.35f, 0.05f);
                BuildGate(k, s);
            }
            GameObject river = model.Finish(folder + "/River.asset", Palette.GrayMaterial, 1f, false);

            MeshLibrary extra = MeshLibrary.Open(folder + "/RiverSurface.asset");
            var quads = new QuadMesh();
            quads.Panel(new Vector3(0f, -0.24f, 0f), Quaternion.Euler(-90f, 0f, 0f), 46f, 2.06f);
            Add(river, "Energy", extra.Store(quads.ToMesh("Energy")), Palette.Special("Energy", "Arena/Energy", m =>
            {
                m.SetColor("_Deep", new Color(0.035f, 0.02f, 0.20f));
                m.SetColor("_Mid", new Color(0.10f, 0.20f, 0.95f));
                m.SetColor("_Light", new Color(0.95f, 0.62f, 1.75f));
                m.SetFloat("_HalfWidth", 1.02f);
            }), false);
            extra.Close();
            return river;
        }

        /// <summary>Ворота-випромінювач: велике кільце, крізь яке річка витікає з арени.</summary>
        private static void BuildGate(MeshKit k, float s)
        {
            k.Push(10.0f * s, 0.10f, 0f, 0f, 0f, 90f);
            k.Use(Slot.SteelDark).Torus(1.70f, 0.28f, 48, 12, 360f, 1.5f);
            k.Use(Slot.Glow).Torus(1.44f, 0.050f, 48, 8, 360f, 2.6f);
            foreach (float e in new[] { -1f, 1f }) // золоті обмотки з боків
            {
                k.Use(Slot.Gold).Push(0f, 0.40f * e, 0f).Torus(1.68f, 0.050f, 48, 8).Pop();
                k.Use(Slot.Glow).Push(0f, 0.47f * e, 0f).Torus(1.80f, 0.022f, 48, 6).Pop();
            }
            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                // Кільце зібране з окремих броньованих ланок.
                k.Push(0f, 0f, 0f, 0f, i * 360f / segments, 0f);
                bool heavy = i % 2 == 0;
                k.Push(0f, 0f, heavy ? 1.98f : 1.92f);
                k.Use(heavy ? Slot.Paint : Slot.PaintDark).Box(0f, 0f, 0f, 0.70f, heavy ? 1.02f : 0.86f, 0.17f, 0.035f);
                if (heavy)
                {
                    k.Use(Slot.Steel).Box(0f, 0f, 0.090f, 0.36f, 0.62f, 0.05f, 0.018f);
                    k.Use(i % 4 == 0 ? Slot.Gold : Slot.PaintLight).Box(0f, 0f, 0.118f, 0.20f, 0.42f, 0.03f, 0.010f);
                    k.Use(Slot.SteelDark).Studs(0f, 0f, 0.084f, 0.56f, 0.86f, 0.026f);
                }
                else
                {
                    k.Use(Slot.Rubber).Box(0f, 0f, 0.086f, 0.46f, 0.50f, 0.02f, 0.006f);
                    k.Use(Slot.Glow).Vent(0f, 0f, 0.096f, 0.36f, 0.42f, 4, 0.02f, 0f);
                }
                k.Pop();
                // Випромінювач зсередини.
                k.Push(0f, 0f, 1.40f, -90f).Use(Slot.Steel).Cylinder(0.075f, 0.045f, 0.09f, 12, 0.012f).Use(Slot.Hot).Cylinder(0.030f, 0.022f, 0.115f, 10, 0.003f).Pop();
                k.Pop();
            }
            k.Pop();
            // Опори воріт.
            foreach (float e in new[] { -1f, 1f })
            {
                k.Use(Slot.SteelDark).Block(10.0f * s, -1.0f, 1.95f * e, 1.35f, 0.8f, 0.95f, 0.5f, 1.6f, 0.08f, 0f, -0.10f * e);
                k.Piston(new Vector3(9.35f * s, -0.2f, 2.1f * e), new Vector3(9.55f * s, 1.0f, 1.72f * e), 0.07f);
                k.Hose(0.06f, Slot.Orange, new Vector3(9.42f * s, 0.05f, 2.35f * e), new Vector3(9.25f * s, 0.55f, 2.25f * e), new Vector3(9.40f * s, 1.05f, 1.95f * e), new Vector3(9.70f * s, 1.35f, 1.60f * e));
            }
        }
    }

    /// <summary>Прості площини з текстурними координатами: неонові лінії, екрани, поверхня річки.</summary>
    public class QuadMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        /// <summary>Лінія на підлозі через точки (x, z): кути з'єднані під скіс, uv.x — пройдена відстань.</summary>
        public void Line(float width, float y, params Vector2[] points)
        {
            float distance = 0f;
            int first = vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 before = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 after = i < points.Length - 1 ? (points[i + 1] - points[i]).normalized : before;
                if (i > 0) distance += (points[i] - points[i - 1]).magnitude;
                Vector2 side = new Vector2(-(before + after).y, (before + after).x).normalized;
                side /= Mathf.Max(0.3f, Vector2.Dot(side, new Vector2(-before.y, before.x))); // скіс на розі
                foreach (float e in new[] { -0.5f, 0.5f })
                {
                    Vector2 p = points[i] + side * (width * e);
                    vertices.Add(new Vector3(p.x, y, p.y));
                    normals.Add(Vector3.up);
                    uvs.Add(new Vector2(distance, e + 0.5f));
                }
                if (i == 0) continue;
                int v = first + i * 2;
                triangles.AddRange(new[] { v - 2, v - 1, v + 1, v - 2, v + 1, v });
            }
        }

        /// <summary>Прямокутник: центр, поворот (лицем до −Z локально), розміри.</summary>
        public void Panel(Vector3 center, Quaternion rotation, float width, float height, float uvWidth = 1f)
        {
            int v = vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                var uv = new Vector2(i % 2, i / 2);
                vertices.Add(center + rotation * new Vector3((0.5f - uv.x) * width, (uv.y - 0.5f) * height, 0f));
                normals.Add(rotation * Vector3.forward);
                uvs.Add(new Vector2(uv.x * uvWidth, uv.y));
            }
            triangles.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 });
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            // Обидва боки: камера може дивитися з будь-якого.
            var both = new List<int>(triangles);
            for (int i = 0; i < triangles.Count; i += 3) both.AddRange(new[] { triangles[i], triangles[i + 2], triangles[i + 1] });
            mesh.SetTriangles(both, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
