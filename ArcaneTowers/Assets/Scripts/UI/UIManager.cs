using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Інтерфейс бою: таймер, енергія, 4 карти в руці, наступна карта, підказки.
    /// HP споруд показують смужки й числа над самими баштами (HealthBar).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Джерела даних")]
        [SerializeField] private GameManager game;
        [SerializeField] private MatchTimer timer;
        [SerializeField] private CardPlayer player;
        [SerializeField] private PlayerInputController input;
        [Tooltip("Усе, що видно лише під час бою")]
        [SerializeField] private GameObject battleRoot;

        [Header("Таймер")]
        [SerializeField] private Text timerText;
        [Tooltip("Плашка «Енергія ×2» (остання хвилина)")]
        [SerializeField] private GameObject doubleEnergyChip;

        [Header("Енергія")]
        [SerializeField] private TechBar energyBar;
        [SerializeField] private Text energyText;
        [Tooltip("Шестикутник із числом: підскакує, коли додається одиниця")]
        [SerializeField] private RectTransform energyBadge;

        [Header("Карти")]
        [SerializeField] private CardView[] cardViews;
        [SerializeField] private Image nextCardIcon;

        [Header("Підказка")]
        [SerializeField] private CanvasGroup hintGroup;
        [SerializeField] private Text hintText;
        [SerializeField] private float hintDuration = 1.6f;

        private static readonly Color EnergyLow = new Color(0.35f, 0.30f, 1f), EnergyHigh = new Color(0.72f, 0.42f, 1f);
        private static readonly Color DoubleLow = new Color(1f, 0.42f, 0.12f), DoubleHigh = new Color(1f, 0.78f, 0.25f);

        private float hintTimer;
        private int shownEnergy = -1;
        private Spring badge;

        private void Start()
        {
            for (int i = 0; i < cardViews.Length; i++) cardViews[i].Init(i, input);
            hintGroup.alpha = 0f;
        }

        private void Update()
        {
            bool battle = game.State != MatchState.Menu && !MatchCamera.MenuOnScreen;
            if (battleRoot.activeSelf != battle) battleRoot.SetActive(battle);
            UpdateHint();
            if (!battle) return;

            UpdateTimer();
            UpdateEnergy();
            UpdateCards();
        }

        public void ShowHint(string message)
        {
            hintText.text = message;
            hintTimer = hintDuration;
        }

        private void UpdateTimer()
        {
            timerText.text = MatchTimer.Format(timer.Remaining);
            bool lastMinute = timer.IsLastMinute && timer.IsRunning;
            timerText.color = lastMinute ? new Color(1f, 0.62f, 0.36f) : Color.white;
            // Останні десять секунд цифри «б'ються» щосекунди.
            float beat = timer.IsRunning && timer.Remaining < 10f ? timer.Remaining - Mathf.Floor(timer.Remaining) : 0f;
            timerText.transform.localScale = Vector3.one * (1f + beat * beat * 0.28f);
            doubleEnergyChip.SetActive(lastMinute);
        }

        private void UpdateEnergy()
        {
            EnergySystem energy = player.Energy;
            energyBar.Value = energy.Current / energy.Max;
            bool fast = timer.IsLastMinute && timer.IsRunning;
            energyBar.SetColors(fast ? DoubleLow : EnergyLow, fast ? DoubleHigh : EnergyHigh);

            if (energy.Whole != shownEnergy)
            {
                if (energy.Whole > shownEnergy && shownEnergy >= 0) badge.Kick(4f);
                shownEnergy = energy.Whole;
                energyText.text = shownEnergy.ToString();
            }
            badge.Step(0f, 3.5f, 0.35f, RealTime.Delta);
            energyBadge.localScale = Vector3.one * (1f + badge.Value * 0.5f);
        }

        private void UpdateCards()
        {
            Deck deck = player.Deck;
            for (int i = 0; i < cardViews.Length; i++)
                cardViews[i].Show(deck.Hand[i], player.Energy.Current, input.SelectedSlot == i);
            nextCardIcon.sprite = deck.Next.icon;
        }

        private void UpdateHint()
        {
            if (hintTimer > 0f) hintTimer -= RealTime.Delta;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintTimer > 0f ? 1f : 0f, RealTime.Delta * 7f);
        }
    }
}
