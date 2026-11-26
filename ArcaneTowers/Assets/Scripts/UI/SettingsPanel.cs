using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Панель налаштувань звуку: гучність музики, вимкнення музики, гучність ефектів.
    /// Відкривається з головного меню або кнопкою паузи під час бою (тоді гра зупиняється).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;

        [Header("Музика")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Text musicValueText;
        [SerializeField] private Button musicToggleButton;
        [SerializeField] private Text musicToggleText;

        [Header("Ефекти")]
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Text effectsValueText;

        [Header("Кнопки")]
        [SerializeField] private Button closeButton;
        [Tooltip("Кнопка паузи в бою (II)")]
        [SerializeField] private Button pauseButton;
        [Tooltip("Кнопка «Налаштування» в головному меню")]
        [SerializeField] private Button menuSettingsButton;
        [Tooltip("«Головне меню» — показується лише на паузі під час бою")]
        [SerializeField] private Button exitToMenuButton;

        public bool IsOpen => panel.activeSelf;

        private void Start()
        {
            musicSlider.onValueChanged.AddListener(v => AudioSettingsStore.MusicVolume = v);
            effectsSlider.onValueChanged.AddListener(v => AudioSettingsStore.EffectsVolume = v);
            musicToggleButton.onClick.AddListener(() => AudioSettingsStore.MusicMuted = !AudioSettingsStore.MusicMuted);
            closeButton.onClick.AddListener(Close);
            pauseButton.onClick.AddListener(Open);
            menuSettingsButton.onClick.AddListener(Open);
            exitToMenuButton.onClick.AddListener(game.ReturnToMenu);

            AudioSettingsStore.Changed += Refresh;
            panel.SetActive(false);
            Refresh();
        }

        private void OnDestroy() => AudioSettingsStore.Changed -= Refresh;

        private void Update()
        {
            // Кнопка паузи видна лише під час відліку та бою.
            bool inMatch = game.State == MatchState.Countdown || game.State == MatchState.Playing;
            if (pauseButton.gameObject.activeSelf != inMatch) pauseButton.gameObject.SetActive(inMatch);
        }

        public void Open()
        {
            bool inMatch = game.State == MatchState.Countdown || game.State == MatchState.Playing;
            titleText.text = inMatch ? "Пауза" : "Налаштування";
            exitToMenuButton.gameObject.SetActive(inMatch);
            if (inMatch) game.SetPaused(true);

            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            if (game.IsPaused) game.SetPaused(false);
        }

        private void Refresh()
        {
            float music = AudioSettingsStore.MusicVolume;
            float effects = AudioSettingsStore.EffectsVolume;
            bool muted = AudioSettingsStore.MusicMuted;

            // SetValueWithoutNotify — щоб оновлення повзунка не викликало повторний запис.
            musicSlider.SetValueWithoutNotify(music);
            effectsSlider.SetValueWithoutNotify(effects);
            musicSlider.interactable = !muted;

            musicValueText.text = muted ? "вимк." : $"{Mathf.RoundToInt(music * 100f)}%";
            effectsValueText.text = $"{Mathf.RoundToInt(effects * 100f)}%";
            musicToggleText.text = muted ? "Увімкнути музику" : "Вимкнути музику";
        }
    }
}
