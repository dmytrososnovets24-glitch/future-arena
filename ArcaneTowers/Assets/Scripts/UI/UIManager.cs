using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Інтерфейс гравця: таймер, енергія, 4 карти в руці, наступна карта, підказки.
    /// HP споруд показують смужки й числа над самими баштами (HealthBar).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Джерела даних")]
        [SerializeField] private GameManager game;
        [SerializeField] private MatchTimer timer;
        [SerializeField] private CardPlayer player;
        [SerializeField] private PlayerInputController input;

        [Header("Таймер")]
        [SerializeField] private Text timerText;
        [SerializeField] private Text doubleEnergyText;
        [Tooltip("Великий відлік 3-2-1 по центру екрана")]
        [SerializeField] private Text countdownText;

        [Header("Енергія")]
        [SerializeField] private Image energyFill;
        [SerializeField] private Text energyText;

        [Header("Карти")]
        [SerializeField] private CardView[] cardViews;
        [SerializeField] private Image nextCardIcon;

        [Header("Підказка")]
        [SerializeField] private Text hintText;
        [SerializeField] private float hintDuration = 1.6f;

        private float hintTimer;

        private void Start()
        {
            for (int i = 0; i < cardViews.Length; i++)
                cardViews[i].Init(i, input);

            hintText.text = string.Empty;
        }

        private void Update()
        {
            UpdateCountdown();
            UpdateTimer();
            UpdateEnergy();
            UpdateCards();
            UpdateHint();
        }

        public void ShowHint(string message)
        {
            hintText.text = message;
            hintTimer = hintDuration;
        }

        private void UpdateCountdown()
        {
            if (game.State == MatchState.Countdown)
            {
                countdownText.enabled = true;
                countdownText.text = Mathf.CeilToInt(game.CountdownRemaining).ToString();
                // Кожна цифра «вистрибує» і зменшується.
                float fraction = game.CountdownRemaining - Mathf.Floor(game.CountdownRemaining);
                countdownText.transform.localScale = Vector3.one * (0.8f + fraction * 0.5f);
            }
            else if (game.State == MatchState.Playing && game.PlayingTime < 0.8f)
            {
                countdownText.enabled = true;
                countdownText.text = "В бій!";
                countdownText.transform.localScale = Vector3.one;
            }
            else
            {
                countdownText.enabled = false;
            }
        }

        private void UpdateTimer()
        {
            timerText.text = MatchTimer.Format(timer.Remaining);
            bool lastMinute = timer.IsLastMinute && timer.IsRunning;
            timerText.color = lastMinute ? new Color(1f, 0.45f, 0.35f) : Color.white;
            doubleEnergyText.enabled = lastMinute;
        }

        private void UpdateEnergy()
        {
            EnergySystem energy = player.Energy;
            energyFill.fillAmount = energy.Current / energy.Max;
            energyText.text = energy.Whole.ToString();
        }

        private void UpdateCards()
        {
            Deck deck = player.Deck;
            for (int i = 0; i < cardViews.Length; i++)
            {
                CardData card = deck.Hand[i];
                cardViews[i].Show(card, player.Energy.CanSpend(card.cost), input.SelectedSlot == i);
            }

            CardData next = deck.Next;
            nextCardIcon.sprite = next.icon;
            nextCardIcon.color = next.color;
            nextCardIcon.transform.localScale = Vector3.one * next.iconScale;
        }

        private void UpdateHint()
        {
            if (hintTimer <= 0f) return;

            hintTimer -= Time.deltaTime;
            Color c = hintText.color;
            hintText.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(hintTimer / 0.4f));
            if (hintTimer <= 0f) hintText.text = string.Empty;
        }
    }
}
