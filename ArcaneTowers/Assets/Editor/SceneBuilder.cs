using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збирає ігрову сцену Main.unity однією командою: меню Tools → Arcane Towers → Build Scene.
    /// Дані створює GameDataBuilder, префаби — PrefabBuilder, інтерфейс — UiBuilder; тут — усе розставляється по сцені.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ArenaPrefab = "Assets/Prefabs/Arena/Arena3D.prefab";

        [MenuItem("Tools/Arcane Towers/Build Scene")]
        public static void BuildAll()
        {
            // Сцену створюємо ПЕРШОЮ: NewScene вивантажує ассети з пам'яті,
            // і посилання на щойно створені дані стали б порожніми.
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSetup.Apply();

            GameDataBuilder.GameData data = GameDataBuilder.Create();
            AssetDatabase.SaveAssets();
            BuildScene(data);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Arcane Towers] Сцену зібрано: " + ScenePath);
        }

        private static void BuildScene(GameDataBuilder.GameData data)
        {
            var lighting = new GameObject("Lighting").transform;
            RenderSetup.CreateLighting(lighting);
            CameraRig cameraRig = CreateCamera(Object.FindFirstObjectByType<ArenaLook>());

            // --- Арена: правила (дороги) і вигляд ---
            var arenaRoot = new GameObject("Arena");
            Arena arena = arenaRoot.AddComponent<Arena>();
            SetField(arena, "leftLane", CreateLane(arenaRoot.transform, LaneSide.Left));
            SetField(arena, "rightLane", CreateLane(arenaRoot.transform, LaneSide.Right));
            CreateArenaView(arenaRoot.transform);
            CreateMood(arenaRoot);

            var towersRoot = new GameObject("Towers").transform;
            TowerView[] fortress = PrefabBuilder.TowerViews(TowerType.Fortress), side = PrefabBuilder.TowerViews(TowerType.Side);
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                int t = team == Team.Player ? 0 : 1;
                float sign = team == Team.Player ? -1f : 1f;
                CreateTower(towersRoot, $"Fortress_{team}", team, TowerType.Fortress, LaneSide.Left, data.Fortress, fortress[t], new Vector2(0f, sign * ArenaLayout.FortressY));
                CreateTower(towersRoot, $"Tower_{team}_Left", team, TowerType.Side, LaneSide.Left, data.SideTower, side[t], new Vector2(-ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY));
                CreateTower(towersRoot, $"Tower_{team}_Right", team, TowerType.Side, LaneSide.Right, data.SideTower, side[t], new Vector2(ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY));
            }
            var unitsRoot = new GameObject("Units").transform;

            // --- Системи матчу ---
            var systems = new GameObject("Systems");
            MatchTimer timer = systems.AddComponent<MatchTimer>();
            SetField(timer, "startOnAwake", false); // таймер запускає GameManager після відліку
            GameManager game = systems.AddComponent<GameManager>();
            SetField(game, "timer", timer);
            UnitSpawner spawner = systems.AddComponent<UnitSpawner>();
            SetField(spawner, "unitPrefab", PrefabBuilder.Unit());
            SetField(spawner, "unitsRoot", unitsRoot);

            CardPlayer playerSide = CreateSide("PlayerSide", Team.Player, data.PlayerDeck);
            CardPlayer enemySide = CreateSide("EnemySide", Team.Enemy, data.EnemyDeck);
            AIController ai = enemySide.gameObject.AddComponent<AIController>(); // комп'ютер грає за ворожу сторону
            SetField(ai, "player", enemySide);

            // --- Ефекти й звук (слухають GameEvents) ---
            Fx fx = FxAssets.Create(null);
            fx.gameObject.AddComponent<DamageNumbers>();
            AudioManager audio = new GameObject("Audio").AddComponent<AudioManager>();
            SetField(audio, "bank", data.Sounds);
            SetField(audio, "game", game);
            SetField(audio, "timer", timer);
            SetField(new GameObject("Ambience").AddComponent<Ambience>(), "bank", data.Sounds);
            systems.AddComponent<GraphicsQuality>();

            // --- Керування й інтерфейс ---
            var inputObject = new GameObject("PlayerInput");
            PlayerInputController input = inputObject.AddComponent<PlayerInputController>();
            UIManager ui = UiBuilder.Build(cameraRig, game, timer, playerSide, input, out ResponsiveLayout layout, out Transform canvas);
            MenuStage stage = HangarModel.CreateStage(cameraRig);
            Button gear = MenuBuilder.Build(canvas, layout, game, stage, data.PlayerDeck.cards);
            WindowBuilder.BuildResult(canvas, layout, game);
            WindowBuilder.BuildSettings(canvas, layout, game, gear);
            UiBuilder.BuildDoors(canvas); // стулки — поверх усього
            MatchCamera director = cameraRig.gameObject.AddComponent<MatchCamera>();
            SetField(director, "game", game);
            SetField(director, "rig", cameraRig);
            SetField(director, "stage", stage);
            SetField(input, "player", playerSide);
            SetField(input, "cameraRig", cameraRig);
            SetField(input, "ui", ui);
            SetField(input, "guide", PrefabBuilder.PlacementGuide(inputObject.transform));
        }

        private static CameraRig CreateCamera(ArenaLook look)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.05f, 0.09f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            // Геометрію згладжує MSAA 4x, а краї яскравих ламп, де його замало, — ще й SMAA.
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            go.AddComponent<AudioListener>();
            CameraRig rig = go.AddComponent<CameraRig>();
            SetField(rig, "look", look);
            rig.Apply(16f / 9f, true);
            return rig;
        }

        // ---------- Арена ----------

        private static void CreateArenaView(Transform parent)
        {
            GameObject model = ArenaModel.Build("Assets/Art/Models/Arena");
            GameObject prefab = ModelBuilder.SavePrefab(model, ArenaPrefab);
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        /// <summary>Світло від річки й обох кристалів, прискорення неону в останню хвилину, радість глядачів.</summary>
        private static void CreateMood(GameObject arena)
        {
            var root = new GameObject("Lights").transform;
            root.SetParent(arena.transform, false);
            float[] xs = { -8.2f, -2.4f, 2.4f, 8.2f };
            var river = new Light[xs.Length];
            for (int i = 0; i < xs.Length; i++) river[i] = PointLight("River" + i, root, new Vector2(xs[i], 0f), 1.1f, new Color(0.55f, 0.35f, 1f), 3.4f, 5.5f);
            PointLight("CrystalPlayer", root, new Vector2(0f, -ArenaLayout.FortressY), 4.6f, TeamColors.Player, 9f, 7.5f);
            PointLight("CrystalEnemy", root, new Vector2(0f, ArenaLayout.FortressY), 4.6f, TeamColors.Enemy, 9f, 7.5f);

            ArenaMood mood = arena.AddComponent<ArenaMood>();
            SetList(mood, "riverLights", river);
        }

        private static Light PointLight(string name, Transform parent, Vector2 position, float height, Color color, float intensity, float range)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = Field.Point(position, height);
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>Дорога: точки шляху від фортеці гравця до фортеці ворога. Усі — на вільному місці перед спорудами й мостами.</summary>
        private static Lane CreateLane(Transform parent, LaneSide side)
        {
            float x = side == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            const float fortress = ArenaLayout.FortressY - 3.4f, tower = ArenaLayout.SideTowerY - 3.3f, bank = ArenaLayout.RiverHalfHeight + 0.7f;
            Vector2[] points =
            {
                new Vector2(0f, -fortress), new Vector2(x, -tower), new Vector2(x, -bank),
                new Vector2(x, bank), new Vector2(x, tower), new Vector2(0f, fortress)
            };

            Lane lane = new GameObject($"Lane_{side}").AddComponent<Lane>();
            lane.transform.SetParent(parent, false);
            SetField(lane, "side", side);
            var waypoints = new Object[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Transform waypoint = new GameObject($"Waypoint_{i}").transform;
                waypoint.SetParent(lane.transform, false);
                waypoint.position = points[i];
                waypoints[i] = waypoint;
            }
            SetList(lane, "waypoints", waypoints);
            return lane;
        }

        // ---------- Башти й сторони ----------

        private static void CreateTower(Transform parent, string name, Team team, TowerType type, LaneSide lane, TowerData data,
            TowerView viewPrefab, Vector2 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Health health = go.AddComponent<Health>();
            health.Setup(team, UnitLayer.Building, data.maxHp, data.bodyRadius); // щоб підпис одразу показав правильне HP

            var view = (TowerView)PrefabUtility.InstantiatePrefab(viewPrefab, go.transform);
            view.name = "View"; // щоб пошук за іменем знаходив саму вежу, а не її модель
            view.transform.SetPositionAndRotation(position, Field.Facing(team == Team.Player ? Vector2.up : Vector2.down));

            Tower tower = go.AddComponent<Tower>();
            SetField(tower, "team", team);
            SetField(tower, "type", type);
            SetField(tower, "lane", lane);
            SetField(tower, "data", data);
            SetField(tower, "view", view);

            bool fortress = type == TowerType.Fortress;
            PrefabBuilder.AddHealthBar(go.transform, health, view.Height + (fortress ? 0.75f : 0.55f),
                fortress ? new Vector2(3.4f, 0.36f) : new Vector2(2.3f, 0.32f), fortress ? 500f : 300f, true);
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
    }
}
