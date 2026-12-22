using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Картинки інтерфейсу — «фотографії» власних 3D-моделей: портрети карт у бойових позах, валюта, скрині,
    /// значки вкладок. Команда Tools → Arcane Towers → Render Icons; потрібна лише після зміни моделей.
    /// </summary>
    public static class IconStudio
    {
        private const string Folder = "Assets/Art/Icons";
        private const float Step = 1f / 60f;

        private static Camera camera;
        private static Fx fx;

        public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

        [MenuItem("Tools/Arcane Towers/Render Icons")]
        public static void RenderAll()
        {
            RenderCards();
            RenderItems();
        }

        // ---------- Портрети карт ----------

        private const int CardWidth = 512, CardHeight = 656;

        public static void RenderCards()
        {
            // Тінь: мить удару, слід від леза ще в повітрі.
            Open();
            Backdrop("#7A3BE0", "#1B1140", "#D9A8FF", 0.50f, 0.46f, 0.42f);
            UnitView ninja = Attack("Ninja", Team.Player, Vector2.zero, 200f, new Vector2(-0.9f, -2.2f), 0.9f, 0.05f);
            Aim(ninja.Position + new Vector2(-0.06f, 0f), 1.16f, 5f, 4.75f, 24f, 6f);
            SaveCard("CardNinja");

            // Спектр: постріл просто з кадру.
            Open();
            Backdrop("#17A6B8", "#0A2340", "#A8FFF4", 0.50f, 0.50f, 0.40f);
            UnitView trooper = Attack("Trooper", Team.Player, Vector2.zero, 200f, new Vector2(-1.6f, -4.2f), 1.1f, 0.085f);
            Aim(trooper.Position + new Vector2(-0.10f, 0f), 1.22f, 7f, 4.5f, 24f, -5f);
            SaveCard("CardTrooper");

            // Мех: залп з обох рук, камера внизу — він здається велетнем.
            Open();
            Backdrop("#F08A24", "#3A1420", "#FFE08A", 0.50f, 0.52f, 0.45f);
            UnitView mech = Attack("Mech", Team.Player, Vector2.zero, 200f, new Vector2(-2.2f, -6f), 1.4f, 0.10f);
            Aim(mech.Position, 1.88f, 0f, 8.0f, 24f, 4f);
            SaveCard("CardMech");

            // Оса: крен у польоті й постріл униз.
            Open();
            Backdrop("#E0508C", "#241046", "#FFC2E4", 0.50f, 0.55f, 0.40f);
            UnitView drone = Attack("Drone", Team.Player, Vector2.zero, 205f, new Vector2(-2.6f, -4.4f), 0.5f, 0.10f, new Vector2(-1.1f, -0.1f));
            Aim(drone.Position + new Vector2(0.03f, 0f), 1.78f, 19f, 4.9f, 24f, -7f);
            SaveCard("CardDrone");

            RenderStrike();
            RenderRepair();
        }

        /// <summary>Орбітальний удар: промінь із неба влучає у ворожого Меха.</summary>
        private static void RenderStrike()
        {
            Open();
            Floor();
            Backdrop("#D8391F", "#1A0A18", "#FF9A5A", 0.50f, 0.40f, 0.30f);
            Color blue = TeamColors.Get(Team.Player);
            UnitView victim = Spawn("Mech", Team.Enemy, new Vector2(0.35f, 0.9f), 205f, 0.76f);
            Run(victim, new ViewInput(), 0.8f);
            var strike = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spells/OrbitalStrike.prefab")).GetComponent<FireballEffect>();
            strike.Preview(blue, 1.9f, 0.55f);
            Fx.Strike(Vector2.zero, blue, 1.3f);
            Run(victim, new ViewInput(), 0.20f);
            Aim(Vector2.zero, 1.45f, 24f, 11f, 24f, -5f);
            SaveCard("CardStrike");
        }

        /// <summary>Ремонтне поле: зелена зона, «плюси» здіймаються довкола Меха.</summary>
        private static void RenderRepair()
        {
            Open();
            Floor();
            Backdrop("#1FB86A", "#06241F", "#B8FFD0", 0.50f, 0.45f, 0.40f);
            var green = new Color(0.25f, 1f, 0.62f);
            UnitView patient = Spawn("Mech", Team.Player, new Vector2(0f, 0.2f), 160f, 0.78f);
            var zone = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spells/RepairField.prefab")).GetComponent<HealZoneEffect>();
            zone.Preview(2.05f);
            for (int i = 0; i < 44; i++)
            {
                if (i % 2 == 0) Fx.Plus(Field.Point(Random.insideUnitCircle * 1.8f, 0.2f), Random.Range(0.26f, 0.50f), green);
                Run(patient, new ViewInput(), Step);
            }
            Fx.Light(Field.Point(new Vector2(0f, -1.2f), 0.8f), green, 6f, 9f, 5f);
            Run(patient, new ViewInput(), Step);
            Aim(Vector2.zero, 1.35f, 22f, 9.8f, 24f, 4f);
            SaveCard("CardRepair");
        }

        // ---------- Валюта, скрині, вкладки ----------

        public static void RenderItems()
        {
            Material blue = Palette.BlueMaterial;
            Cutout("Battery", IconModels.Battery, blue, 256, new Vector3(8f, -24f, -14f), 2.15f);
            Cutout("Crystal", IconModels.Crystals, Palette.Crystal("Violet", new Color(0.22f, 0.02f, 0.50f), new Color(0.66f, 0.24f, 1f), new Color(1f, 0.80f, 1f), 1.35f), 256, new Vector3(0f, 0f, 0f), 2.0f);
            Cutout("Trophy", IconModels.Trophy, blue, 256, new Vector3(10f, 0f, 0f), 2.15f);
            Cutout("Xp", IconModels.Medal, blue, 256, new Vector3(6f, -16f, 0f), 2.05f);

            RenderChests();

            Cutout("TabStory", IconModels.Story, blue, 256, new Vector3(24f, 0f, 0f), 2.35f);
            Cutout("TabCards", IconModels.Cards, Palette.GrayMaterial, 256, new Vector3(4f, -14f, 0f), 2.15f);
            Cutout("TabBattle", IconModels.Swords, blue, 256, new Vector3(4f, 0f, 0f), 2.05f);
            Cutout("TabQuests", IconModels.Quests, blue, 256, new Vector3(8f, -18f, -4f), 2.1f);

            // Ворожа вежа для завдання «Руйнівник веж».
            Open();
            Tower("SideTower", Team.Enemy, Vector2.zero);
            FrontLight(7f, 40f);
            Aim(Vector2.zero, 1.12f, 24f, 13.2f, 20f, 0f, 24f);
            Save("EnemyTower", Transparent(256, 256));

            // Командир: голова штурмовика великим планом.
            Open();
            Backdrop("#2A8FE8", "#0A1C40", "#A8ECFF", 0.5f, 0.5f, 0.5f, 1f);
            UnitView commander = Spawn("Trooper", Team.Player, Vector2.zero, 152f, 1f);
            Run(commander, new ViewInput(), 1.2f);
            Aim(new Vector2(0.02f, 0f), 1.60f, 4f, 2.55f, 22f, 0f);
            Save("Avatar", Photo(256, 256));

            RenderArena();
            RenderAppIcon();
        }

        /// <summary>Значок програми: шолом Спектра на гарячому тлі в рамці зі зрізаними кутами, як вікна гри.</summary>
        public static void RenderAppIcon()
        {
            const int size = 1024;
            Open();
            Backdrop("#FF9A2A", "#7A1E12", "#FFE9A0", 0.5f, 0.56f, 0.75f, 1f);
            UnitView hero = Spawn("Trooper", Team.Player, Vector2.zero, 150f, 1f);
            Run(hero, new ViewInput(), 1.2f);
            FrontLight(4f, 16f);
            Aim(new Vector2(0.035f, 0f), 1.655f, 3f, 1.95f, 22f, 0f);
            Texture2D photo = Photo(size, size);

            Color32[] pixels = photo.GetPixels32();
            var neon = new Color(0.42f, 0.95f, 1f);
            var dark = new Color(0.03f, 0.07f, 0.16f);
            for (int i = 0; i < pixels.Length; i++)
            {
                // Відстань до краю квадрата зі зрізаними кутами: усередині від'ємна.
                float x = Mathf.Abs((i % size + 0.5f) / size - 0.5f), y = Mathf.Abs((i / size + 0.5f) / size - 0.5f);
                float edge = Mathf.Max(Mathf.Max(x, y) - 0.49f, (x + y - 0.82f) * 0.7071f) * size;
                float rim = Mathf.Clamp01(edge + 46f) * Mathf.Clamp01(-10f - edge), outline = Mathf.Clamp01(edge + 64f);
                Color color = Color.Lerp(pixels[i], dark, outline);
                color = Color.Lerp(color, Color.Lerp(neon, Color.white, Mathf.Clamp01(1f - Mathf.Abs(edge + 28f) / 12f) * 0.7f), rim);
                color.a = Mathf.Clamp01(0.5f - edge);
                pixels[i] = color;
            }
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false);
            icon.SetPixels32(pixels);
            icon.Apply();
            Save("AppIcon", icon);
        }

        public static void RenderChests()
        {
            Chest("Starter", Palette.Variant("Green", "#3FA36B", "#1F5A40", "#9BE6B4", "#8CFFB0"));
            Chest("Cyber", Palette.Variant("Cyber", "#2F7FE6", "#1C3F86", "#8CC6FF", "#52DCFF"));
            Chest("Golden", Palette.Variant("Golden", "#F0A52A", "#8A4A12", "#FFE08A", "#FFC65A"));
            Chest("Quantum", Palette.Variant("Quantum", "#8A3FE0", "#40207A", "#D3A0FF", "#FF7BF0"));
        }

        /// <summary>Скриня закрита й відкрита: у тому самому масштабі, відкрита картинка вища на кришку.</summary>
        private static void Chest(string name, Material material)
        {
            var turn = new Vector3(20f, -26f, 0f);
            Cutout("Chest" + name, IconModels.Chest, material, 512, turn, 2.35f);
            Cutout("Chest" + name + "Open", IconModels.ChestOpen, material, 512, turn, 2.35f, 704);
        }

        /// <summary>Вигляд арени для картки сектора.</summary>
        private static void RenderArena()
        {
            Open();
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arena/Arena3D.prefab"));
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                float s = team == Team.Player ? -1f : 1f;
                Tower("Fortress", team, new Vector2(0f, ArenaLayout.FortressY * s));
                foreach (float x in new[] { -ArenaLayout.LaneX, ArenaLayout.LaneX }) Tower("SideTower", team, new Vector2(x, ArenaLayout.SideTowerY * s));
            }
            Shader.SetGlobalFloat("_ArenaTime", 3.7f);
            Object.FindFirstObjectByType<ArenaLook>().SetHeading(-90f);
            Aim(new Vector2(0.5f, 0f), 0f, 44f, 62f, 22f, 0f, -90f);
            Save("Arena", Photo(832, 416));
        }

        private static void Tower(string name, Team team, Vector2 position)
        {
            var tower = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Towers/{name}_{team}.prefab"));
            tower.transform.Find("Ruin").gameObject.SetActive(false);
            tower.transform.SetPositionAndRotation(position, Field.Facing(team == Team.Player ? Vector2.up : Vector2.down));
        }

        // ---------- Знімальний майданчик ----------

        /// <summary>Порожня сцена зі світлом гри й камерою.</summary>
        internal static void Open()
        {
            ShaderUtil.allowAsyncCompilation = false; // інакше перший кадр вийде блакитним
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSetup.CreateLighting(null);
            Random.InitState(7); // щоразу той самий знімок

            camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 120f;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            fx = FxAssets.Create(null);
            fx.Build();
        }

        /// <summary>Камера дивиться на точку поля: pitch — нахил униз, roll — завал горизонту (динаміка), heading — напрям.</summary>
        internal static void Aim(Vector2 point, float height, float pitch, float distance, float fov, float roll, float heading = 0f)
        {
            float h = heading * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            var forward = new Vector3(Mathf.Sin(h) * Mathf.Cos(p), Mathf.Cos(h) * Mathf.Cos(p), Mathf.Sin(p));
            camera.fieldOfView = fov;
            camera.transform.position = Field.Point(point, height) - forward * distance;
            camera.transform.rotation = Quaternion.LookRotation(forward, Field.Up) * Quaternion.Euler(0f, 0f, roll);
        }

        internal static void Backdrop(string top, string bottom, string ray, float x, float y, float strength, float aspect = CardWidth / (float)CardHeight)
        {
            Material material = Palette.Special("Backdrop", "Arena/Backdrop", m =>
            {
                m.SetColor("_Top", Hex(top));
                m.SetColor("_Bottom", Hex(bottom));
                m.SetColor("_Ray", Hex(ray));
                m.SetVector("_Center", new Vector4(x, y, strength, aspect));
            });
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Backdrop";
            quad.transform.SetParent(camera.transform, false);
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
            quad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Color Hex(string value) => ColorUtility.TryParseHtmlString(value, out Color color) ? color : Color.magenta;

        /// <summary>Темна підлога з шестикутників, на якій лежать ефекти.</summary>
        internal static void Floor()
        {
            var kit = new MeshKit();
            for (int q = -5; q <= 5; q++)
                for (int r = -5; r <= 5; r++)
                {
                    kit.Use((q * 7 + r * 13 + q * r) % 3 == 0 ? Slot.FloorC : Slot.FloorA);
                    kit.Push(q * 1.2f, -0.2f, (r + (q & 1) * 0.5f) * 1.386f);
                    kit.Ngon(6, 0.775f, 0.775f, 0.2f, 0.03f, 30f);
                    kit.Pop();
                }
            Model("Floor", kit, Palette.Dimmed(Team.Player, "Backstage", new Color(0.50f, 0.54f, 0.66f)));
        }

        private static GameObject Model(string name, MeshKit kit, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = kit.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.transform.rotation = Field.Facing(Vector2.down); // лицем до камери
            return go;
        }

        internal static UnitView Spawn(string unit, Team team, Vector2 position, float yaw, float scale)
        {
            var view = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Units/{unit}_{team}.prefab")).GetComponent<UnitView>();
            view.Init(team, position, scale, false);
            view.SetYaw(yaw);
            return view;
        }

        /// <summary>
        /// Юніт замахується, б'є, і час зупиняється через after секунд після удару (мінус — ще до нього).
        /// swing — котрий удар серії показати.
        /// </summary>
        internal static UnitView Attack(string unit, Team team, Vector2 position, float yaw, Vector2 target, float targetHeight, float after,
            Vector2 velocity = default, int swing = 0)
        {
            const float windup = 0.35f;
            UnitView view = Spawn(unit, team, position, yaw, 1f);
            Vector3 aim = Field.Point(position + target, targetHeight);
            var input = new ViewInput { HasTarget = true, Target = aim, Velocity = velocity };
            Run(view, input, 1.2f);
            for (int i = 0; i <= swing; i++) view.BeginAttack(aim, windup);
            Run(view, input, windup + Mathf.Min(after, 0f));
            if (after < 0f) return view;
            view.Strike(aim);
            Run(view, input, after);
            return view;
        }

        internal static void Run(UnitView view, ViewInput input, float seconds)
        {
            for (float t = 0f; t < seconds - Step * 0.5f; t += Step)
            {
                view.Tick(view.Position, input, Step);
                fx.Tick(Step, true);
            }
        }

        // ---------- Знімок ----------

        private static void SaveCard(string name) => Save(name, Photo(CardWidth, CardHeight));

        private static void Save(string name, Texture2D picture) => EditorAssetUtils.SaveSprite($"{Folder}/{name}.png", picture, 100f);

        /// <summary>Звичайний кадр з усією обробкою гри: сяйво, корекція кольору.</summary>
        internal static Texture2D Photo(int width, int height)
        {
            Transform backdrop = camera.transform.Find("Backdrop");
            if (backdrop != null)
            {
                const float distance = 60f;
                float size = 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
                backdrop.localPosition = new Vector3(0f, 0f, distance);
                backdrop.localScale = new Vector3(size * width / height, size, 1f);
            }
            var hdr = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.DefaultHDR);
            RenderTexture ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = hdr;
            camera.Render();
            Graphics.Blit(hdr, ldr); // удвічі більший кадр стискаємо: краї гладкі
            RenderTexture.active = ldr;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(ldr);
            Object.DestroyImmediate(hdr);
            return picture;
        }

        /// <summary>
        /// Модель на прозорому тлі: turn — як повернути модель до глядача, view — скільки метрів уміщує ширина кадру.
        /// height — висота картинки, якщо вона не квадратна: кадр росте вгору.
        /// </summary>
        private static void Cutout(string name, Action<MeshKit> build, Material material, int size, Vector3 turn, float view, int height = 0)
        {
            Open();
            var kit = new MeshKit();
            build(kit);
            GameObject model = Model(name, kit, material);
            model.transform.rotation = Field.Facing(Vector2.down) * Quaternion.Euler(turn);
            FrontLight(9f, 70f);
            if (height == 0) height = size;
            const float fov = 18f;
            float tall = view * height / size;
            Aim(Vector2.zero, (tall - view) * 0.5f, 0f, tall * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), fov, 0f);
            Save(name, Transparent(size, height));
        }

        /// <summary>Додаткова лампа від глядача: золото й темні боки не тонуть у тіні.</summary>
        private static void FrontLight(float distance, float intensity)
        {
            Light lamp = new GameObject("Front").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.95f, 0.88f);
            lamp.intensity = intensity;
            lamp.range = distance * 2.5f;
            lamp.transform.position = Field.Point(new Vector2(-distance * 0.35f, -distance), distance * 0.45f);
        }

        /// <summary>
        /// Кадр без тла. Обробку гри тут застосувати не можна (вона не зберігає прозорість), тому яскраве світло
        /// розмиваємо й додаємо самі — навколо ламп з'являється сяйво.
        /// </summary>
        private static Texture2D Transparent(int width, int height)
        {
            camera.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            int big = width * 2;
            var target = new RenderTexture(big, height * 2, 24, RenderTextureFormat.ARGBHalf);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var raw = new Texture2D(big, height * 2, TextureFormat.RGBAHalf, false, true);
            raw.ReadPixels(new Rect(0, 0, big, height * 2), 0, 0);
            Color[] source = raw.GetPixels();
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(raw);

            var pixels = new Color[width * height];
            var halo = new Color[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % width * 2, y = i / width * 2;
                Color c = (source[y * big + x] + source[y * big + x + 1] + source[(y + 1) * big + x] + source[(y + 1) * big + x + 1]) * 0.25f;
                pixels[i] = c;
                float peak = Mathf.Max(c.r, c.g, c.b);
                halo[i] = peak > 1.1f ? c * Mathf.Min((peak - 1.1f) / peak, 0.8f) : Color.clear;
            }
            for (int pass = 0; pass < 3; pass++) halo = Blur(halo, width, height, width / 26);

            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i], h = halo[i];
                float r = Tone(c.r + h.r * 0.9f), g = Tone(c.g + h.g * 0.9f), b = Tone(c.b + h.b * 0.9f);
                float alpha = Mathf.Clamp01(Mathf.Max(c.a, r, g, b)); // саме лише світло теж трохи непрозоре
                float k = alpha > 0.001f ? 1f / alpha : 0f;
                var color = new Color(Mathf.Clamp01(r * k), Mathf.Clamp01(g * k), Mathf.Clamp01(b * k)).gamma;
                pixels[i] = new Color(color.r, color.g, color.b, alpha);
            }
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            picture.SetPixels(pixels);
            picture.Apply();
            return picture;
        }

        /// <summary>М'яко стискає яскравість: темне не змінюється, а пересвіти не стають білими плямами.</summary>
        private static float Tone(float x) => x < 0.6f ? x : 0.6f + 0.4f * (1f - Mathf.Exp(-(x - 0.6f) / 0.4f * 0.8f));

        /// <summary>
        /// Розмиття квадратом: спершу рядки, потім стовпці. Тричі поспіль — майже кругла пляма. Суму вікна не
        /// рахуємо щоразу заново: додаємо піксель, що зайшов, і віднімаємо той, що вийшов.
        /// </summary>
        private static Color[] Blur(Color[] source, int width, int height, int radius) =>
            BlurLines(BlurLines(source, width, height, 1, width, radius), height, width, width, 1, radius);

        private static Color[] BlurLines(Color[] source, int length, int lines, int step, int lineStep, int radius)
        {
            var result = new Color[source.Length];
            float weight = 1f / (radius * 2 + 1);
            for (int line = 0; line < lines; line++)
            {
                int start = line * lineStep;
                Color sum = Color.clear;
                for (int i = 0; i < radius && i < length; i++) sum += source[start + i * step];
                for (int i = 0; i < length; i++)
                {
                    if (i + radius < length) sum += source[start + (i + radius) * step];
                    if (i - radius - 1 >= 0) sum -= source[start + (i - radius - 1) * step];
                    result[start + i * step] = sum * weight;
                }
            }
            return result;
        }
    }
}
