using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збирає ігрову сцену Main.unity однією командою: меню Tools → Arcane Towers → Build Scene.
    /// Створює ассети даних (якщо їх ще немає), префаби, арену, башти, системи та UI.
    ///
    /// Баланс (HP, шкода, вартість) задається лише при першому створенні ассета і далі НЕ перезаписується —
    /// його можна змінювати вручну в Inspector. Вигляд (спрайти, кольори, назви) оновлюється при кожному збиранні.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ArtFolder = "Assets/Art/Placeholder";
        private const string DataFolder = "Assets/Data";
        private const string PrefabFolder = "Assets/Prefabs";
        private const string UnitPrefabPath = PrefabFolder + "/Units/Unit.prefab";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        // Порядок малювання шарів (чим більше, тим вище).
        private const int OrderForest = -30;
        private const int OrderGround = -20;
        private const int OrderRoad = -15;
        private const int OrderBank = -12;
        private const int OrderRiver = -10;
        private const int OrderBridge = -8;
        private const int OrderTowerPlatform = -6;
        private const int OrderPlacementHighlight = -5;
        private const int OrderDecor = -3;
        private const int OrderBuilding = 0;
        private const int OrderCursor = 450;
        private const int OrderProjectile = 500;
        private const int OrderHealthBar = 600;

        // Камера: уся арена + місце під панель карт знизу.
        private const float CameraSize = 22f;
        private const float CameraY = -3.5f;

        internal static Sprite Square { get; private set; }
        internal static Sprite Circle { get; private set; }

        /// <summary>Усі ассети даних, потрібні сцені.</summary>
        private class GameData
        {
            public TowerData Fortress, SideTower;
            public UnitData Warrior, Archer, Treant, Sorceress;
            public DeckData PlayerDeck, EnemyDeck;
            public SoundBank Sounds;
        }

        // ---------- Звук ----------

        private const string AudioFolder = "Assets/Audio";

        private static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{path}");
            if (clip == null) Debug.LogError("[Arcane Towers] Не знайдено звук: " + path);
            return clip;
        }

        /// <summary>Набір кліпів: prefix + номер (наприклад, Kenney/Impact/impactMining_00 + 0..4 + .ogg).</summary>
        private static AudioClip[] Clips(string prefix, params int[] numbers)
        {
            var clips = new AudioClip[numbers.Length];
            for (int i = 0; i < numbers.Length; i++) clips[i] = Clip($"{prefix}{numbers[i]}.ogg");
            return clips;
        }

        private static AudioClip Music(string fileName)
        {
            string path = $"{AudioFolder}/Music/{fileName}";
            // Довгі треки читаємо потоком з диска — так вони не займають багато пам'яті.
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.Streaming)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>
        /// Звуки гри (Kenney CC0) і музика (RandomMind, CC0). Вибір джинглів перемоги/поразки зроблено
        /// за напрямком висоти тону: висхідна мелодія — перемога, низхідна — поразка.
        /// </summary>
        private static SoundBank CreateSoundBank()
        {
            var bank = LoadOrCreate<SoundBank>($"{DataFolder}/Audio/SoundBank.asset", b => { });

            bank.battleMusic = Music("BattleLoop_MarketDay.mp3");
            bank.finalMinuteMusic = Music("FinalMinute_MinstrelDance.mp3");

            bank.cardPlaced = Clips("Kenney/Interface/drop_00", 1, 2, 3, 4);
            bank.spellCast = new[] { Clip("Kenney/Jingles/jingles_HIT12.ogg"), Clip("Kenney/Jingles/jingles_HIT07.ogg") };
            bank.cardSelected = Clips("Kenney/Interface/select_00", 1, 2, 3);
            bank.playRejected = Clips("Kenney/Interface/error_00", 2, 4);

            bank.meleeHit = Concat(Clips("Kenney/Impact/impactMetal_medium_00", 0, 1, 2, 3, 4),
                Clips("Kenney/Impact/impactPunch_medium_00", 0, 1, 2));
            bank.rangedShot = Clips("Kenney/Interface/pluck_00", 1, 2);
            bank.projectileImpact = Clips("Kenney/Impact/impactPlate_medium_00", 0, 1, 2, 3, 4);
            bank.towerShot = Clips("Kenney/Interface/switch_00", 2, 3, 5);
            bank.unitDeath = Clips("Kenney/Impact/impactSoft_heavy_00", 0, 1, 2, 3, 4);
            bank.towerDestroyed = Clips("Kenney/Impact/impactMining_00", 0, 1, 2, 3, 4);
            bank.explosion = Concat(Clips("Kenney/Impact/impactPunch_heavy_00", 0, 1, 2),
                Clips("Kenney/Impact/impactWood_heavy_00", 0, 1));

            bank.countdownTick = Clip("Kenney/Interface/tick_002.ogg");
            bank.countdownGo = Clip("Kenney/Jingles/jingles_HIT10.ogg");
            bank.victory = Clip("Kenney/Jingles/jingles_PIZZI02.ogg");
            bank.defeat = Clip("Kenney/Jingles/jingles_STEEL14.ogg");
            bank.draw = Clip("Kenney/Jingles/jingles_PIZZI15.ogg");

            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static AudioClip[] Concat(AudioClip[] a, AudioClip[] b)
        {
            var result = new AudioClip[a.Length + b.Length];
            a.CopyTo(result, 0);
            b.CopyTo(result, a.Length);
            return result;
        }

        [MenuItem("Tools/Arcane Towers/Build Scene")]
        public static void BuildAll()
        {
            // Сцену створюємо ПЕРШОЮ: NewScene вивантажує ассети з пам'яті,
            // і посилання на щойно створені дані стали б порожніми.
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Square = SaveSprite($"{ArtFolder}/Square.png", MakeSquareTexture(64), 64);
            Circle = SaveSprite($"{ArtFolder}/Circle.png", MakeCircleTexture(128), 128);

            GameData data = CreateGameData();
            BuildUnitPrefab();
            AssetDatabase.SaveAssets();

            BuildScene(scene, data);
            AtlasBuilder.BuildAll(); // пакування спрайтів в атласи: стиснення + плавне зменшення

            AssetDatabase.SaveAssets();
            Debug.Log("[Arcane Towers] Сцену зібрано: " + ScenePath);
        }

        // ---------- Дані ----------

        private static GameData CreateGameData()
        {
            var data = new GameData();

            // Снаряди: камінь для башт (CraftPix), стріла для лучника (малюється кодом),
            // магічна куля для чарівниці (частинка Kenney, підфарбована).
            Projectile towerRock = BuildProjectilePrefab("TowerRock", CraftPixLibrary.Stone(29), Color.white, 0.55f);
            Sprite arrowSprite = SaveSprite($"{ArtFolder}/Arrow.png", MakeArrowTexture(), 256);
            Projectile arrow = BuildProjectilePrefab("Arrow", arrowSprite, Color.white, 0.75f);
            Projectile magicBolt = BuildProjectilePrefab("MagicBolt", ArtLibrary.Particle("magic_04"), new Color(0.55f, 0.95f, 1f), 0.8f);

            // --- Споруди ---
            data.Fortress = LoadOrCreate<TowerData>($"{DataFolder}/Towers/Fortress.asset", d =>
            {
                d.maxHp = 3000f; d.bodyRadius = 1.5f;
                d.attackRange = 7.5f; d.damage = 80f; d.attackInterval = 1f; d.projectileSpeed = 14f;
            });
            data.SideTower = LoadOrCreate<TowerData>($"{DataFolder}/Towers/SideTower.asset", d =>
            {
                d.maxHp = 1500f; d.bodyRadius = 1f;
                d.attackRange = 7f; d.damage = 55f; d.attackInterval = 0.8f; d.projectileSpeed = 14f;
            });
            foreach (TowerData tower in new[] { data.Fortress, data.SideTower })
            {
                tower.projectilePrefab = towerRock;
                EditorUtility.SetDirty(tower);
            }

            // --- Юніти: баланс (розділ 6 завдання) ---
            data.Warrior = LoadOrCreate<UnitData>($"{DataFolder}/Units/Warrior.asset", d =>
            {
                d.maxHp = 750f; d.bodyRadius = 0.4f;
                d.damage = 95f; d.attackInterval = 1.1f; d.attackRange = 0.9f; d.detectRange = 5.5f;
                d.moveSpeed = 1.3f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Ground | TargetMask.Buildings; // повітряних не б'є
            });
            data.Archer = LoadOrCreate<UnitData>($"{DataFolder}/Units/Archer.asset", d =>
            {
                d.maxHp = 320f; d.bodyRadius = 0.35f;
                d.damage = 60f; d.attackInterval = 1f; d.attackRange = 5f; d.detectRange = 6f;
                d.moveSpeed = 1.2f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.All; // і наземні, і повітряні
                d.projectileSpeed = 12f;
            });
            data.Treant = LoadOrCreate<UnitData>($"{DataFolder}/Units/Treant.asset", d =>
            {
                d.maxHp = 2600f; d.bodyRadius = 0.65f;
                d.damage = 160f; d.attackInterval = 1.6f; d.attackRange = 1f; d.detectRange = 7f;
                d.moveSpeed = 0.7f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Buildings; // лише будівлі
            });
            data.Sorceress = LoadOrCreate<UnitData>($"{DataFolder}/Units/Sorceress.asset", d =>
            {
                d.maxHp = 380f; d.bodyRadius = 0.35f;
                d.damage = 75f; d.attackInterval = 0.9f; d.attackRange = 2.5f; d.detectRange = 5.5f;
                d.moveSpeed = 1.8f;
                d.layer = UnitLayer.Air; // левітує: воїни й древень її не атакують
                d.targets = TargetMask.Ground | TargetMask.Buildings;
                d.projectileSpeed = 12f;
            });

            // --- Юніти: вигляд (ельфи CraftPix; зелені — гравець, перефарбовані в червоне — ворог) ---
            SetUnitLook(data.Warrior, "Воїн", "Swordsman", 1.7f, null);
            SetUnitLook(data.Archer, "Лучник", "Archer", 1.65f, arrow);
            SetUnitLook(data.Treant, "Древень", "Treant", 1.75f, null);
            SetUnitLook(data.Sorceress, "Чарівниця", "Sorceress", 1.45f, magicBolt);

            // --- Карти ---
            var warriorCard = UnitCard("Warrior", "Swordsman", data.Warrior, 3, "Ельф-мечник: ближній бій, середні HP. Б'є наземні цілі й споруди.");
            var archerCard = UnitCard("Archer", "Archer", data.Archer, 3, "Стріляє з лука здалеку. Б'є наземні та повітряні цілі.");
            var treantCard = UnitCard("Treant", "Treant", data.Treant, 5, "Ходяче дерево: дуже міцний, атакує лише споруди.");
            var sorceressCard = UnitCard("Sorceress", "Sorceress", data.Sorceress, 4, "Левітує над полем, мало HP. Воїни й древень її не дістають.");

            var fireball = LoadOrCreate<FireballCardData>($"{DataFolder}/Cards/Fireball.asset", c =>
            {
                c.cost = 4;
                c.radius = 2.5f; c.damage = 420f; c.buildingDamageFactor = 0.35f; c.travelTime = 0.6f;
            });
            fireball.displayName = "Вогняна куля";
            fireball.description = "Палаюча брила: шкода по області. По спорудах — 35 %.";
            fireball.icon = CraftPixLibrary.Stone(51);
            fireball.iconScale = 1f;
            fireball.color = Color.white;
            fireball.effectSprite = CraftPixLibrary.Stone(51);
            fireball.effectColor = Color.white;
            fireball.explosionFrames = new[]
            {
                CraftPixLibrary.Stone(54), CraftPixLibrary.Stone(55), CraftPixLibrary.Stone(56),
                CraftPixLibrary.Stone(57), CraftPixLibrary.Stone(58)
            };
            EditorUtility.SetDirty(fireball);

            var heal = LoadOrCreate<HealCardData>($"{DataFolder}/Cards/Heal.asset", c =>
            {
                c.cost = 3;
                c.radius = 3f; c.totalHeal = 450f; c.duration = 3f; c.tickInterval = 0.5f;
            });
            heal.displayName = "Лікування";
            heal.description = "Відновлює HP своїм військам у зоні протягом 3 с.";
            heal.icon = SaveSprite($"{ArtFolder}/HealIcon.png", MakeHealIconTexture(), 256);
            heal.iconScale = 1f;
            heal.color = Color.white;
            heal.effectSprite = ArtLibrary.Particle("circle_03");
            heal.effectColor = new Color(0.45f, 1f, 0.55f, 0.6f);
            EditorUtility.SetDirty(heal);

            data.Sounds = CreateSoundBank();

            // --- Колоди (6 карт: 4 війська + 2 заклинання) ---
            var allCards = new List<CardData> { warriorCard, archerCard, treantCard, sorceressCard, fireball, heal };
            data.PlayerDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/PlayerDeck.asset", d => d.cards = new List<CardData>(allCards));
            data.EnemyDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/EnemyDeck.asset", d => d.cards = new List<CardData>(allCards));

            return data;
        }

        /// <summary>Вигляд юніта: анімації ельфа для гравця і червона версія для ворога.</summary>
        private static void SetUnitLook(UnitData unit, string displayName, string character, float scale, Projectile projectile)
        {
            unit.displayName = displayName;
            unit.look = CreateLook(character, enemy: false);
            unit.enemyLook = CreateLook(character, enemy: true);
            unit.sprite = unit.look.Portrait;
            unit.enemySprite = unit.enemyLook.Portrait;
            unit.color = Color.white;
            unit.teamTint = 0f;
            unit.visualScale = scale;
            unit.projectilePrefab = projectile;
            EditorUtility.SetDirty(unit);
        }

        /// <summary>Ассет UnitLook з кадрами idle / walk / attack / hurt і надгробком.</summary>
        private static UnitLook CreateLook(string character, bool enemy)
        {
            string path = $"{DataFolder}/Looks/{character}_{(enemy ? "Enemy" : "Player")}.asset";
            UnitLook look = LoadOrCreate<UnitLook>(path, l => { });
            look.idle = new SpriteClip { frames = CraftPixLibrary.Frames(character, "idle", enemy), fps = 10f };
            look.walk = new SpriteClip { frames = CraftPixLibrary.Frames(character, "walk", enemy), fps = 14f };
            look.attack = new SpriteClip { frames = CraftPixLibrary.Frames(character, "attack", enemy), fps = 14f };
            look.hurt = new SpriteClip { frames = CraftPixLibrary.Frames(character, "hurt", enemy), fps = 16f };
            look.grave = CraftPixLibrary.Grave(character, enemy);
            look.facesRight = true;
            EditorUtility.SetDirty(look);
            return look;
        }

        private static UnitCardData UnitCard(string fileName, string character, UnitData unit, int cost, string description)
        {
            var card = LoadOrCreate<UnitCardData>($"{DataFolder}/Cards/{fileName}.asset", c =>
            {
                c.unit = unit;
                c.cost = cost;
            });
            card.displayName = unit.displayName;
            card.description = description;
            card.icon = CraftPixLibrary.Portrait(character); // обрізаний портрет — без порожніх полів кадру
            card.iconScale = 1f;
            card.color = Color.white;
            EditorUtility.SetDirty(card);
            return card;
        }

        /// <summary>
        /// Іконка «Лікування»: зелена куля з м'яким світінням, темний контур і білий хрест —
        /// у тому ж контурному мультяшному стилі, що й решта графіки.
        /// </summary>
        private static Texture2D MakeHealIconTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var outline = new Color(0.06f, 0.16f, 0.08f);
            var light = new Color(0.55f, 1f, 0.55f);
            var dark = new Color(0.12f, 0.55f, 0.2f);
            var glow = new Color(0.45f, 1f, 0.5f);
            float c = size * 0.5f, radius = size * 0.36f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - c, py = y + 0.5f - c;
                float d = Mathf.Sqrt(px * px + py * py);

                // Світіння навколо кулі.
                float glowAlpha = Mathf.Clamp01(1f - (d - radius) / (size * 0.13f)) * 0.55f;
                Color color = new Color(glow.r, glow.g, glow.b, d > radius ? glowAlpha * glowAlpha : 0f);

                // Куля: градієнт згори вниз + відблиск, темний контур.
                float edge = Mathf.Clamp01(radius - d);
                if (d <= radius)
                {
                    float t = Mathf.Clamp01((py + radius) / (2f * radius));
                    Color fill = Color.Lerp(dark, light, t);
                    float highlight = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(px, py), new Vector2(-radius * 0.35f, radius * 0.4f)) / (radius * 0.45f));
                    fill = Color.Lerp(fill, Color.white, highlight * 0.45f);
                    if (d > radius - 9f) fill = outline;
                    color = Color.Lerp(color, new Color(fill.r, fill.g, fill.b, 1f), Mathf.Clamp01(edge + 0.5f));
                }

                // Білий хрест з темним контуром.
                float arm = radius * 0.62f, half = radius * 0.2f;
                bool inCross = (Mathf.Abs(px) <= half && Mathf.Abs(py) <= arm) || (Mathf.Abs(py) <= half && Mathf.Abs(px) <= arm);
                bool inCrossOutline = (Mathf.Abs(px) <= half + 7f && Mathf.Abs(py) <= arm + 7f) || (Mathf.Abs(py) <= half + 7f && Mathf.Abs(px) <= arm + 7f);
                if (inCrossOutline && d < radius - 9f) color = outline;
                if (inCross) color = Color.white;

                texture.SetPixel(x, y, color);
            }
            texture.Apply();
            return texture;
        }

        /// <summary>Стріла: дерев'яне древко, сталевий наконечник і оперення (вістря праворуч).</summary>
        private static Texture2D MakeArrowTexture()
        {
            const int width = 128, height = 24;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0f, 0f, 0f, 0f);
            var outline = new Color(0.12f, 0.08f, 0.05f, 1f);
            var wood = new Color(0.62f, 0.42f, 0.22f, 1f);
            var steel = new Color(0.78f, 0.8f, 0.84f, 1f);
            var feather = new Color(0.92f, 0.9f, 0.82f, 1f);
            int cy = height / 2;

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int dy = Mathf.Abs(y - cy);
                Color c = clear;
                if (x >= 18 && x < 104 && dy <= 2) c = dy == 2 ? outline : wood;                 // древко
                int tip = x - 104;                                                                // наконечник
                if (tip >= 0 && tip < 22 && dy <= (22 - tip) * 7 / 22) c = dy == (22 - tip) * 7 / 22 ? outline : steel;
                if (x >= 2 && x < 26 && dy >= 2 && dy <= 2 + (26 - x) / 3) c = feather;           // оперення
                texture.SetPixel(x, y, c);
            }
            texture.Apply();
            return texture;
        }

        // ---------- Префаби ----------

        private static Projectile BuildProjectilePrefab(string prefabName, Sprite sprite, Color color, float size)
        {
            var root = new GameObject(prefabName);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, sprite.bounds.size.x));

            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = OrderProjectile;
            root.AddComponent<Projectile>();

            return SavePrefab<Projectile>(root, $"{PrefabFolder}/Projectiles/{prefabName}.prefab");
        }

        private static void BuildUnitPrefab()
        {
            var root = new GameObject("Unit");
            root.AddComponent<Health>();
            root.AddComponent<UnitMovement>();
            root.AddComponent<UnitCombat>();
            Unit unit = root.AddComponent<Unit>();

            // Кільце команди під юнітом (колір задається при появі юніта).
            var shadow = new GameObject("TeamRing");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f); // точка опори персонажа — біля ніг
            var shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = Circle;
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.3f);
            SetField(unit, "shadow", shadowRenderer);

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = Circle;
            SetField(unit, "body", bodyRenderer);

            GameObject healthBar = CreateHealthBar(root.transform, root.GetComponent<Health>(),
                new Vector3(0f, 1f, 0f), 0.9f, false, false);
            SetField(unit, "healthBar", healthBar);

            UnitSpriteAnimator spriteAnimator = root.AddComponent<UnitSpriteAnimator>();
            SetField(spriteAnimator, "body", bodyRenderer);

            UnitAnimator animator = root.AddComponent<UnitAnimator>();
            SetField(animator, "bodyPivot", body.transform);
            SetField(animator, "body", bodyRenderer);
            SetField(animator, "shadow", shadowRenderer);

            SavePrefab<Unit>(root, UnitPrefabPath);
        }

        private static T SavePrefab<T>(GameObject root, string path) where T : Component
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<T>();
        }

        private static GameObject CreateHealthBar(Transform parent, Health health, Vector3 offset, float width,
            bool alwaysVisible, bool withLabel)
        {
            var barRoot = new GameObject("HealthBar");
            barRoot.transform.SetParent(parent, false);
            barRoot.transform.localPosition = offset;

            SpriteRenderer background = CreateRect("Background", barRoot.transform, Vector2.zero,
                new Vector2(width + 0.08f, withLabel ? 0.5f : 0.2f), new Color(0f, 0f, 0f, 0.65f), OrderHealthBar);
            SpriteRenderer fill = CreateRect("Fill", barRoot.transform, Vector2.zero,
                new Vector2(width, withLabel ? 0.4f : 0.12f), Color.white, OrderHealthBar + 1);

            HealthBar bar = barRoot.AddComponent<HealthBar>();
            SetField(bar, "health", health);
            SetField(bar, "background", background);
            SetField(bar, "fill", fill);
            SetField(bar, "width", width);
            SetField(bar, "alwaysVisible", alwaysVisible);

            if (withLabel)
            {
                var labelObject = new GameObject("HpLabel");
                labelObject.transform.SetParent(barRoot.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0.02f, 0f);

                var label = labelObject.AddComponent<TextMesh>();
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.font = font;
                label.fontSize = 64;
                label.characterSize = 0.07f;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = Color.white;
                label.text = Mathf.CeilToInt(health.Max).ToString();

                var meshRenderer = labelObject.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = font.material;
                meshRenderer.sortingOrder = OrderHealthBar + 2;

                SetField(bar, "label", label);
            }

            return barRoot;
        }

        // ---------- Сцена ----------

        private static void BuildScene(UnityEngine.SceneManagement.Scene scene, GameData data)
        {
            Unit unitPrefab = AssetDatabase.LoadAssetAtPath<Unit>(UnitPrefabPath);

            Camera camera = CreateCamera();
            CreateGlobalLight();

            var arenaRoot = new GameObject("Arena");
            Arena arena = arenaRoot.AddComponent<Arena>();
            ArenaVisuals.Build(arenaRoot.transform);
            SetField(arena, "leftLane", CreateLane(arenaRoot.transform, LaneSide.Left));
            SetField(arena, "rightLane", CreateLane(arenaRoot.transform, LaneSide.Right));

            var towersRoot = new GameObject("Towers").transform;
            Sprite[] dust = ArtLibrary.SmokeFrames("WhitePuff", "whitePuff", 9);
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                float sign = team == Team.Player ? -1f : 1f;
                CreateFortress(towersRoot, team, data.Fortress, new Vector2(0f, sign * ArenaLayout.FortressY), dust);
                CreateSideTower(towersRoot, team, LaneSide.Left, data.SideTower,
                    new Vector2(-ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), dust);
                CreateSideTower(towersRoot, team, LaneSide.Right, data.SideTower,
                    new Vector2(ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), dust);
            }

            var unitsRoot = new GameObject("Units").transform;

            // --- Системи матчу ---
            var systems = new GameObject("Systems");
            MatchTimer timer = systems.AddComponent<MatchTimer>();
            SetField(timer, "startOnAwake", false); // таймер запускає GameManager після відліку

            GameManager game = systems.AddComponent<GameManager>();
            SetField(game, "timer", timer);

            UnitSpawner spawner = systems.AddComponent<UnitSpawner>();
            SetField(spawner, "unitPrefab", unitPrefab);
            SetField(spawner, "unitsRoot", unitsRoot);

            CardPlayer playerSide = CreateSide("PlayerSide", Team.Player, data.PlayerDeck);
            CardPlayer enemySide = CreateSide("EnemySide", Team.Enemy, data.EnemyDeck);

            // Комп'ютерний противник грає за ворожу сторону.
            AIController ai = enemySide.gameObject.AddComponent<AIController>();
            SetField(ai, "player", enemySide);

            // --- Керування гравця ---
            var inputObject = new GameObject("PlayerInput");
            PlayerInputController input = inputObject.AddComponent<PlayerInputController>();

            SpriteRenderer highlight = CreateRect("PlacementHighlight", inputObject.transform,
                new Vector2(0f, -(ArenaLayout.RiverHalfHeight + ArenaLayout.Height * 0.5f) * 0.5f),
                new Vector2(ArenaLayout.Width, ArenaLayout.Height * 0.5f - ArenaLayout.RiverHalfHeight),
                new Color(1f, 1f, 1f, 0.15f), OrderPlacementHighlight);
            highlight.enabled = false;

            SpriteRenderer cursor = CreateRect("CursorPreview", inputObject.transform, Vector2.zero,
                Vector2.one, new Color(1f, 1f, 1f, 0.35f), OrderCursor);
            cursor.sprite = Circle;
            cursor.enabled = false;

            // --- Звук і ефекти (слухають GameEvents) ---
            CameraShake shake = camera.gameObject.AddComponent<CameraShake>();

            var audioObject = new GameObject("Audio");
            AudioManager audio = audioObject.AddComponent<AudioManager>();
            SetField(audio, "bank", data.Sounds);
            SetField(audio, "game", game);
            SetField(audio, "timer", timer);

            var fxObject = new GameObject("FX");
            FxManager fx = fxObject.AddComponent<FxManager>();
            SetField(fx, "cameraShake", shake);
            SetList(fx, "puffFrames", ArtLibrary.SmokeFrames("WhitePuff", "whitePuff", 9));
            SetField(fx, "hitSpark", ArtLibrary.Particle("star_06"));
            SetField(fx, "ring", ArtLibrary.Particle("circle_02"));

            UIManager ui = UiBuilder.Build(camera, game, timer, playerSide, input);

            SetField(input, "player", playerSide);
            SetField(input, "worldCamera", camera);
            SetField(input, "ui", ui);
            SetField(input, "placementHighlight", highlight);
            SetField(input, "cursorPreview", cursor);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Сторона матчу: енергія + колода + CardPlayer.</summary>
        private static CardPlayer CreateSide(string objectName, Team team, DeckData deck)
        {
            var side = new GameObject(objectName);
            EnergySystem energy = side.AddComponent<EnergySystem>();
            CardSystem cards = side.AddComponent<CardSystem>();
            CardPlayer player = side.AddComponent<CardPlayer>();

            SetField(cards, "deckData", deck);
            SetField(player, "team", team);
            SetField(player, "energy", energy);
            SetField(player, "cards", cards);
            return player;
        }

        private static Camera CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, CameraY, -10f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.11f, 0.09f);

            cameraObject.AddComponent<AudioListener>();
            return camera;
        }

        private static void CreateGlobalLight()
        {
            var lightObject = new GameObject("Global Light 2D");
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.85f; // трохи приглушено, щоб світилася лава
        }

        /// <summary>Дорога: waypoint-и від фортеці гравця до фортеці ворога (вигляд дороги — в ArenaVisuals).</summary>
        private static Lane CreateLane(Transform parent, LaneSide side)
        {
            Vector2[] points = ArenaVisuals.LanePoints(side);

            var laneObject = new GameObject($"Lane_{side}");
            laneObject.transform.SetParent(parent, false);
            Lane lane = laneObject.AddComponent<Lane>();
            SetField(lane, "side", side);

            var waypoints = new List<Object>();
            for (int i = 0; i < points.Length; i++)
            {
                var waypoint = new GameObject($"Waypoint_{i}").transform;
                waypoint.SetParent(laneObject.transform, false);
                waypoint.position = points[i];
                waypoints.Add(waypoint);
            }
            SetList(lane, "waypoints", waypoints.ToArray());
            return lane;
        }

        /// <summary>Спрайт споруди для команди: у гравця — оригінал із зеленим прапором, у ворога — червоний.</summary>
        private static Sprite CastleSprite(int number, Team team) =>
            team == Team.Player ? CraftPixLibrary.Castle(number) : CraftPixLibrary.EnemyVersion($"Castle/castle_{number}.png");

        /// <summary>Захисна башта: кругла вежа з трьома станами (ціла / пошкоджена / руїна).</summary>
        private static void CreateSideTower(Transform parent, Team team, LaneSide lane, TowerData data,
            Vector2 position, Sprite[] dust)
        {
            Tower tower = CreateTowerRoot(parent, $"Tower_{team}_{lane}", team, TowerType.Side, lane, data, position,
                footprint: 2.3f, out Transform root);

            const float baseY = -0.95f; // основа вежі трохи нижче центру споруди
            DamageStateVisual visual = CreatePart(root, "Body", team, 24, 25, 26, new Vector2(0f, baseY), 1.9f, false, position.y + baseY);

            SetFirePoint(tower, root, new Vector2(0f, baseY + 2.9f));
            SetTowerVisuals(tower, new[] { visual }, dust);
            CreateTowerHealthBar(root, tower.GetComponent<Health>(), team, data, 2.0f, topY: baseY + 3.6f, bottomY: baseY - 0.4f);
        }

        /// <summary>Фортеця: надбрамна вежа + дві ділянки стіни, кожна з трьома станами руйнування.</summary>
        private static void CreateFortress(Transform parent, Team team, TowerData data, Vector2 position, Sprite[] dust)
        {
            Tower tower = CreateTowerRoot(parent, $"Fortress_{team}", team, TowerType.Fortress, LaneSide.Left, data, position,
                footprint: 3.6f, out Transform root);

            const float baseY = -1.3f;
            float order = position.y + baseY;
            DamageStateVisual left = CreatePart(root, "WallLeft", team, 33, 34, 35, new Vector2(-2.05f, baseY), 1.45f, false, order + 0.2f);
            DamageStateVisual right = CreatePart(root, "WallRight", team, 33, 34, 35, new Vector2(2.05f, baseY), 1.45f, true, order + 0.2f);
            DamageStateVisual gate = CreatePart(root, "GateTower", team, 21, 22, 23, new Vector2(0f, baseY), 2.05f, false, order);

            SetFirePoint(tower, root, new Vector2(0f, baseY + 3.6f));
            SetTowerVisuals(tower, new[] { gate, left, right }, dust);
            CreateTowerHealthBar(root, tower.GetComponent<Health>(), team, data, 3.0f, topY: baseY + 4.9f, bottomY: baseY - 0.45f);
        }

        private static Tower CreateTowerRoot(Transform parent, string objectName, Team team, TowerType type, LaneSide lane,
            TowerData data, Vector2 position, float footprint, out Transform root)
        {
            var go = new GameObject(objectName);
            root = go.transform;
            root.SetParent(parent, false);
            root.position = position;

            go.AddComponent<Health>();
            Tower tower = go.AddComponent<Tower>();
            SetField(tower, "team", team);
            SetField(tower, "type", type);
            SetField(tower, "lane", lane);
            SetField(tower, "data", data);

            // Майданчик у кольорі команди під спорудою.
            Color teamColor = TeamColors.Get(team);
            SpriteRenderer platform = CreateRect("Platform", root, new Vector2(0f, -0.7f),
                new Vector2(footprint * 1.3f, footprint * 0.7f), new Color(teamColor.r, teamColor.g, teamColor.b, 0.45f),
                OrderTowerPlatform);
            platform.sprite = Circle;
            return tower;
        }

        /// <summary>
        /// Частина споруди: спрайт з точкою опори внизу (ставимо на «основу»), три стани руйнування.
        /// Порядок малювання за висотою основи — юніти позаду споруди малюються під нею, попереду — над нею.
        /// </summary>
        private static DamageStateVisual CreatePart(Transform root, string partName, Team team, int intact, int damaged,
            int ruined, Vector2 basePosition, float scale, bool flipX, float orderY)
        {
            Sprite intactSprite = CastleSprite(intact, team);
            var go = new GameObject(partName);
            go.transform.SetParent(root, false);
            // Спрайти вежі мають точку опори в центрі — піднімаємо на пів висоти, щоб основа стала на basePosition.
            go.transform.localPosition = new Vector3(basePosition.x, basePosition.y + intactSprite.bounds.extents.y * scale, 0f);
            go.transform.localScale = Vector3.one * scale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = intactSprite;
            renderer.flipX = flipX;
            renderer.sortingOrder = 200 - Mathf.RoundToInt(orderY * 5f);

            return new DamageStateVisual
            {
                renderer = renderer,
                intact = intactSprite,
                damaged = CastleSprite(damaged, team),
                ruined = CastleSprite(ruined, team)
            };
        }

        private static void SetFirePoint(Tower tower, Transform root, Vector2 localPosition)
        {
            var firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(root, false);
            firePoint.localPosition = localPosition;
            SetField(tower, "firePoint", firePoint);
        }

        private static void SetTowerVisuals(Tower tower, DamageStateVisual[] visuals, Sprite[] dust)
        {
            var serialized = new SerializedObject(tower);
            SerializedProperty list = serialized.FindProperty("visuals");
            list.arraySize = visuals.Length;
            for (int i = 0; i < visuals.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("renderer").objectReferenceValue = visuals[i].renderer;
                item.FindPropertyRelative("intact").objectReferenceValue = visuals[i].intact;
                item.FindPropertyRelative("damaged").objectReferenceValue = visuals[i].damaged;
                item.FindPropertyRelative("ruined").objectReferenceValue = visuals[i].ruined;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetList(tower, "destroyEffectFrames", dust);
        }

        /// <summary>HP-бар з числом: над ворожими спорудами — зверху, під своїми — знизу (не перекриває поле).</summary>
        private static void CreateTowerHealthBar(Transform root, Health health, Team team, TowerData data, float width,
            float topY, float bottomY)
        {
            health.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius); // щоб підпис одразу показав правильне HP
            float barY = team == Team.Enemy ? topY : bottomY;
            CreateHealthBar(root, health, new Vector3(0f, barY, 0f), width, true, true);
        }

        internal static SpriteRenderer CreateRect(string objectName, Transform parent, Vector2 localPosition,
            Vector2 size, Color color, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Square;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        /// <summary>Спрайт у режимі Tiled: плитка повторюється на заданій площі.</summary>
        internal static SpriteRenderer CreateTiled(string objectName, Transform parent, Sprite tile, Vector2 position,
            Vector2 size, int order, float tileScale = 1f, float rotation = 0f)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = Vector3.one * tileScale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = tile;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size / tileScale;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal static SpriteRenderer CreateSprite(string objectName, Transform parent, Sprite sprite, Vector2 position,
            float scale, int order, bool flipX = false)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * scale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.flipX = flipX;
            return renderer;
        }

        internal static int OrderForestLayer => OrderForest;
        internal static int OrderGroundLayer => OrderGround;
        internal static int OrderRoadLayer => OrderRoad;
        internal static int OrderBankLayer => OrderBank;
        internal static int OrderRiverLayer => OrderRiver;
        internal static int OrderBridgeLayer => OrderBridge;
        internal static int OrderDecorLayer => OrderDecor;
    }
}
