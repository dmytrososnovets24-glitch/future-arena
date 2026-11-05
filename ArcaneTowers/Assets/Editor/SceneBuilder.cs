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
    /// Створює тимчасові спрайти, ассети даних (якщо їх ще немає), префаби, арену, дороги й башти.
    /// Сцену можна перезібрати будь-коли — ассети з балансом при цьому не перезаписуються.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ArtFolder = "Assets/Art/Placeholder";
        private const string DataFolder = "Assets/Data";
        private const string PrefabFolder = "Assets/Prefabs";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        // Порядок малювання шарів (чим більше, тим вище).
        private const int OrderBackground = -20;
        private const int OrderGround = -15;
        private const int OrderRoad = -12;
        private const int OrderRiver = -10;
        private const int OrderBridge = -8;
        private const int OrderBuilding = 0;
        private const int OrderProjectile = 500;
        private const int OrderHealthBar = 600;

        private static Sprite square;
        private static Sprite circle;

        [MenuItem("Tools/Arcane Towers/Build Scene")]
        public static void BuildAll()
        {
            square = SaveSprite($"{ArtFolder}/Square.png", MakeSquareTexture(64), 64);
            circle = SaveSprite($"{ArtFolder}/Circle.png", MakeCircleTexture(128), 128);

            Projectile towerBolt = BuildProjectilePrefab("TowerBolt", new Color(1f, 0.85f, 0.4f), 0.35f);

            TowerData fortressData = LoadOrCreate<TowerData>($"{DataFolder}/Towers/Fortress.asset", d =>
            {
                d.maxHp = 3000f; d.bodyRadius = 1.5f;
                d.attackRange = 7.5f; d.damage = 80f; d.attackInterval = 1f; d.projectileSpeed = 14f;
            });
            TowerData sideTowerData = LoadOrCreate<TowerData>($"{DataFolder}/Towers/SideTower.asset", d =>
            {
                d.maxHp = 1500f; d.bodyRadius = 1f;
                d.attackRange = 7f; d.damage = 55f; d.attackInterval = 0.8f; d.projectileSpeed = 14f;
            });
            foreach (TowerData data in new[] { fortressData, sideTowerData })
            {
                if (data.projectilePrefab == null) data.projectilePrefab = towerBolt;
                EditorUtility.SetDirty(data);
            }

            UnitData warrior = LoadOrCreate<UnitData>($"{DataFolder}/Units/Warrior.asset", d =>
            {
                d.displayName = "Воїн";
                d.maxHp = 750f; d.bodyRadius = 0.4f;
                d.damage = 95f; d.attackInterval = 1.1f; d.attackRange = 0.9f; d.detectRange = 5.5f;
                d.moveSpeed = 1.3f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Ground | TargetMask.Buildings;
                d.color = new Color(0.85f, 0.85f, 0.85f);
                d.visualScale = 0.8f;
            });
            if (warrior.sprite == null) warrior.sprite = circle;
            EditorUtility.SetDirty(warrior);

            BuildUnitPrefab();

            BuildScene(fortressData, sideTowerData, warrior);

            AssetDatabase.SaveAssets();
            Debug.Log("[Arcane Towers] Сцену зібрано: " + ScenePath);
        }

        // ---------- Префаби ----------

        private static Projectile BuildProjectilePrefab(string prefabName, Color color, float size)
        {
            var root = new GameObject(prefabName);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = color;
            renderer.sortingOrder = OrderProjectile;
            root.transform.localScale = Vector3.one * size;
            root.AddComponent<Projectile>();

            return SavePrefab<Projectile>(root, $"{PrefabFolder}/Projectiles/{prefabName}.prefab");
        }

        private const string UnitPrefabPath = PrefabFolder + "/Units/Unit.prefab";

        private static void BuildUnitPrefab()
        {
            var root = new GameObject("Unit");
            root.AddComponent<Health>();
            root.AddComponent<UnitMovement>();
            root.AddComponent<UnitCombat>();
            Unit unit = root.AddComponent<Unit>();

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = circle;
            SetField(unit, "body", bodyRenderer);

            CreateHealthBar(root.transform, root.GetComponent<Health>(), new Vector3(0f, 0.65f, 0f), 0.9f, false);

            SavePrefab<Unit>(root, UnitPrefabPath);
        }

        private static T SavePrefab<T>(GameObject root, string path) where T : Component
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<T>();
        }

        private static void CreateHealthBar(Transform parent, Health health, Vector3 offset, float width, bool alwaysVisible)
        {
            var barRoot = new GameObject("HealthBar");
            barRoot.transform.SetParent(parent, false);
            barRoot.transform.localPosition = offset;

            SpriteRenderer background = CreateRect("Background", barRoot.transform, Vector2.zero,
                new Vector2(width + 0.08f, 0.2f), new Color(0f, 0f, 0f, 0.65f), OrderHealthBar);
            SpriteRenderer fill = CreateRect("Fill", barRoot.transform, Vector2.zero,
                new Vector2(width, 0.12f), Color.white, OrderHealthBar + 1);

            HealthBar bar = barRoot.AddComponent<HealthBar>();
            SetField(bar, "health", health);
            SetField(bar, "background", background);
            SetField(bar, "fill", fill);
            SetField(bar, "width", width);
            SetField(bar, "alwaysVisible", alwaysVisible);
        }

        // ---------- Сцена ----------

        private static void BuildScene(TowerData fortressData, TowerData sideTowerData, UnitData warrior)
        {
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene вивантажує невикористані ассети, тому префаб завантажуємо вже після неї.
            Unit unitPrefab = AssetDatabase.LoadAssetAtPath<Unit>(UnitPrefabPath);

            CreateCamera();
            CreateGlobalLight();

            var arenaRoot = new GameObject("Arena");
            Arena arena = arenaRoot.AddComponent<Arena>();
            CreateArenaVisuals(arenaRoot.transform);

            Lane leftLane = CreateLane(arenaRoot.transform, LaneSide.Left);
            Lane rightLane = CreateLane(arenaRoot.transform, LaneSide.Right);
            SetField(arena, "leftLane", leftLane);
            SetField(arena, "rightLane", rightLane);

            var towersRoot = new GameObject("Towers").transform;
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                float sign = team == Team.Player ? -1f : 1f;
                CreateTower(towersRoot, team, TowerType.Fortress, LaneSide.Left, fortressData,
                    new Vector2(0f, sign * ArenaLayout.FortressY), 3.2f);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Left, sideTowerData,
                    new Vector2(-ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), 2.2f);
                CreateTower(towersRoot, team, TowerType.Side, LaneSide.Right, sideTowerData,
                    new Vector2(ArenaLayout.LaneX, sign * ArenaLayout.SideTowerY), 2.2f);
            }

            var unitsRoot = new GameObject("Units").transform;

            var systems = new GameObject("Systems");
            UnitSpawner spawner = systems.AddComponent<UnitSpawner>();
            SetField(spawner, "unitPrefab", unitPrefab);
            SetField(spawner, "unitsRoot", unitsRoot);

            DebugSpawner debugSpawner = systems.AddComponent<DebugSpawner>();
            SetField(debugSpawner, "unit", warrior);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = ArenaLayout.Height * 0.5f + 1f; // уся арена + невеликий відступ
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.14f);

            cameraObject.AddComponent<AudioListener>();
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
                joint.sprite = circle;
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
            crown.sprite = circle;

            SetField(tower, "team", team);
            SetField(tower, "type", type);
            SetField(tower, "lane", lane);
            SetField(tower, "data", data);
            SetField(tower, "body", body);
            SetField(tower, "firePoint", crown.transform);

            CreateHealthBar(root.transform, health, new Vector3(0f, size * 0.5f + 0.45f, 0f), size, true);
        }

        private static SpriteRenderer CreateRect(string objectName, Transform parent, Vector2 localPosition,
            Vector2 size, Color color, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
