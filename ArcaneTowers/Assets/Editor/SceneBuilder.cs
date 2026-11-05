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
            public UnitData Warrior, Mage, Golem, FireSpirit;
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

            AssetDatabase.SaveAssets();
            Debug.Log("[Arcane Towers] Сцену зібрано: " + ScenePath);
        }

        // ---------- Дані ----------

        private static GameData CreateGameData()
        {
            var data = new GameData();

            // Снаряди: білі частинки Kenney, підфарбовані під кожного стрільця.
            Projectile towerBolt = BuildProjectilePrefab("TowerBolt", ArtLibrary.Particle("star_06"), new Color(1f, 0.9f, 0.45f), 0.55f);
            Projectile mageBolt = BuildProjectilePrefab("MageBolt", ArtLibrary.Particle("magic_04"), new Color(0.55f, 0.85f, 1f), 0.7f);
            Projectile spiritBolt = BuildProjectilePrefab("SpiritBolt", ArtLibrary.Particle("flame_05"), new Color(1f, 0.6f, 0.2f), 0.5f);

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
                tower.projectilePrefab = towerBolt;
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
            data.Mage = LoadOrCreate<UnitData>($"{DataFolder}/Units/Mage.asset", d =>
            {
                d.maxHp = 320f; d.bodyRadius = 0.35f;
                d.damage = 60f; d.attackInterval = 1f; d.attackRange = 5f; d.detectRange = 6f;
                d.moveSpeed = 1.2f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.All; // і наземні, і повітряні
                d.projectileSpeed = 12f;
            });
            data.Golem = LoadOrCreate<UnitData>($"{DataFolder}/Units/Golem.asset", d =>
            {
                d.maxHp = 2600f; d.bodyRadius = 0.65f;
                d.damage = 160f; d.attackInterval = 1.6f; d.attackRange = 1f; d.detectRange = 7f;
                d.moveSpeed = 0.7f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Buildings; // лише будівлі
            });
            data.FireSpirit = LoadOrCreate<UnitData>($"{DataFolder}/Units/FireSpirit.asset", d =>
            {
                d.maxHp = 380f; d.bodyRadius = 0.35f;
                d.damage = 75f; d.attackInterval = 0.9f; d.attackRange = 2.5f; d.detectRange = 5.5f;
                d.moveSpeed = 1.8f;
                d.layer = UnitLayer.Air; // літає: воїни й голем його не атакують
                d.targets = TargetMask.Ground | TargetMask.Buildings;
                d.projectileSpeed = 12f;
            });

            // --- Юніти: вигляд (сині фігурки — гравець, червоні — ворог) ---
            SetUnitLook(data.Warrior, "Воїн", ArtLibrary.Unit(4), ArtLibrary.Unit(10), Color.white, 0f, 3f, null);
            SetUnitLook(data.Mage, "Маг", ArtLibrary.Unit(2), ArtLibrary.Unit(8), Color.white, 0f, 3f, mageBolt);
            SetUnitLook(data.Golem, "Голем", ArtLibrary.Environment(8), null, new Color(0.85f, 0.85f, 0.9f), 0.2f, 2.6f, null);
            SetUnitLook(data.FireSpirit, "Вогняний дух", ArtLibrary.Environment(20), null, Color.white, 0.3f, 1.8f, spiritBolt);

            // --- Карти ---
            var warriorCard = UnitCard("Warrior", data.Warrior, 3, 2.2f, "Лицар зі щитом: ближній бій, середні HP. Б'є наземні цілі й споруди.");
            var mageCard = UnitCard("Mage", data.Mage, 3, 2.2f, "Атакує магією здалеку. Б'є наземні та повітряні цілі.");
            var golemCard = UnitCard("Golem", data.Golem, 5, 1.6f, "Кам'яний велетень: дуже міцний, атакує лише споруди.");
            var spiritCard = UnitCard("FireSpirit", data.FireSpirit, 4, 1.9f, "Літає, мало HP. Воїни й голем його не дістають.");

            var fireball = LoadOrCreate<FireballCardData>($"{DataFolder}/Cards/Fireball.asset", c =>
            {
                c.cost = 4;
                c.radius = 2.5f; c.damage = 420f; c.buildingDamageFactor = 0.35f; c.travelTime = 0.6f;
            });
            fireball.displayName = "Вогняна куля";
            fireball.description = "Шкода по області. По спорудах — 35 %.";
            fireball.icon = ArtLibrary.Particle("star_09");
            fireball.iconScale = 1.3f;
            fireball.color = new Color(1f, 0.6f, 0.15f);
            fireball.effectSprite = ArtLibrary.Particle("circle_05");
            fireball.effectColor = new Color(1f, 0.6f, 0.25f);
            fireball.explosionFrames = ArtLibrary.SmokeFrames("Explosion", "explosion", 9);
            EditorUtility.SetDirty(fireball);

            var heal = LoadOrCreate<HealCardData>($"{DataFolder}/Cards/Heal.asset", c =>
            {
                c.cost = 3;
                c.radius = 3f; c.totalHeal = 450f; c.duration = 3f; c.tickInterval = 0.5f;
            });
            heal.displayName = "Лікування";
            heal.description = "Відновлює HP своїм військам у зоні протягом 3 с.";
            heal.icon = ArtLibrary.Particle("symbol_01");
            heal.iconScale = 1.6f;
            heal.color = new Color(0.45f, 1f, 0.55f);
            heal.effectSprite = ArtLibrary.Particle("circle_03");
            heal.effectColor = new Color(0.45f, 1f, 0.55f, 0.6f);
            EditorUtility.SetDirty(heal);

            data.Sounds = CreateSoundBank();

            // --- Колоди (6 карт: 4 війська + 2 заклинання) ---
            var allCards = new List<CardData> { warriorCard, mageCard, golemCard, spiritCard, fireball, heal };
            data.PlayerDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/PlayerDeck.asset", d => d.cards = new List<CardData>(allCards));
            data.EnemyDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/EnemyDeck.asset", d => d.cards = new List<CardData>(allCards));

            return data;
        }

        private static void SetUnitLook(UnitData unit, string displayName, Sprite sprite, Sprite enemySprite,
            Color color, float teamTint, float scale, Projectile projectile)
        {
            unit.displayName = displayName;
            unit.sprite = sprite;
            unit.enemySprite = enemySprite;
            unit.color = color;
            unit.teamTint = teamTint;
            unit.visualScale = scale;
            unit.projectilePrefab = projectile;
            EditorUtility.SetDirty(unit);
        }

        private static UnitCardData UnitCard(string fileName, UnitData unit, int cost, float iconScale, string description)
        {
            var card = LoadOrCreate<UnitCardData>($"{DataFolder}/Cards/{fileName}.asset", c =>
            {
                c.unit = unit;
                c.cost = cost;
            });
            card.displayName = unit.displayName;
            card.description = description;
            card.icon = unit.sprite;
            card.iconScale = iconScale;
            card.color = Color.Lerp(unit.color, TeamColors.Player, unit.teamTint);
            EditorUtility.SetDirty(card);
            return card;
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
            shadow.transform.localPosition = new Vector3(0f, -0.3f, 0f);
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
                var fortressLook = new TowerLook
                {
                    Sprite = team == Team.Player ? ArtLibrary.BlueStructure(6) : ArtLibrary.Structure(6),
                    Ruin = ArtLibrary.Environment(10),
                    Scale = 4.1f,
                    VisualOffsetY = -0.85f, // замок на полотні зміщений угору — центруємо
                    Footprint = 3.6f,
                    Dust = dust
                };
                var towerLook = new TowerLook
                {
                    Sprite = team == Team.Player ? ArtLibrary.BlueStructure(1) : ArtLibrary.Structure(1),
                    Ruin = ArtLibrary.Environment(9),
                    Scale = 4.2f,
                    VisualOffsetY = 0.7f, // вежа на полотні зміщена вниз — центруємо
                    Footprint = 2.4f,
                    Dust = dust
                };

                CreateTower(towersRoot, team, TowerType.Fortress, LaneSide.Left, data.Fortress,
                    new Vector2(0f, sign * ArenaLayout.FortressY), fortressLook);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Left, data.SideTower,
                    new Vector2(-ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), towerLook);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Right, data.SideTower,
                    new Vector2(ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), towerLook);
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
            camera.backgroundColor = new Color(0.12f, 0.3f, 0.17f);

            cameraObject.AddComponent<AudioListener>();
            return camera;
        }

        private static void CreateGlobalLight()
        {
            var lightObject = new GameObject("Global Light 2D");
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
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

        /// <summary>Як виглядає споруда.</summary>
        private struct TowerLook
        {
            public Sprite Sprite;
            public Sprite Ruin;
            public float Scale;
            public float VisualOffsetY;
            public float Footprint;
            public Sprite[] Dust;
        }

        private static void CreateTower(Transform parent, Team team, TowerType type, LaneSide lane,
            TowerData data, Vector2 position, TowerLook look)
        {
            string towerName = type == TowerType.Fortress ? $"Fortress_{team}" : $"Tower_{team}_{lane}";
            var root = new GameObject(towerName);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            Health health = root.AddComponent<Health>();
            Tower tower = root.AddComponent<Tower>();

            // Майданчик у кольорі команди під спорудою.
            Color teamColor = TeamColors.Get(team);
            SpriteRenderer platform = CreateRect("Platform", root.transform, Vector2.zero,
                new Vector2(look.Footprint * 1.25f, look.Footprint * 0.9f),
                new Color(teamColor.r, teamColor.g, teamColor.b, 0.4f), OrderTowerPlatform);
            platform.sprite = Circle;

            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(root.transform, false);
            bodyObject.transform.localPosition = new Vector3(0f, look.VisualOffsetY, 0f);
            bodyObject.transform.localScale = Vector3.one * look.Scale;
            var body = bodyObject.AddComponent<SpriteRenderer>();
            body.sprite = look.Sprite;
            body.sortingOrder = OrderBuilding;

            var firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(root.transform, false);
            firePoint.localPosition = new Vector3(0f, look.Footprint * 0.3f, 0f);

            SetField(tower, "team", team);
            SetField(tower, "type", type);
            SetField(tower, "lane", lane);
            SetField(tower, "data", data);
            SetField(tower, "body", body);
            SetField(tower, "firePoint", firePoint);
            SetField(tower, "ruinSprite", look.Ruin);
            SetList(tower, "destroyEffectFrames", look.Dust);

            // HP-бар з числом: над ворожими спорудами — зверху, над своїми — знизу (щоб не перекривати поле).
            float barY = team == Team.Enemy ? look.Footprint * 0.5f + 0.55f : -(look.Footprint * 0.5f + 0.45f);
            health.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius); // щоб підпис одразу показав правильне HP
            CreateHealthBar(root.transform, health, new Vector3(0f, barY, 0f), look.Footprint * 0.85f, true, true);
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
