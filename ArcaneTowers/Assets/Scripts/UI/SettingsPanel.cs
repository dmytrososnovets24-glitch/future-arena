using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Панель паузи та налаштувань звуку й графіки + кнопка швидкого виходу в меню під час бою.
    /// • У бою зверху ліворуч видно кнопку паузи (II) і кнопку «В меню» (відкриває підтвердження виходу).
    /// • Клавіша Esc під час бою (коли карта не вибрана) відкриває або закриває паузу.
    /// • На паузі можна продовжити, почати бій заново, вийти в головне меню або закрити гру.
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

        [Header("Графіка")]
        [SerializeField] private Button graphicsButton;
        [SerializeField] private Text graphicsText;

        [Header("Кнопки")]
        [SerializeField] private Button closeButton;
        [Tooltip("Хрестик у куті вікна")]
        [SerializeField] private Button crossButton;
        [Tooltip("Кнопка паузи в бою (II)")]
        [SerializeField] private Button pauseButton;
        [Tooltip("Кнопка швидкого виходу в меню в бою («В меню»)")]
        [SerializeField] private Button battleExitButton;
        [Tooltip("Кнопка «Налаштування» в головному меню")]
        [SerializeField] private Button menuSettingsButton;
        [Tooltip("«Вихід в меню» — показується на паузі під час бою")]
        [SerializeField] private Button exitToMenuButton;
        [Tooltip("«Заново» — перезапуск бою з паузи")]
        [SerializeField] private Button restartBattleButton;
        [Tooltip("«Скинути прогрес» — показується в налаштуваннях із головного меню")]
        [SerializeField] private Button resetProgressButton;

        [Header("Підтвердження виходу з бою")]
        [SerializeField] private GameObject exitConfirmPanel;
        [SerializeField] private Button confirmExitYesButton;
        [SerializeField] private Button confirmExitNoButton;

        public bool IsOpen => panel.activeSelf || exitConfirmPanel.activeSelf;

        private void Start()
        {
            musicSlider.onValueChanged.AddListener(v => AudioSettingsStore.MusicVolume = v);
            effectsSlider.onValueChanged.AddListener(v => AudioSettingsStore.EffectsVolume = v);
            musicToggleButton.onClick.AddListener(() => AudioSettingsStore.MusicMuted = !AudioSettingsStore.MusicMuted);
            graphicsButton.onClick.AddListener(GraphicsQuality.Next);
            closeButton.onClick.AddListener(Close);
            crossButton.onClick.AddListener(Close);
            pauseButton.onClick.AddListener(Open);
            battleExitButton.onClick.AddListener(OpenExitConfirm);
            menuSettingsButton.onClick.AddListener(Open);
            exitToMenuButton.onClick.AddListener(game.ReturnToMenu);
            restartBattleButton.onClick.AddListener(game.Restart);
            resetProgressButton.onClick.AddListener(OnResetProgress);
            confirmExitYesButton.onClick.AddListener(game.ReturnToMenu);
            confirmExitNoButton.onClick.AddListener(Close);

            AudioSettingsStore.Changed += Refresh;
            GraphicsQuality.Changed += Refresh;
            panel.SetActive(false);
            exitConfirmPanel.SetActive(false);
            Refresh();
        }

        private void OnDestroy()
        {
            AudioSettingsStore.Changed -= Refresh;
            GraphicsQuality.Changed -= Refresh;
        }

        private void Update()
        {
            // Кнопки паузи та швидкого виходу в меню видно лише під час відліку та бою.
            bool inMatch = (game.State == MatchState.Countdown || game.State == MatchState.Playing) && !MatchCamera.MenuOnScreen;
            if (pauseButton.gameObject.activeSelf != inMatch) pauseButton.gameObject.SetActive(inMatch);
            if (battleExitButton.gameObject.activeSelf != inMatch) battleExitButton.gameObject.SetActive(inMatch);
        }

        public void TogglePause()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            bool inMatch = game.State == MatchState.Countdown || game.State == MatchState.Playing;
            titleText.text = inMatch ? "ПАУЗА" : "НАЛАШТУВАННЯ";
            exitToMenuButton.gameObject.SetActive(inMatch);
            restartBattleButton.gameObject.SetActive(inMatch);
            resetProgressButton.gameObject.SetActive(!inMatch);
            exitConfirmPanel.SetActive(false);
            if (inMatch) game.SetPaused(true);

            panel.SetActive(true);
            Refresh();
        }

        public void OpenExitConfirm()
        {
            bool inMatch = game.State == MatchState.Countdown || game.State == MatchState.Playing;
            if (!inMatch) return;
            game.SetPaused(true);
            panel.SetActive(false);
            exitConfirmPanel.SetActive(true);
        }

        public void Close()
        {
            panel.SetActive(false);
            exitConfirmPanel.SetActive(false);
            if (game.IsPaused) game.SetPaused(false);
        }

        private void OnResetProgress()
        {
            PlayerProgress.ResetToRookie();
            Close();
        }

        private void Refresh()
        {
            float music = AudioSettingsStore.MusicVolume;
            float effects = AudioSettingsStore.EffectsVolume;
            bool muted = AudioSettingsStore.MusicMuted;

            musicSlider.SetValueWithoutNotify(music);
            effectsSlider.SetValueWithoutNotify(effects);
            musicSlider.interactable = !muted;

            musicValueText.text = muted ? "вимк." : $"{Mathf.RoundToInt(music * 100f)}%";
            effectsValueText.text = $"{Mathf.RoundToInt(effects * 100f)}%";
            musicToggleText.text = muted ? "Увімкнути музику" : "Вимкнути музику";
            graphicsText.text = GraphicsQuality.Title;
        }
    }
}
