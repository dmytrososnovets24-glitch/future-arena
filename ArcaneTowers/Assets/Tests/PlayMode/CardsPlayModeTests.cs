using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>Карти, енергія і особливості кожного типу юнітів та заклинань на справжній сцені.</summary>
    public class CardsPlayModeTests
    {
        private CardPlayer player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            player = Object.FindObjectsByType<CardPlayer>(FindObjectsSortMode.None).First(p => p.Team == Team.Player);
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        private static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }

        private static IEnumerator Wait(float gameSeconds)
        {
            float elapsed = 0f;
            while (elapsed < gameSeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private static int UnitCount(Team team) =>
            Object.FindObjectsByType<Unit>(FindObjectsSortMode.None).Count(u => u.Team == team);

        private int FindSlot(System.Func<CardData, bool> predicate)
        {
            for (int i = 0; i < player.Deck.Hand.Count; i++)
                if (predicate(player.Deck.Hand[i])) return i;
            return -1;
        }

        [UnityTest]
        public IEnumerator PlayUnitCard_SpendsEnergy_SpawnsUnit_CyclesDeck()
        {
            int slot = FindSlot(c => c is UnitCardData && c.cost <= 5);
            Assert.GreaterOrEqual(slot, 0, "У стартовій руці має бути військо вартістю ≤ 5");

            CardData card = player.Deck.Hand[slot];
            CardData expectedReplacement = player.Deck.Next;
            float energyBefore = player.Energy.Current;
            int unitsBefore = UnitCount(Team.Player);

            PlayResult result = player.TryPlay(slot, new Vector2(-5f, -6f));

            Assert.AreEqual(PlayResult.Success, result);
            Assert.AreEqual(energyBefore - card.cost, player.Energy.Current, 0.05f);
            Assert.AreEqual(unitsBefore + ((UnitCardData)card).count, UnitCount(Team.Player));
            Assert.AreSame(expectedReplacement, player.Deck.Hand[slot]);
            Assert.AreSame(card, player.Deck.Queue.Last());
            yield break;
        }

        [UnityTest]
        public IEnumerator UnitCard_OnEnemyHalf_IsRejected()
        {
            int slot = FindSlot(c => c is UnitCardData);
            float energyBefore = player.Energy.Current;

            Assert.AreEqual(PlayResult.InvalidPosition, player.TryPlay(slot, new Vector2(-5f, 6f)));
            Assert.AreEqual(PlayResult.InvalidPosition, player.TryPlay(slot, new Vector2(-5f, 0f)), "У річці теж не можна");
            Assert.AreEqual(energyBefore, player.Energy.Current, 0.05f, "Енергія не витрачається");
            yield break;
        }

        [UnityTest]
        public IEnumerator Card_WithoutEnoughEnergy_IsRejected()
        {
            player.Energy.TrySpend(5); // ~0 енергії
            int slot = FindSlot(c => c.cost >= 3);
            Assert.AreEqual(PlayResult.NotEnoughEnergy, player.TryPlay(slot, new Vector2(-5f, -6f)));
            yield break;
        }

        [UnityTest]
        public IEnumerator Golem_IgnoresUnits_AttacksOnlyBuildings()
        {
            Time.timeScale = 4f;
            var golemData = Load<UnitData>("Assets/Data/Units/Golem.asset");
            var warriorData = Load<UnitData>("Assets/Data/Units/Warrior.asset");

            Unit golem = UnitSpawner.Instance.Spawn(golemData, Team.Player, new Vector2(-5f, 3f));
            Unit enemy = UnitSpawner.Instance.Spawn(warriorData, Team.Enemy, new Vector2(-4f, 4f));
            enemy.Combat.enabled = false; // ворог стоїть поруч, але не б'є

            Tower tower = GameObject.Find("Tower_Enemy_Left").GetComponent<Tower>();
            float elapsed = 0f;
            while (elapsed < 20f && tower.Health.Current >= tower.Health.Max)
            {
                Health target = golem.Combat.Target;
                if (target != null) Assert.AreEqual(UnitLayer.Building, target.Layer, "Голем не повинен цілитися в юнітів");
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.Less(tower.Health.Current, tower.Health.Max, "Голем мав атакувати башту");
            Assert.AreEqual(enemy.Health.Max, enemy.Health.Current, 0.01f, "Голем не б'є воїна");
        }

        [UnityTest]
        public IEnumerator Warrior_CannotHitDrone_ArcherCan()
        {
            Time.timeScale = 4f;
            var droneData = Load<UnitData>("Assets/Data/Units/Drone.asset");
            var warriorData = Load<UnitData>("Assets/Data/Units/Warrior.asset");
            var archerData = Load<UnitData>("Assets/Data/Units/Archer.asset");

            // Дрон висить у центрі (поза радіусами башт) і не рухається.
            Unit drone = UnitSpawner.Instance.Spawn(droneData, Team.Enemy, new Vector2(0f, -3f));
            drone.Combat.enabled = false;

            Unit warrior = UnitSpawner.Instance.Spawn(warriorData, Team.Player, new Vector2(0f, -4f));
            yield return Wait(2f);
            Assert.AreEqual(drone.Health.Max, drone.Health.Current, 0.01f, "Воїн не атакує повітряні цілі");
            Assert.IsTrue(warrior.Combat.Target == null || warrior.Combat.Target.Layer != UnitLayer.Air);

            UnitSpawner.Instance.Spawn(archerData, Team.Player, new Vector2(0f, -5f));
            yield return Wait(3f);
            Assert.Less(drone.Health.Current, drone.Health.Max, "Лучник має збивати дрон");
        }

        [UnityTest]
        public IEnumerator Fireball_DamagesGroupOfEnemies()
        {
            var fireball = Load<FireballCardData>("Assets/Data/Cards/Fireball.asset");
            var warriorData = Load<UnitData>("Assets/Data/Units/Warrior.asset");

            var enemies = new Unit[3];
            for (int i = 0; i < 3; i++)
            {
                enemies[i] = UnitSpawner.Instance.Spawn(warriorData, Team.Enemy, new Vector2(-1f + i, 4f));
                enemies[i].Combat.enabled = false;
            }

            fireball.Play(new Vector2(0f, 4f), Team.Player);
            yield return Wait(fireball.travelTime + 0.2f);

            foreach (Unit enemy in enemies)
                Assert.AreEqual(enemy.Health.Max - fireball.damage, enemy.Health.Current, 1f);
        }

        [UnityTest]
        public IEnumerator Heal_RestoresAlliesHp()
        {
            var heal = Load<HealCardData>("Assets/Data/Cards/Heal.asset");
            var golemData = Load<UnitData>("Assets/Data/Units/Golem.asset");

            Unit ally = UnitSpawner.Instance.Spawn(golemData, Team.Player, new Vector2(0f, -5f));
            ally.Combat.enabled = false;
            ally.Health.TakeDamage(1000f);
            float damaged = ally.Health.Current;

            heal.Play(ally.transform.position, Team.Player);
            yield return Wait(heal.duration + 0.3f);

            Assert.AreEqual(damaged + heal.totalHeal, ally.Health.Current, 1f);
        }
    }
}
