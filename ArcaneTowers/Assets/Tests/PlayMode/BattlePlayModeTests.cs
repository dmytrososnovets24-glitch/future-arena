using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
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
        private const string MechPath = "Assets/Data/Units/Treant.asset";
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

        private static bool IsOnWater(Vector2 point) =>
            Mathf.Abs(point.y) < ArenaLayout.RiverHalfHeight - 0.05f
            && !ArenaLayout.BridgeXs.Any(x => Mathf.Abs(point.x - x) <= ArenaLayout.BridgeHalfWidth + 0.01f);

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

            Assert.Less(target.Health.Current, target.Health.Max, "Ніндзя мав дійти до башти й атакувати її");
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

            Assert.AreEqual(0, AliveUnits(Team.Player), "Башти мали знищити самотнього ніндзя");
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

            Assert.IsTrue(fought, "Ніндзя мали зустрітися й атакувати один одного");
            if (player != null) Assert.Less(Mathf.Abs(player.transform.position.y), 5f, "Бій мав відбутися біля річки");
        }

        [UnityTest]
        public IEnumerator GroundUnit_ChasingAcrossRiver_UsesBridge()
        {
            // Ворог стоїть на іншому березі по центру; ніндзя має обійти річку через міст, а не перейти воду.
            Unit enemy = UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(-2f, 2.5f));
            enemy.Combat.enabled = false; // ворог стоїть на місці
            Unit player = UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-2f, -2.5f));

            float elapsed = 0f;
            bool crossedWater = false;
            while (elapsed < 10f && player != null && player.transform.position.y < 1.5f)
            {
                Vector2 p = player.transform.position;
                if (IsOnWater(p)) crossedWater = true;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(crossedWater, "Наземний юніт не повинен ходити по воді");
        }

        /// <summary>Мехи б'ють лише споруди й на мосту не зупиняються: мають розминутися, а не впертися лобами.</summary>
        [UnityTest]
        public IEnumerator OpposingMechs_OnBridge_PassEachOther()
        {
            UnitData mech = TestScene.Load<UnitData>(MechPath);
            Unit ours = UnitSpawner.Instance.Spawn(mech, Team.Player, new Vector2(5f, -1.8f));
            Unit theirs = UnitSpawner.Instance.Spawn(mech, Team.Enemy, new Vector2(5f, 1.8f));

            yield return TestScene.Wait(8f);

            Assert.Greater(ours.transform.position.y, 1f, "Синій Мех мав перейти міст");
            Assert.Less(theirs.transform.position.y, -1f, "Червоний Мех мав перейти міст");
        }

        /// <summary>Піхота сходить з дороги Меха: він проходить стільки ж, як без перешкод, і в річку ніхто не падає.</summary>
        [UnityTest]
        public IEnumerator Infantry_StepsAside_AndDoesNotSlowMech()
        {
            UnitData mech = TestScene.Load<UnitData>(MechPath);
            Unit free = UnitSpawner.Instance.Spawn(mech, Team.Player, new Vector2(-5f, -2f));
            Unit attacked = UnitSpawner.Instance.Spawn(mech, Team.Player, new Vector2(5f, -2f));
            Unit[] infantry =
            {
                UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(5f, 0.2f)),
                UnitSpawner.Instance.Spawn(warrior, Team.Enemy, new Vector2(5f, 1.4f))
            };

            bool fellIntoWater = false;
            float elapsed = 0f;
            while (elapsed < 4f)
            {
                fellIntoWater |= infantry.Any(unit => unit != null && IsOnWater(unit.transform.position));
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.Less(attacked.Health.Current, attacked.Health.Max, "Ніндзя мали атакувати Меха");
            Assert.AreEqual(free.transform.position.y, attacked.transform.position.y, 0.05f, "Піхота не має гальмувати Меха");
            Assert.IsFalse(fellIntoWater, "Мех не повинен зіштовхувати піхоту в річку");
        }

        /// <summary>Юніт, поставлений за своєю баштою, обходить її, а не йде крізь стіни.</summary>
        [UnityTest]
        public IEnumerator UnitBehindOwnTower_WalksAroundIt()
        {
            Health tower = FindTower("Tower_Player_Right").Health;
            foreach (string path in new[] { WarriorPath, MechPath })
            {
                Unit unit = UnitSpawner.Instance.Spawn(TestScene.Load<UnitData>(path), Team.Player, new Vector2(5f, -13f));
                float nearest = float.MaxValue;
                for (float t = 0f; t < 20f && unit.transform.position.y < -6.5f; t += Time.deltaTime)
                {
                    nearest = Mathf.Min(nearest, Vector2.Distance(unit.transform.position, tower.Position) - tower.Radius);
                    yield return null;
                }

                Assert.GreaterOrEqual(unit.transform.position.y, -6.5f, unit.name + " мав вийти з-за башти");
                Assert.Greater(nearest, unit.Health.Radius * 0.6f, unit.name + " не має проходити крізь башту");
            }
        }

        /// <summary>Гурт біля однієї башти: кожен знаходить собі місце й б'є, і ніхто не стоїть у сусідові.</summary>
        [UnityTest]
        public IEnumerator Attackers_SpreadAroundTower()
        {
            foreach (Tower each in Object.FindObjectsByType<Tower>(FindObjectsSortMode.None)) each.enabled = false; // не відстрілюються
            Health tower = FindTower("Tower_Enemy_Left").Health;
            UnitData mech = TestScene.Load<UnitData>(MechPath), trooper = TestScene.Load<UnitData>("Assets/Data/Units/Archer.asset");
            var group = new List<Unit>();
            for (int i = 0; i < 2; i++) group.Add(UnitSpawner.Instance.Spawn(mech, Team.Player, new Vector2(-5f, 2f + i * 3f)));
            for (int i = 0; i < 4; i++) group.Add(UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(-6.5f + i, 1.8f)));
            for (int i = 0; i < 2; i++) group.Add(UnitSpawner.Instance.Spawn(trooper, Team.Player, new Vector2(-6f + i * 2f, 1.8f)));

            // Останнім треба обійти Мехів, що вже стали перед баштою, — це займає близько 16 с.
            bool everyoneAttacks = false;
            for (float t = 0f; t < 30f && !everyoneAttacks; t += Time.deltaTime)
            {
                tower.Heal(9999f);
                yield return null;
                everyoneAttacks = group.All(unit => unit.Combat.State == UnitState.Attacking);
            }

            Assert.IsTrue(everyoneAttacks, "Кожен мав знайти собі місце біля башти");
            for (int i = 0; i < group.Count; i++)
                for (int j = i + 1; j < group.Count; j++)
                {
                    float room = group[i].Health.Radius + group[j].Health.Radius;
                    Assert.Greater(Vector2.Distance(group[i].Health.Position, group[j].Health.Position), room * 0.85f, $"{group[i].name} стоїть у {group[j].name}");
                }
        }

        /// <summary>Де б не поставили юніта, він опиняється на вільному місці: не в споруді, не в стіні й не в річці.</summary>
        [UnityTest]
        public IEnumerator SpawnedUnit_StandsOnFreeGround()
        {
            Health[] buildings = Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).Select(t => t.Health).ToArray();
            Vector2[] points = { new Vector2(5f, -9.5f), new Vector2(0f, -13f), new Vector2(0f, -16f), new Vector2(8.9f, -15.9f), new Vector2(0f, -1.1f), new Vector2(6.6f, -10.5f) };
            foreach (float radius in new[] { warrior.bodyRadius, TestScene.Load<UnitData>(MechPath).bodyRadius })
                foreach (Vector2 point in points)
                {
                    Vector2 spot = Arena.FreeSpot(point, radius);
                    Assert.AreEqual(0f, Vector2.Distance(spot, ArenaLayout.KeepInside(spot, radius)), 0.001f, $"{point}: юніт опинився в стіні");
                    Assert.IsFalse(IsOnWater(spot), $"{point}: юніт опинився в річці");
                    foreach (Health building in buildings)
                        Assert.GreaterOrEqual(Vector2.Distance(spot, building.Position), building.Radius + radius - 0.01f, $"{point}: юніт опинився в споруді");
                }
            yield break;
        }

        /// <summary>Дрон не обходить споруди, а перелітає їх зверху.</summary>
        [UnityTest]
        public IEnumerator Drone_FliesOverTower()
        {
            Tower tower = FindTower("Tower_Player_Right");
            Unit drone = UnitSpawner.Instance.Spawn(TestScene.Load<UnitData>("Assets/Data/Units/Sorceress.asset"), Team.Player, new Vector2(5f, -13.5f));
            float heightOverTower = 0f;
            for (float t = 0f; t < 10f && drone.transform.position.y < -6.5f; t += Time.deltaTime)
            {
                if (Vector2.Distance(drone.transform.position, tower.transform.position) < 0.8f)
                    heightOverTower = Mathf.Max(heightOverTower, drone.View.AimHeight);
                yield return null;
            }
            Assert.Greater(heightOverTower, tower.View.Height, "Дрон мав пролетіти над баштою");
        }

        /// <summary>
        /// Удар одразу по гурту: кожне число видно окремо. На широкому й вертикальному екрані, посеред поля й під самою
        /// верхньою панеллю, де всі числа зупиняються на одній висоті.
        /// </summary>
        [UnityTest]
        public IEnumerator DamageNumbers_DoNotCoverEachOther()
        {
            Time.timeScale = 1f;
            UnitData[] types = new[] { "Treant", "Sorceress", "Warrior", "Archer", "Warrior" }
                .Select(file => TestScene.Load<UnitData>($"Assets/Data/Units/{file}.asset")).ToArray();
            foreach (float aspect in new[] { 16f / 9f, 9f / 16f })
            {
                ResponsiveLayout.Instance.ForcedAspect = aspect;
                foreach (Vector2 place in new[] { new Vector2(5f, -4f), new Vector2(-7f, -4f), new Vector2(-3.5f, 14f) })
                {
                    yield return null;
                    Unit[] group = types.Select((type, i) => UnitSpawner.Instance.Spawn(type, Team.Player, place + Vector2.right * (i * 0.3f))).ToArray();
                    foreach (Unit unit in group)
                    {
                        unit.Health.TakeDamage(200f);
                        unit.Health.TakeDamage(60f);
                    }
                    yield return new WaitForSecondsRealtime(0.4f);

                    Rect[] numbers = Object.FindObjectsByType<FloatingNumber>(FindObjectsSortMode.None).Select(OnScreen).ToArray();
                    Assert.GreaterOrEqual(numbers.Length, 10);
                    for (int i = 0; i < numbers.Length; i++)
                        for (int j = 0; j < i; j++)
                            Assert.IsFalse(numbers[i].Overlaps(numbers[j]), $"Числа налазять одне на одне: екран {aspect:0.00}, місце {place}");

                    foreach (Unit unit in group) unit.Health.TakeDamage(9999f);
                    yield return new WaitForSecondsRealtime(1f); // числа згасли
                }
            }
        }

        /// <summary>Прямокутник, який цифри займають на екрані, у частках екрана (у рядку тексту вони — середні 60 % висоти).</summary>
        private static Rect OnScreen(FloatingNumber number)
        {
            MeshRenderer text = number.GetComponentInChildren<MeshRenderer>();
            Vector2 min = CameraRig.Instance.Camera.WorldToViewportPoint(text.transform.TransformPoint(text.localBounds.min));
            Vector2 max = CameraRig.Instance.Camera.WorldToViewportPoint(text.transform.TransformPoint(text.localBounds.max));
            float padding = (max.y - min.y) * 0.2f;
            return Rect.MinMaxRect(min.x, min.y + padding, max.x, max.y - padding);
        }

        /// <summary>Загиблий юніт розлітається на окремі деталі, а не падає цілим тілом.</summary>
        [UnityTest]
        public IEnumerator DeadUnit_ShattersIntoSeparateParts()
        {
            foreach (string file in new[] { "Warrior", "Archer", "Sorceress", "Treant" })
            {
                UnitData data = TestScene.Load<UnitData>($"Assets/Data/Units/{file}.asset");
                Unit unit = UnitSpawner.Instance.Spawn(data, Team.Player, new Vector2(-5f, -5f));
                yield return TestScene.Wait(1f);

                MeshRenderer[] parts = unit.View.GetComponentsInChildren<MeshRenderer>();
                unit.Health.TakeDamage(99999f);
                for (float t = 0f; t < 4f && parts[0].GetComponent<Debris>() == null; t += Time.deltaTime) yield return null;

                // Один гвинт збитого дрона лишається у своєму кільці, усі інші деталі летять окремо.
                int separate = parts.Count(part => part != null && part.GetComponent<Debris>() != null);
                Assert.GreaterOrEqual(separate, parts.Length - 1, data.displayName + " мав розсипатися на деталі");
            }
        }

        /// <summary>Велика сутичка: 80 юнітів хвилями, удари з орбіти, загибелі — і жодного зауваження в журналі Unity.</summary>
        [UnityTest]
        public IEnumerator BigBattle_LeavesLogClean()
        {
            UnitData[] units = new[] { "Warrior", "Archer", "Sorceress", "Treant" }
                .Select(file => TestScene.Load<UnitData>($"Assets/Data/Units/{file}.asset")).ToArray();
            CardData strike = TestScene.Load<CardData>("Assets/Data/Cards/Fireball.asset");

            var messages = new List<string>();
            Application.LogCallback listen = (text, _, type) => messages.Add($"{type}: {text}");
            Application.logMessageReceived += listen;
            try
            {
                for (int wave = 0; wave < 10; wave++)
                {
                    foreach (UnitData unit in units)
                    {
                        UnitSpawner.Instance.Spawn(unit, Team.Player, new Vector2(Random.Range(-8f, 8f), Random.Range(-9f, -2f)));
                        UnitSpawner.Instance.Spawn(unit, Team.Enemy, new Vector2(Random.Range(-8f, 8f), Random.Range(2f, 9f)));
                    }
                    strike.Play(new Vector2(Random.Range(-6f, 6f), Random.Range(-3f, 3f)), wave % 2 == 0 ? Team.Player : Team.Enemy);
                    yield return TestScene.Wait(1.5f);
                }
            }
            finally
            {
                Application.logMessageReceived -= listen;
            }

            Assert.IsEmpty(messages, string.Join("\n", messages));
        }
    }
}
