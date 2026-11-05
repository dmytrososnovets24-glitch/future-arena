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
    /// Створює тимчасові спрайти, ассети даних (якщо їх ще немає), префаби, арену, башти, системи та UI.
    /// Сцену можна перезібрати будь-коли — ассети з балансом при цьому не перезаписуються.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ArtFolder = "Assets/Art/Placeholder";
        private const string DataFolder = "Assets/Data";
        private const string PrefabFolder = "Assets/Prefabs";
        private const string UnitPrefabPath = PrefabFolder + "/Units/Unit.prefab";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        // Порядок малювання шарів (чим більше, тим вище).
        private const int OrderBackground = -20;
        private const int OrderGround = -15;
        private const int OrderRoad = -12;
        private const int OrderRiver = -10;
        private const int OrderBridge = -8;
        private const int OrderPlacementHighlight = -5;
        private const int OrderBuilding = 0;
        private const int OrderCursor = 450;
        private const int OrderProjectile = 500;
        private const int OrderHealthBar = 600;

        // Камера: уся арена + місце під панель карт знизу.
        private const float CameraSize = 22f;
        private const float CameraY = -3.5f;

        internal static Sprite Square { get; private set; }
        internal static Sprite Circle { get; private set; }
        private static Sprite triangle;
        private static Sprite diamond;

        /// <summary>Усі ассети даних, потрібні сцені.</summary>
        private class GameData
        {
            public TowerData Fortress, SideTower;
            public UnitData Warrior, Archer, Golem, Drone;
            public DeckData PlayerDeck, EnemyDeck;
        }

        [MenuItem("Tools/Arcane Towers/Build Scene")]
        public static void BuildAll()
        {
            // Сцену створюємо ПЕРШОЮ: NewScene вивантажує ассети з пам'яті,
            // і посилання на щойно створені дані стали б порожніми.
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateSprites();
            GameData data = CreateGameData();
            BuildUnitPrefab();
            AssetDatabase.SaveAssets();

            BuildScene(scene, data);

            AssetDatabase.SaveAssets();
            Debug.Log("[Arcane Towers] Сцену зібрано: " + ScenePath);
        }

        // ---------- Спрайти й дані ----------

        private static void CreateSprites()
        {
            Square = SaveSprite($"{ArtFolder}/Square.png", MakeSquareTexture(64), 64);
            Circle = SaveSprite($"{ArtFolder}/Circle.png", MakeCircleTexture(128), 128);
            triangle = SaveSprite($"{ArtFolder}/Triangle.png", MakeTriangleTexture(128), 128);
            diamond = SaveSprite($"{ArtFolder}/Diamond.png", MakeDiamondTexture(128), 128);
        }

        private static GameData CreateGameData()
        {
            var data = new GameData();

            Projectile towerBolt = BuildProjectilePrefab("TowerBolt", Circle, new Color(1f, 0.85f, 0.4f), new Vector2(0.35f, 0.35f));
            Projectile arrow = BuildProjectilePrefab("Arrow", Square, new Color(0.95f, 0.9f, 0.75f), new Vector2(0.55f, 0.1f));
            Projectile droneBolt = BuildProjectilePrefab("DroneBolt", Circle, new Color(0.6f, 1f, 1f), new Vector2(0.25f, 0.25f));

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
                if (tower.projectilePrefab == null) tower.projectilePrefab = towerBolt;
                EditorUtility.SetDirty(tower);
            }

            // --- Юніти (розділ 6 завдання) ---
            data.Warrior = LoadOrCreate<UnitData>($"{DataFolder}/Units/Warrior.asset", d =>
            {
                d.displayName = "Воїн";
                d.maxHp = 750f; d.bodyRadius = 0.4f;
                d.damage = 95f; d.attackInterval = 1.1f; d.attackRange = 0.9f; d.detectRange = 5.5f;
                d.moveSpeed = 1.3f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Ground | TargetMask.Buildings; // повітряних не б'є
                d.color = new Color(0.85f, 0.85f, 0.85f); d.visualScale = 0.8f;
            });
            data.Archer = LoadOrCreate<UnitData>($"{DataFolder}/Units/Archer.asset", d =>
            {
                d.displayName = "Лучник";
                d.maxHp = 320f; d.bodyRadius = 0.35f;
                d.damage = 60f; d.attackInterval = 1f; d.attackRange = 5f; d.detectRange = 6f;
                d.moveSpeed = 1.2f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.All; // і наземні, і повітряні
                d.projectileSpeed = 12f;
                d.color = new Color(0.55f, 0.95f, 0.55f); d.visualScale = 0.75f;
            });
            data.Golem = LoadOrCreate<UnitData>($"{DataFolder}/Units/Golem.asset", d =>
            {
                d.displayName = "Голем";
                d.maxHp = 2600f; d.bodyRadius = 0.65f;
                d.damage = 160f; d.attackInterval = 1.6f; d.attackRange = 1f; d.detectRange = 7f;
                d.moveSpeed = 0.7f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Buildings; // лише будівлі
                d.color = new Color(0.65f, 0.5f, 0.35f); d.visualScale = 1.3f;
            });
            data.Drone = LoadOrCreate<UnitData>($"{DataFolder}/Units/Drone.asset", d =>
            {
                d.displayName = "Дрон";
                d.maxHp = 380f; d.bodyRadius = 0.35f;
                d.damage = 75f; d.attackInterval = 0.9f; d.attackRange = 2.5f; d.detectRange = 5.5f;
                d.moveSpeed = 1.8f;
                d.layer = UnitLayer.Air; // літає: воїни й голем його не атакують
                d.targets = TargetMask.Ground | TargetMask.Buildings;
                d.projectileSpeed = 12f;
                d.color = new Color(0.4f, 0.95f, 1f); d.visualScale = 0.8f;
            });

            AssignIfMissing(data.Warrior, Circle, null);
            AssignIfMissing(data.Archer, triangle, arrow);
            AssignIfMissing(data.Golem, Square, null);
            AssignIfMissing(data.Drone, diamond, droneBolt);

            // --- Карти ---
            var warriorCard = UnitCard("Warrior", data.Warrior, 3, "Ближній бій, середні HP. Атакує наземні цілі й споруди.");
            var archerCard = UnitCard("Archer", data.Archer, 3, "Стріляє здалеку. Б'є наземні та повітряні цілі.");
            var golemCard = UnitCard("Golem", data.Golem, 5, "Дуже міцний. Атакує лише споруди.");
            var droneCard = UnitCard("Drone", data.Drone, 4, "Літає, мало HP. Воїни й голем його не дістають.");

            var fireball = LoadOrCreate<FireballCardData>($"{DataFolder}/Cards/Fireball.asset", c =>
            {
                c.displayName = "Вогняна куля"; c.cost = 4;
                c.description = "Шкода по області. По спорудах — 35 %.";
                c.radius = 2.5f; c.damage = 420f; c.buildingDamageFactor = 0.35f; c.travelTime = 0.6f;
                c.color = new Color(1f, 0.55f, 0.2f);
                c.effectColor = new Color(1f, 0.5f, 0.15f, 0.85f);
            });
            var heal = LoadOrCreate<HealCardData>($"{DataFolder}/Cards/Heal.asset", c =>
            {
                c.displayName = "Лікування"; c.cost = 3;
                c.description = "Відновлює HP своїм військам у зоні протягом 3 с.";
                c.radius = 3f; c.totalHeal = 450f; c.duration = 3f; c.tickInterval = 0.5f;
                c.color = new Color(0.45f, 1f, 0.55f);
                c.effectColor = new Color(0.4f, 1f, 0.5f, 0.3f);
            });
            foreach (SpellCardData spell in new SpellCardData[] { fireball, heal })
            {
                if (spell.icon == null) spell.icon = Circle;
                if (spell.effectSprite == null) spell.effectSprite = Circle;
                EditorUtility.SetDirty(spell);
            }

            // --- Колоди (6 карт: 4 війська + 2 заклинання) ---
            var allCards = new List<CardData> { warriorCard, archerCard, golemCard, droneCard, fireball, heal };
            data.PlayerDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/PlayerDeck.asset", d => d.cards = new List<CardData>(allCards));
            data.EnemyDeck = LoadOrCreate<DeckData>($"{DataFolder}/Decks/EnemyDeck.asset", d => d.cards = new List<CardData>(allCards));

            return data;
        }

        private static void AssignIfMissing(UnitData unit, Sprite sprite, Projectile projectile)
        {
            if (unit.sprite == null) unit.sprite = sprite;
            if (unit.projectilePrefab == null && projectile != null) unit.projectilePrefab = projectile;
            EditorUtility.SetDirty(unit);
        }

        private static UnitCardData UnitCard(string fileName, UnitData unit, int cost, string description)
        {
            var card = LoadOrCreate<UnitCardData>($"{DataFolder}/Cards/{fileName}.asset", c =>
            {
                c.displayName = unit.displayName;
                c.unit = unit;
                c.cost = cost;
                c.description = description;
                c.color = unit.color;
            });
            if (card.icon == null) card.icon = unit.sprite;
            EditorUtility.SetDirty(card);
            return card;
        }

        // ---------- Префаби ----------

        private static Projectile BuildProjectilePrefab(string prefabName, Sprite sprite, Color color, Vector2 size)
        {
            var root = new GameObject(prefabName);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(size.x, size.y, 1f);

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

            // Тінь під юнітом (для повітряних — помітно нижче за сам юніт).
            var shadow = new GameObject("Shadow");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, -0.25f, 0f);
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
                new Vector3(0f, 0.85f, 0f), 0.9f, false, false);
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
            CreateArenaVisuals(arenaRoot.transform);
            SetField(arena, "leftLane", CreateLane(arenaRoot.transform, LaneSide.Left));
            SetField(arena, "rightLane", CreateLane(arenaRoot.transform, LaneSide.Right));

            var towersRoot = new GameObject("Towers").transform;
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                float sign = team == Team.Player ? -1f : 1f;
                CreateTower(towersRoot, team, TowerType.Fortress, LaneSide.Left, data.Fortress,
                    new Vector2(0f, sign * ArenaLayout.FortressY), 3.2f);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Left, data.SideTower,
                    new Vector2(-ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), 2.2f);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Right, data.SideTower,
                    new Vector2(ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), 2.2f);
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
                new Color(1f, 1f, 1f, 0.12f), OrderPlacementHighlight);
            highlight.enabled = false;

            SpriteRenderer cursor = CreateRect("CursorPreview", inputObject.transform, Vector2.zero,
                Vector2.one, new Color(1f, 1f, 1f, 0.35f), OrderCursor);
            cursor.sprite = Circle;
            cursor.enabled = false;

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
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.14f);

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

        private static void CreateArenaVisuals(Transform parent)
        {
            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(parent, false);

            CreateRect("Border", visuals, Vector2.zero,
                new Vector2(ArenaLayout.Width + 0.8f, ArenaLayout.Height + 0.8f), new Color(0.22f, 0.18f, 0.14f), OrderBackground);
            CreateRect("Ground_Player", visuals, new Vector2(0f, -ArenaLayout.Height * 0.25f),
                new Vector2(ArenaLayout.Width, ArenaLayout.Height * 0.5f), new Color(0.33f, 0.56f, 0.32f), OrderGround);
            CreateRect("Ground_Enemy", visuals, new Vector2(0f, ArenaLayout.Height * 0.25f),
                new Vector2(ArenaLayout.Width, ArenaLayout.Height * 0.5f), new Color(0.30f, 0.52f, 0.30f), OrderGround);
            CreateRect("River", visuals, Vector2.zero,
                new Vector2(ArenaLayout.Width, ArenaLayout.RiverHalfHeight * 2f), new Color(0.25f, 0.52f, 0.86f), OrderRiver);

            foreach (float x in ArenaLayout.BridgeXs)
            {
                CreateRect($"Bridge_{(x < 0 ? "Left" : "Right")}", visuals, new Vector2(x, 0f),
                    new Vector2(ArenaLayout.BridgeHalfWidth * 2f, ArenaLayout.RiverHalfHeight * 2f + 0.6f),
                    new Color(0.55f, 0.38f, 0.22f), OrderBridge);
            }
        }

        /// <summary>Створює дорогу: waypoint-и від фортеці гравця до фортеці ворога + смуга дороги між ними.</summary>
        private static Lane CreateLane(Transform parent, LaneSide side)
        {
            float x = side == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float bank = ArenaLayout.RiverHalfHeight + 0.5f;
            var points = new[]
            {
                new Vector2(0f, -ArenaLayout.FortressY),
                new Vector2(x, -ArenaLayout.SideTowerY),
                new Vector2(x, -bank),
                new Vector2(x, bank),
                new Vector2(x, ArenaLayout.SideTowerY),
                new Vector2(0f, ArenaLayout.FortressY),
            };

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

            // Смуга дороги між сусідніми точками + «латки» на поворотах.
            var roadColor = new Color(0.78f, 0.68f, 0.48f);
            const float roadWidth = 1.6f;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = points[i - 1];
                Vector2 b = points[i];
                Vector2 delta = b - a;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                SpriteRenderer segment = CreateRect($"Road_{i}", laneObject.transform, (a + b) * 0.5f,
                    new Vector2(delta.magnitude, roadWidth), roadColor, OrderRoad);
                segment.transform.rotation = Quaternion.Euler(0f, 0f, angle);

                SpriteRenderer joint = CreateRect($"RoadJoint_{i}", laneObject.transform, a,
                    new Vector2(roadWidth, roadWidth), roadColor, OrderRoad);
                joint.sprite = Circle;
            }

            return lane;
        }

        private static void CreateTower(Transform parent, Team team, TowerType type, LaneSide lane,
            TowerData data, Vector2 position, float size)
        {
            string towerName = type == TowerType.Fortress ? $"Fortress_{team}" : $"Tower_{team}_{lane}";
            var root = new GameObject(towerName);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            Health health = root.AddComponent<Health>();
            Tower tower = root.AddComponent<Tower>();

            Color teamColor = TeamColors.Get(team);
            SpriteRenderer body = CreateRect("Body", root.transform, Vector2.zero,
                new Vector2(size, size), Color.Lerp(teamColor, Color.gray, 0.35f), OrderBuilding);
            SpriteRenderer crown = CreateRect("Crown", root.transform, Vector2.zero,
                Vector2.one * size * 0.55f, Color.Lerp(teamColor, Color.white, 0.35f), OrderBuilding + 1);
            crown.sprite = Circle;

            SetField(tower, "team", team);
            SetField(tower, "type", type);
            SetField(tower, "lane", lane);
            SetField(tower, "data", data);
            SetField(tower, "body", body);
            SetField(tower, "firePoint", crown.transform);

            // HP-бар з числом: над ворожими спорудами — зверху, над своїми — знизу (щоб не перекривати поле).
            float barY = team == Team.Enemy ? size * 0.5f + 0.5f : -(size * 0.5f + 0.5f);
            Health hp = health;
            hp.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius); // щоб підпис одразу показав правильне HP
            CreateHealthBar(root.transform, hp, new Vector3(0f, barY, 0f), size, true, true);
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
    }
}
