using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers
{
    public enum MatchState
    {
        Menu,      // головне меню
        Countdown, // відлік 3-2-1 перед початком
        Playing,   // матч іде
        Ended      // результат визначено
    }

    /// <summary>
    /// Стан матчу: відлік → гра → кінець. Визначає переможця і перезапускає гру (кнопка Restart).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private MatchTimer timer;
        [SerializeField] private float countdownSeconds = 3f;
        [Header("Кінець матчу")]
        [Tooltip("Уповільнення, з яким видно вибух фортеці")]
        [SerializeField] private float slowMotionScale = 0.55f;
        [SerializeField] private float slowMotionSeconds = 3.2f;
        [Tooltip("Як плавно змінюється швидкість гри")]
        [SerializeField] private float endSlowdownSeconds = 0.8f;

        private Tower[] towers;
        private float endedFor;

        public MatchState State { get; private set; }

        /// <summary>Гру зупинено (відкрито паузу/налаштування під час бою).</summary>
        public bool IsPaused { get; private set; }
        public float CountdownRemaining { get; private set; }
        public MatchResult Result { get; private set; }

        /// <summary>Скільки секунд минуло від початку бою.</summary>
        public float PlayingTime => timer.Duration - timer.Remaining;

        public event Action<MatchResult> MatchEnded;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            towers = FindObjectsByType<Tower>(FindObjectsSortMode.None);
            CountdownRemaining = countdownSeconds;

            // Після «Грати знову» меню не показуємо — одразу новий матч. Стан задаємо в Awake, бо камера й меню
            // читають його вже у своєму Start.
            State = GameSettings.SkipMenuOnce ? MatchState.Countdown : MatchState.Menu;
            GameSettings.SkipMenuOnce = false;
        }

        private void OnEnable()
        {
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            timer.Finished += OnTimeUp;
        }

        private void OnDisable()
        {
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            timer.Finished -= OnTimeUp;
        }

        /// <summary>Кнопка «Грати» в головному меню.</summary>
        public void StartFromMenu()
        {
            if (State != MatchState.Menu) return;
            CountdownRemaining = countdownSeconds;
            State = MatchState.Countdown;
        }

        /// <summary>
        /// Пауза під час відліку або бою: час гри зупиняється (Time.timeScale = 0),
        /// тож юніти, таймер, енергія й ШІ завмирають.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (State != MatchState.Countdown && State != MatchState.Playing) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        /// <summary>Повернутися в головне меню (перезапуск сцени з меню).</summary>
        public void ReturnToMenu()
        {
            GameSettings.SkipMenuOnce = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void Update()
        {
            switch (State)
            {
                case MatchState.Countdown:
                    CountdownRemaining -= Time.deltaTime;
                    if (CountdownRemaining <= 0f) StartPlaying();
                    break;

                case MatchState.Ended:
                    // Ефект «слоу-мо»: спершу час сповільнюється, щоб було видно вибух фортеці, потім зупиняється.
                    endedFor += RealTime.Delta;
                    bool showing = Result.Reason == MatchEndReason.FortressDestroyed && endedFor < slowMotionSeconds;
                    Time.timeScale = Mathf.MoveTowards(Time.timeScale, showing ? slowMotionScale : 0f,
                        RealTime.Delta / Mathf.Max(0.01f, endSlowdownSeconds));
                    break;
            }
        }

        /// <summary>Пропустити відлік (використовується в тестах).</summary>
        public void BeginMatchNow()
        {
            if (State == MatchState.Menu || State == MatchState.Countdown) StartPlaying();
        }

        public void Restart()
        {
            GameSettings.SkipMenuOnce = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void StartPlaying()
        {
            CountdownRemaining = 0f;
            State = MatchState.Playing;
            timer.StartTimer();
        }

        private void OnTowerDestroyed(Tower tower)
        {
            if (State != MatchState.Playing) return;

            // Знищення головної фортеці одразу завершує матч (розділ 3).
            if (tower.Type == TowerType.Fortress)
                EndMatch(MatchRules.ResolveByFortress(tower.Team), MatchEndReason.FortressDestroyed);
        }

        private void OnTimeUp()
        {
            if (State != MatchState.Playing) return;

            MatchResult snapshot = CreateSnapshot();
            MatchOutcome outcome = MatchRules.ResolveByTime(snapshot.DestroyedByPlayer, snapshot.DestroyedByEnemy,
                snapshot.PlayerBuildingsHp, snapshot.EnemyBuildingsHp);
            EndMatch(outcome, MatchEndReason.TimeUp);
        }

        private void EndMatch(MatchOutcome outcome, MatchEndReason reason)
        {
            State = MatchState.Ended;
            timer.Stop();
            foreach (Tower tower in towers) tower.Health.IsProtected = true; // бій у сповільненому фіналі рахунку не змінить

            Result = CreateSnapshot();
            Result.Outcome = outcome;
            Result.Reason = reason;

            if (!PlayerProgress.SuppressMatchRecording)
                PlayerProgress.RecordMatchResult(Result);

            Debug.Log($"[Arcane Towers] Кінець матчу: {outcome} ({reason})");
            MatchEnded?.Invoke(Result);
        }

        /// <summary>Поточний стан споруд обох сторін.</summary>
        private MatchResult CreateSnapshot()
        {
            var result = new MatchResult();
            float playerHp = 0f, enemyHp = 0f;

            foreach (Tower tower in towers)
            {
                bool destroyed = !tower.Health.IsAlive;
                if (tower.Team == Team.Player)
                {
                    playerHp += tower.Health.Current;
                    if (destroyed) result.DestroyedByEnemy++;
                }
                else
                {
                    enemyHp += tower.Health.Current;
                    if (destroyed) result.DestroyedByPlayer++;
                }
            }

            result.PlayerBuildingsHp = MatchRules.RoundHp(playerHp);
            result.EnemyBuildingsHp = MatchRules.RoundHp(enemyHp);
            return result;
        }
    }
}
