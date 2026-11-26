using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>
    /// Перевірка справжньої сцени Main у режимі гри: юніти ходять, б'ються, башти стріляють.
    /// Гра прискорюється (Time.timeScale), щоб тести йшли швидко.
    /// </summary>
    public class BattlePlayModeTests
    {
        private const string WarriorPath = "Assets/Data/Units/Warrior.asset";
        private UnitData warrior;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return TestScene.Load();
            warrior = TestScene.Load<UnitData>(WarriorPath);
            Assert.IsNotNull(warrior, "Не знайдено " + WarriorPath + " — запустіть Tools → Arcane Towers → Build Scene");
            Time.timeScale = 4f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        private static Tower FindTower(string name) => GameObject.Find(name).GetComponent<Tower>();

        private static int AliveUnits(Team team) =>
            Object.FindObjectsByType<Unit>(FindObjectsSortMode.None).Count(u => u.Team == team && u.Health.IsAlive);

        [UnityTest]
        public IEnumerator Scene_HasThreeBuildingsPerSide_WithCorrectHp()
        {
            Tower[] towers = Object.FindObjectsByType<Tower>(FindObjectsSortMode.None);
            Assert.AreEqual(6, towers.Length);
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                var own = towers.Where(t => t.Team == team).ToArray();
                Assert.AreEqual(1, own.Count(t => t.Type == TowerType.Fortress && Mathf.Approximately(t.Health.Max, 3000f)));
                Assert.AreEqual(2, own.Count(t => t.Type == TowerType.Side && Mathf.Approximately(t.Health.Max, 1500f)));
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator Warrior_WalksLane_AndDamagesEnemySideTower()
        {
            Tower target = FindTower("Tower_Enemy_Left");
            UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-5f, 3f));

            float elapsed = 0f;
            while (elapsed < 20f && target.Health.Current >= target.Health.Max)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.Less(target.Health.Current, target.Health.Max, "Воїн мав дійти до башти й атакувати її");
        }

        [UnityTest]
        public IEnumerator Towers_KillLoneWarrior()
        {
            UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-5f, 3f));

            float elapsed = 0f;
            while (elapsed < 40f && AliveUnits(Team.Player) > 0)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(0, AliveUnits(Team.Player), "Башти мали знищити самотнього воїна");
        }

        [UnityTest]
        public IEnumerator OpposingWarriors_MeetOnBridge_AndFight()
        {
            Unit player = UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-5f, -5f));
            Unit enemy = UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(-5f, 5f));

            float elapsed = 0f;
            bool fought = false;
            while (elapsed < 20f && !fought)
            {
                fought = (player != null && player.Health.Current < player.Health.Max)
                         || (enemy != null && enemy.Health.Current < enemy.Health.Max);
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(fought, "Воїни мали зустрітися й атакувати один одного");
            if (player != null) Assert.Less(Mathf.Abs(player.transform.position.y), 5f, "Бій мав відбутися біля річки");
        }

        [UnityTest]
        public IEnumerator GroundUnit_ChasingAcrossRiver_UsesBridge()
        {
            // Ворог стоїть на іншому березі по центру; воїн має обійти річку через міст, а не перейти воду.
            Unit enemy = UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(-2f, 2.5f));
            enemy.Combat.enabled = false; // ворог стоїть на місці
            Unit player = UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-2f, -2.5f));

            float elapsed = 0f;
            bool crossedWater = false;
            while (elapsed < 10f && player != null && player.transform.position.y < 1.5f)
            {
                Vector2 p = player.transform.position;
                bool inRiver = Mathf.Abs(p.y) < ArenaLayout.RiverHalfHeight - 0.05f;
                bool onBridge = ArenaLayout.BridgeXs.Any(x => Mathf.Abs(p.x - x) <= ArenaLayout.BridgeHalfWidth);
                if (inRiver && !onBridge) crossedWater = true;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(crossedWater, "Наземний юніт не повинен ходити по воді");
        }

        /// <summary>
        /// Знімок бою для візуальної перевірки. Працює, лише якщо задано змінну середовища ARCANE_CAPTURE_DIR.
        /// </summary>
        [UnityTest]
        public IEnumerator Capture_BattleScreenshot()
        {
            string directory = System.Environment.GetEnvironmentVariable("ARCANE_CAPTURE_DIR");
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("ARCANE_CAPTURE_DIR не задано");
                yield break;
            }

            for (int i = 0; i < 3; i++)
            {
                UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-5f + i * 0.3f, -5f));
                UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(-5f + i * 0.3f, 5f));
                UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(5f, 4f + i * 0.5f));
            }

            float elapsed = 0f;
            while (elapsed < 4f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            CameraCapture.SavePng(Camera.main, Path.Combine(directory, "battle.png"));
            CameraCapture.SavePng(Camera.main, Path.Combine(directory, "battle_wide.png"), 1600, 900); // широкий екран (ПК)
        }
    }
}
