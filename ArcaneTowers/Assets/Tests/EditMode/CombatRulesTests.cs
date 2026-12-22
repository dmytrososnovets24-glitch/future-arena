using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    /// <summary>Перевірка базових правил бою без запуску гри.</summary>
    public class CombatRulesTests
    {
        private GameObject temp;

        [TearDown]
        public void TearDown()
        {
            if (temp != null) Object.DestroyImmediate(temp);
        }

        private Health CreateTarget(Team team, UnitLayer layer, Vector2 position, float hp = 100f, float radius = 0.5f)
        {
            if (temp == null) temp = new GameObject("TestRoot");
            var go = new GameObject($"{team}_{layer}");
            go.transform.SetParent(temp.transform);
            go.transform.position = position;
            var health = go.AddComponent<Health>();
            health.Setup(team, layer, hp, radius);
            TargetRegistry.Register(health); // у EditMode OnEnable не викликається автоматично
            return health;
        }

        [Test]
        public void TargetMask_Warrior_HitsGroundAndBuildings_NotAir()
        {
            var warrior = TargetMask.Ground | TargetMask.Buildings;
            Assert.IsTrue(warrior.Allows(UnitLayer.Ground));
            Assert.IsTrue(warrior.Allows(UnitLayer.Building));
            Assert.IsFalse(warrior.Allows(UnitLayer.Air));
        }

        [Test]
        public void TargetMask_BuildingsOnly_IgnoresUnits()
        {
            var golem = TargetMask.Buildings;
            Assert.IsFalse(golem.Allows(UnitLayer.Ground));
            Assert.IsFalse(golem.Allows(UnitLayer.Air));
            Assert.IsTrue(golem.Allows(UnitLayer.Building));
        }

        [Test]
        public void Health_TakeDamage_ClampsAtZero_AndDiesOnce()
        {
            Health health = CreateTarget(Team.Enemy, UnitLayer.Ground, Vector2.zero, 100f);
            int deaths = 0;
            health.Died += _ => deaths++;

            health.TakeDamage(60f);
            Assert.AreEqual(40f, health.Current, 0.001f);

            health.TakeDamage(100f);
            health.TakeDamage(100f);
            Assert.AreEqual(0f, health.Current);
            Assert.IsFalse(health.IsAlive);
            Assert.AreEqual(1, deaths);
        }

        [Test]
        public void Health_Heal_DoesNotExceedMax()
        {
            Health health = CreateTarget(Team.Player, UnitLayer.Ground, Vector2.zero, 100f);
            health.TakeDamage(30f);
            health.Heal(500f);
            Assert.AreEqual(100f, health.Current, 0.001f);
        }

        [Test]
        public void FindClosest_RespectsTeamMaskAndDistance()
        {
            Health ally = CreateTarget(Team.Player, UnitLayer.Ground, new Vector2(1f, 0f));
            Health enemyAir = CreateTarget(Team.Enemy, UnitLayer.Air, new Vector2(1.5f, 0f));
            Health enemyFar = CreateTarget(Team.Enemy, UnitLayer.Ground, new Vector2(4f, 0f));
            Health enemyNear = CreateTarget(Team.Enemy, UnitLayer.Ground, new Vector2(2f, 0f));
            Health enemyOutOfRange = CreateTarget(Team.Enemy, UnitLayer.Ground, new Vector2(20f, 0f));

            Health found = TargetRegistry.FindClosest(Vector2.zero, Team.Enemy,
                TargetMask.Ground | TargetMask.Buildings, 5f);
            Assert.AreSame(enemyNear, found, "Має бути найближчий наземний ворог");

            Health foundAir = TargetRegistry.FindClosest(Vector2.zero, Team.Enemy, TargetMask.All, 5f);
            Assert.AreSame(enemyAir, foundAir, "Штурмовик і башта бачать і повітряні цілі");

            Assert.IsNull(TargetRegistry.FindClosest(new Vector2(-30f, 0f), Team.Enemy, TargetMask.All, 5f));

            foreach (var h in new[] { ally, enemyAir, enemyFar, enemyNear, enemyOutOfRange })
                TargetRegistry.Unregister(h);
        }

        [Test]
        public void FindClosest_SkipsDeadTargets()
        {
            Health dead = CreateTarget(Team.Enemy, UnitLayer.Ground, new Vector2(1f, 0f));
            Health alive = CreateTarget(Team.Enemy, UnitLayer.Ground, new Vector2(3f, 0f));
            dead.TakeDamage(1000f);

            Assert.AreSame(alive, TargetRegistry.FindClosest(Vector2.zero, Team.Enemy, TargetMask.Ground, 5f));
            TargetRegistry.Unregister(alive);
        }

        [Test]
        public void Lane_NextWaypoint_DependsOnTeamDirection()
        {
            temp = new GameObject("TestRoot");
            var lane = temp.AddComponent<Lane>();
            var points = new Object[4];
            float[] ys = { -10f, -2f, 2f, 10f };
            for (int i = 0; i < ys.Length; i++)
            {
                var wp = new GameObject($"WP{i}").transform;
                wp.SetParent(temp.transform);
                wp.position = new Vector2(-5f, ys[i]);
                points[i] = wp;
            }

            var so = new SerializedObject(lane);
            var list = so.FindProperty("waypoints");
            list.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // Гравець на y = -5 іде вгору: наступна точка — y = -2 (індекс 1).
            int playerIndex = lane.FindNextWaypointIndex(new Vector2(-5f, -5f), Team.Player);
            Assert.AreEqual(-2f, lane.GetWaypoint(playerIndex, Team.Player).y, 0.001f);

            // Ворог на y = 5 іде вниз: наступна точка — y = 2.
            int enemyIndex = lane.FindNextWaypointIndex(new Vector2(-5f, 5f), Team.Enemy);
            Assert.AreEqual(2f, lane.GetWaypoint(enemyIndex, Team.Enemy).y, 0.001f);
        }
    }
}
