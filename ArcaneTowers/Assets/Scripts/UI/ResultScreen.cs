using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Екран результату (розділ 10): Victory / Defeat / Draw, підсумок і кнопка Restart.</summary>
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Пауза перед показом (реальні секунди), щоб гравець побачив, чим закінчився бій")]
        [SerializeField] private float showDelay = 1f;

        private static readonly Color VictoryColor = new Color(1f, 0.85f, 0.3f);
        private static readonly Color DefeatColor = new Color(1f, 0.4f, 0.35f);
        private static readonly Color DrawColor = new Color(0.8f, 0.85f, 1f);

        private float delay = -1f;

        private void Start()
        {
            panel.SetActive(false);
            restartButton.onClick.AddListener(game.Restart);
            if (menuButton != null) menuButton.onClick.AddListener(game.ReturnToMenu);
            game.MatchEnded += OnMatchEnded;
        }

        private void OnDestroy()
        {
            if (game != null) game.MatchEnded -= OnMatchEnded;
        }

        private void OnMatchEnded(MatchResult _) => delay = showDelay;

        private void Update()
        {
            if (delay < 0f) return;

            // Час гри сповільнюється до нуля, тому рахуємо реальний час.
            delay -= Time.unscaledDeltaTime;
            if (delay <= 0f)
            {
                delay = -1f;
                Show(game.Result);
            }
        }

        private void Show(MatchResult result)
        {
            switch (result.Outcome)
            {
                case MatchOutcome.PlayerWin:
                    titleText.text = "VICTORY";
                    titleText.color = VictoryColor;
                    break;
                case MatchOutcome.EnemyWin:
                    titleText.text = "DEFEAT";
                    titleText.color = DefeatColor;
                    break;
                default:
                    titleText.text = "DRAW";
                    titleText.color = DrawColor;
                    break;
            }

            subtitleText.text = Subtitle(result);
            statsText.text =
                $"Зруйновано споруд:  ви {result.DestroyedByPlayer}  —  суперник {result.DestroyedByEnemy}\n" +
                $"HP ваших споруд: {result.PlayerBuildingsHp}    HP ворожих: {result.EnemyBuildingsHp}";

            panel.SetActive(true);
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
