using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>Перебіг матчу: відлік, перемога/поразка, кінець за часом, Restart, ШІ.</summary>
    public class MatchPlayModeTests
    {
        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        private static Tower FindTower(string name) => GameObject.Find(name).GetComponent<Tower>();

        [UnityTest]
        public IEnumerator Countdown_BlocksCards_ThenMatchStarts()
        {
            yield return TestScene.Load();
            GameManager game = GameManager.Instance;
            CardPlayer player = TestScene.Side(Team.Player);

            Assert.AreEqual(MatchState.Countdown, game.State);
            Assert.AreEqual(PlayResult.MatchNotRunning, player.TryPlay(0, new Vector2(-5f, -6f)));

            yield return TestScene.Wait(3.2f);
            Assert.AreEqual(MatchState.Playing, game.State);
            Assert.IsTrue(MatchTimer.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator EnemyFortressDestroyed_PlayerWins_Immediately()
        {
            yield return TestScene.Load(startMatch: true);
            FindTower("Fortress_Enemy").Health.TakeDamage(100000f);
            yield return null;

            Assert.AreEqual(MatchState.Ended, GameManager.Instance.State);
            Assert.AreEqual(MatchOutcome.PlayerWin, GameManager.Instance.Result.Outcome);
            Assert.AreEqual(MatchEndReason.FortressDestroyed, GameManager.Instance.Result.Reason);
            Assert.IsFalse(MatchTimer.Instance.IsRunning);
        }

        /// <summary>Поки фортеця вибухає у сповільненні, юніти ще б'ються, але рахунок уже не змінюється.</summary>
        [UnityTest]
        public IEnumerator AfterMatchEnds_ScoreStaysTheSame()
        {
            yield return TestScene.Load(startMatch: true);
            FindTower("Fortress_Enemy").Health.TakeDamage(100000f);
            FindTower("Tower_Enemy_Left").Health.TakeDamage(100000f);
            yield return null;

            Assert.IsTrue(FindTower("Tower_Enemy_Left").Health.IsAlive);
            Assert.AreEqual(1, GameManager.Instance.Result.DestroyedByPlayer);
        }

        [UnityTest]
        public IEnumerator PlayerFortressDestroyed_EnemyWins()
        {
            yield return TestScene.Load(startMatch: true);
            FindTower("Fortress_Player").Health.TakeDamage(100000f);
            yield return null;

            Assert.AreEqual(MatchOutcome.EnemyWin, GameManager.Instance.Result.Outcome);
        }

        [UnityTest]
        public IEnumerator TimeUp_MoreTowersDestroyed_Wins()
        {
            yield return TestScene.Load(startMatch: true);
            FindTower("Tower_Enemy_Left").Health.TakeDamage(100000f);
            // У гравця менше HP, але він знищив більше башт — це важливіше.
            FindTower("Fortress_Player").Health.TakeDamage(2500f);

            MatchTimer.Instance.SetRemaining(0.05f);
            yield return TestScene.Wait(0.2f);

            Assert.AreEqual(MatchState.Ended, GameManager.Instance.State);
            Assert.AreEqual(MatchEndReason.TimeUp, GameManager.Instance.Result.Reason);
            Assert.AreEqual(MatchOutcome.PlayerWin, GameManager.Instance.Result.Outcome);
        }

        [UnityTest]
        public IEnumerator TimeUp_NothingDestroyed_IsDraw()
        {
            yield return TestScene.Load(startMatch: true);
            MatchTimer.Instance.SetRemaining(0.05f);
            yield return TestScene.Wait(0.2f);

            Assert.AreEqual(MatchOutcome.Draw, GameManager.Instance.Result.Outcome);
        }

        [UnityTest]
        public IEnumerator Restart_ReloadsFreshMatch()
        {
            yield return TestScene.Load(startMatch: true);
            FindTower("Fortress_Enemy").Health.TakeDamage(100000f);
            yield return new WaitForSecondsRealtime(0.3f);

            GameManager.Instance.Restart();
            yield return null;
            yield return null;

            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(MatchState.Countdown, GameManager.Instance.State);
            Assert.IsTrue(FindTower("Fortress_Enemy").Health.IsAlive);
            Assert.AreEqual(5f, TestScene.Side(Team.Player).Energy.Current, 0.01f);
            Assert.Greater(CameraRig.Instance.Camera.fieldOfView, 5f, "камера має одразу дивитися на поле");
        }

        [UnityTest]
        public IEnumerator EnemyAI_PlaysCards_ByTheSameRules()
        {
            yield return TestScene.Load(disableAi: false, startMatch: true);
            Time.timeScale = 4f;

            int enemyCardsPlayed = 0;
            int invalidPlacements = 0;
            void OnCardPlayed(Team team, CardData card, Vector2 position)
            {
                if (team != Team.Enemy) return;
                enemyCardsPlayed++;
                if (!card.CanPlaceAt(position, Team.Enemy)) invalidPlacements++;
            }

            GameEvents.CardPlayed += OnCardPlayed;
            yield return TestScene.Wait(20f); // покращений ШІ іноді накопичує енергію — даємо час
            GameEvents.CardPlayed -= OnCardPlayed;

            Assert.Greater(enemyCardsPlayed, 1, "ШІ має регулярно грати карти");
            Assert.AreEqual(0, invalidPlacements, "ШІ грає лише в дозволені місця");
            Assert.LessOrEqual(TestScene.Side(Team.Enemy).Energy.Current, 10f);
        }

        [UnityTest]
        public IEnumerator MainMenu_ShownOnStart_PlayStartsCountdown()
        {
            yield return TestScene.Load(stayInMenu: true);
            GameManager game = GameManager.Instance;

            Assert.AreEqual(MatchState.Menu, game.State);
            Assert.IsFalse(MatchTimer.Instance.IsRunning);
            yield return TestScene.Wait(1f);
            Assert.AreEqual(MatchState.Menu, game.State, "Без натискання «Грати» матч не починається");

            game.StartFromMenu();
            Assert.AreEqual(MatchState.Countdown, game.State);
        }

        [UnityTest]
        public IEnumerator ScoredAI_DefendsLaneUnderAttack()
        {
            yield return TestScene.Load(disableAi: false, startMatch: true);
            var warrior = TestScene.Load<UnitData>("Assets/Data/Units/Warrior.asset");
            CardPlayer enemy = TestScene.Side(Team.Enemy);
            enemy.GetComponent<AIController>().SetStrategy(new ScoredAIStrategy());

            // Гравець прорвався правою дорогою на половину ШІ.
            for (int i = 0; i < 2; i++)
            {
                Unit u = UnitSpawner.Instance.Spawn(warrior, Team.Player, new Vector2(5f + i * 0.4f, 4f));
                u.Combat.enabled = false; // стоять на місці
            }

            Vector2? firstUnitPlacement = null;
            void OnCardPlayed(Team team, CardData card, Vector2 position)
            {
                if (team == Team.Enemy && card is UnitCardData && firstUnitPlacement == null) firstUnitPlacement = position;
            }

            GameEvents.CardPlayed += OnCardPlayed;
            Time.timeScale = 4f;
            float elapsed = 0f;
            while (firstUnitPlacement == null && elapsed < 15f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            GameEvents.CardPlayed -= OnCardPlayed;

            Assert.IsNotNull(firstUnitPlacement, "ШІ мав викликати військо для захисту");
            Assert.Greater(firstUnitPlacement.Value.x, 0f, "Захист має бути на правій дорозі, де загроза");
        }

        /// <summary>
        /// Повний матч «ШІ проти ШІ» у прискореному часі: гра має дійти до результату без помилок.
        /// </summary>
        [UnityTest]
        public IEnumerator FullMatch_AiVsAi_ReachesResult()
        {
            yield return TestScene.Load(disableAi: false, startMatch: true);
            var playerAi = TestScene.Side(Team.Player).gameObject.AddComponent<AIController>();
            playerAi.Init(TestScene.Side(Team.Player));
            Time.timeScale = 20f;

            float elapsed = 0f;
            while (GameManager.Instance.State != MatchState.Ended && elapsed < 260f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(MatchState.Ended, GameManager.Instance.State, "Матч має завершитися (фортецею або за часом)");
            MatchResult r = GameManager.Instance.Result;
            Debug.Log($"[Arcane Towers] ШІ vs ШІ: {r.Outcome} ({r.Reason}), башти {r.DestroyedByPlayer}:{r.DestroyedByEnemy}, " +
                      $"HP {r.PlayerBuildingsHp}:{r.EnemyBuildingsHp}, час {elapsed:0} с");
        }
    }
}
