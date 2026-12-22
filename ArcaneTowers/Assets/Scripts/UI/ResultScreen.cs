using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Екран результату (розділ 10): Victory / Defeat / Draw, рахунок, нагороди й кнопка Restart.
    /// Частини з'являються одна за одною: заголовок падає на екран, рахунок, нагороди, кнопки.
    /// </summary>
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TechPanel window;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text playerScore;
        [SerializeField] private Text enemyScore;
        [SerializeField] private Text hpText;
        [Tooltip("Плашки нагород: комірки, досвід, кубки, скриня")]
        [SerializeField] private RectTransform[] rewards;
        [SerializeField] private Text[] rewardTexts;
        [SerializeField] private Image chestIcon;
        [Tooltip("Зображення скринь у порядку ChestKind: вітальна, кібер, золота, квантова")]
        [SerializeField] private Sprite[] chestSprites;
        [SerializeField] private Text extraText;
        [Tooltip("Частини вікна в порядку появи")]
        [SerializeField] private CanvasGroup[] steps;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Пауза перед показом (реальні секунди): фортеця встигає вибухнути")]
        [SerializeField] private float showDelay = 2.7f;
        [Tooltip("Те саме, коли матч закінчився за часом")]
        [SerializeField] private float timeUpDelay = 1.3f;

        private static readonly Color VictoryColor = new Color(1f, 0.82f, 0.28f);
        private static readonly Color DefeatColor = new Color(1f, 0.36f, 0.34f);
        private static readonly Color DrawColor = new Color(0.62f, 0.86f, 1f);

        private float delay = -1f;
        private float shown = -1f;
        private Spring drop;

        private void Start()
        {
            group.gameObject.SetActive(false);
            restartButton.onClick.AddListener(game.Restart);
            menuButton.onClick.AddListener(game.ReturnToMenu);
            game.MatchEnded += OnMatchEnded;
        }

        private void OnDestroy()
        {
            if (game != null) game.MatchEnded -= OnMatchEnded;
        }

        private void OnMatchEnded(MatchResult result) =>
            delay = result.Reason == MatchEndReason.FortressDestroyed ? showDelay : timeUpDelay;

        private void Update()
        {
            // Час гри сповільнюється до нуля, тому рахуємо реальний час.
            float dt = RealTime.Delta;
            if (delay >= 0f)
            {
                delay -= dt;
                if (delay < 0f) Show(game.Result);
            }
            if (shown < 0f) return;

            shown += dt;
            group.alpha = Mathf.Clamp01(shown * 5f);
            drop.Step(0f, 2.4f, 0.5f, dt);
            titleText.transform.localScale = Vector3.one * (1f + drop.Value);
            for (int i = 0; i < steps.Length; i++)
            {
                float t = Mathf.Clamp01((shown - 0.25f - i * 0.16f) / 0.22f);
                steps[i].alpha = t;
                steps[i].transform.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, 1f - (1f - t) * (1f - t));
            }
        }

        private void Show(MatchResult result)
        {
            shown = 0f;
            AudioManager.PlayResult(result.Outcome);
            drop.Value = 0.9f;
            group.alpha = 0f;
            group.gameObject.SetActive(true);

            bool won = result.Outcome == MatchOutcome.PlayerWin, lost = result.Outcome == MatchOutcome.EnemyWin;
            Color color = won ? VictoryColor : lost ? DefeatColor : DrawColor;
            titleText.text = won ? "VICTORY" : lost ? "DEFEAT" : "DRAW";
            titleText.color = color;
            window.SetBorder(new Color(color.r, color.g, color.b, 0.85f));
            window.WithBrackets(Color.Lerp(color, Color.white, 0.6f)).WithGlow(new Color(color.r, color.g, color.b, 0.22f), 46f);
            subtitleText.text = Subtitle(result);
            playerScore.text = result.DestroyedByPlayer.ToString();
            enemyScore.text = result.DestroyedByEnemy.ToString();
            hpText.text = $"HP споруд:  {result.PlayerBuildingsHp}  проти  {result.EnemyBuildingsHp}";
            ShowRewards(PlayerProgress.LastReward);
        }

        private void ShowRewards(MatchRewardSummary r)
        {
            Reward(0, r.Credits > 0, "+" + r.Credits);
            Reward(1, r.Xp > 0, "+" + r.Xp);
            Reward(2, r.TrophiesDelta != 0, (r.TrophiesDelta > 0 ? "+" : "−") + Mathf.Abs(r.TrophiesDelta));
            Reward(3, r.DroppedChest != ChestKind.Empty, "СКРИНЯ");
            if (r.DroppedChest != ChestKind.Empty) chestIcon.sprite = chestSprites[(int)r.DroppedChest - 1];
            extraText.text = r.ChapterCleared ? $"Главу {r.ClearedChapterNumber} сюжету пройдено!"
                : r.LeveledUp ? $"Новий рівень командира: {PlayerProgress.Level}!" : string.Empty;
        }

        private void Reward(int index, bool visible, string text)
        {
            rewards[index].gameObject.SetActive(visible);
            rewardTexts[index].text = text;
        }

        private static string Subtitle(MatchResult result)
        {
            if (result.Reason == MatchEndReason.FortressDestroyed)
                return result.Outcome == MatchOutcome.PlayerWin
                    ? "Ворожу фортецю зруйновано!"
                    : "Вашу фортецю зруйновано";

            if (result.Outcome == MatchOutcome.Draw)
                return "Час вийшов: рахунок рівний";

            bool won = result.Outcome == MatchOutcome.PlayerWin;
            bool byTowers = result.DestroyedByPlayer != result.DestroyedByEnemy;
            if (byTowers)
                return won
                    ? "Час вийшов: ви зруйнували більше башт"
                    : "Час вийшов: суперник зруйнував більше башт";

            return won
                ? "Час вийшов: у ваших споруд більше HP"
                : "Час вийшов: у споруд суперника більше HP";
        }
    }
}
