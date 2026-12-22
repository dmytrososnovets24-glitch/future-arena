using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Головне меню: чотири вкладки (Сюжет, Карти, Бій, Квести), вибір складності, запуск бою, повідомлення.
    /// Вміст кожної вкладки — окремий скрипт (MenuStory, MenuCards, MenuHangar, MenuQuests); 3D-ангар за
    /// меню — MenuStage.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;
        [Tooltip("Кнопки складності в порядку: Легкий, Звичайний, Складний")]
        [SerializeField] private MenuTab[] difficultyButtons;
        [SerializeField] private Text difficultyHint;

        [Header("Вкладки (0 — Сюжет, 1 — Карти, 2 — Бій, 3 — Квести)")]
        [SerializeField] private MenuTab[] tabs;
        [SerializeField] private CanvasGroup[] tabViews;
        [Tooltip("Затемнення ангара під вкладками з текстом")]
        [SerializeField] private CanvasGroup dim;

        [Header("Повідомлення внизу екрана")]
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private Text toastText;

        private static readonly string[] Hints =
        {
            "Повільна реакція, випадкові карти — для тренування",
            "Захищається, атакує слабші вежі й береже енергію",
            "Тактична оборона і вдвічі швидша реакція"
        };

        private const int BattleTab = 2;
        private float toastTimer;

        public int ActiveTab { get; private set; } = BattleTab;

        private void Start()
        {
            PlayerProgress.EnsureInitialized();
            PlayerProgress.Changed += RefreshBadges;

            playButton.onClick.AddListener(StartSkirmish);
            quitButton.onClick.AddListener(game.QuitGame);
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                var difficulty = (AIDifficulty)i;
                difficultyButtons[i].Button.onClick.AddListener(() => SelectDifficulty(difficulty));
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].Button.onClick.AddListener(() => SelectTab(index));
            }

            toastGroup.alpha = 0f;
            for (int i = 0; i < tabViews.Length; i++) tabViews[i].alpha = i == ActiveTab ? 1f : 0f;
            SelectTab(ActiveTab);
            SelectDifficulty(GameSettings.Difficulty);
            RefreshBadges();
        }

        private void OnDestroy() => PlayerProgress.Changed -= RefreshBadges;

        private void Update()
        {
            // Після «Бій!» меню зникає, щойно зачиняться стулки переходу (їх веде MatchCamera).
            bool show = game.State == MatchState.Menu || MatchCamera.MenuOnScreen;
            if (panel.activeSelf != show) panel.SetActive(show);
            if (!show) return;

            float dt = RealTime.Delta;
            for (int i = 0; i < tabViews.Length; i++)
            {
                CanvasGroup view = tabViews[i];
                bool active = i == ActiveTab;
                view.alpha = Mathf.MoveTowards(view.alpha, active ? 1f : 0f, dt * 7f);
                view.interactable = view.blocksRaycasts = active;
                if (view.gameObject.activeSelf != view.alpha > 0f) view.gameObject.SetActive(view.alpha > 0f);
                // Вкладка трохи «під'їжджає» знизу, поки проявляється.
                ((RectTransform)view.transform).anchoredPosition = new Vector2(0f, -36f * (1f - view.alpha) * (1f - view.alpha));
            }
            dim.alpha = Mathf.MoveTowards(dim.alpha, ActiveTab == BattleTab ? 0f : 1f, dt * 5f);

            if (toastTimer > 0f) toastTimer -= dt;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastTimer > 0f ? 1f : 0f, dt * 6f);
        }

        public void SelectTab(int index)
        {
            ActiveTab = index;
            for (int i = 0; i < tabs.Length; i++) tabs[i].Show(i == index);
            tabViews[index].gameObject.SetActive(true);
        }

        // ---------- Запуск боїв ----------

        private void StartSkirmish()
        {
            StoryCampaign.ActiveMissionNumber = 0;
            game.StartFromMenu();
        }

        public void StartMission(StoryChapter chapter)
        {
            SelectDifficulty(chapter.Difficulty);
            StoryCampaign.ActiveMissionNumber = chapter.Number;
            game.StartFromMenu();
        }

        private void SelectDifficulty(AIDifficulty difficulty)
        {
            GameSettings.Difficulty = difficulty;
            for (int i = 0; i < difficultyButtons.Length; i++) difficultyButtons[i].Show(i == (int)difficulty);
            difficultyHint.text = Hints[(int)difficulty];
        }

        // ---------- Позначки й повідомлення ----------

        /// <summary>Кружечки з числами: скільки карт можна покращити й скільки нагород забрати.</summary>
        private void RefreshBadges()
        {
            tabs[1].SetBadge(MenuCards.UpgradableCount());
            tabs[3].SetBadge(PlayerProgress.ClaimableQuestsCount() + (PlayerProgress.DailySupplyClaimed ? 0 : 1));
        }

        public void ShowToast(string message)
        {
            toastText.text = message;
            toastTimer = 2.6f;
        }
    }
}
