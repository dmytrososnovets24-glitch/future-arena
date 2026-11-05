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
        [SerializeField] private MatchTimer timer;
        [SerializeField] private CardPlayer player;
        [SerializeField] private PlayerInputController input;

        [Header("Таймер")]
        [SerializeField] private Text timerText;
        [SerializeField] private Text doubleEnergyText;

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
