using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Вкладка «Бій»: сектор кампанії, квести коротко, підпис Меха, чотири слоти скринь.</summary>
    public class MenuHangar : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;

        [Header("Сектор і сюжет")]
        [SerializeField] private Button sectorButton;
        [SerializeField] private Text sectorTitle;
        [SerializeField] private Text chapterTitle;
        [SerializeField] private Text chapterReward;
        [SerializeField] private TechBar storyBar;

        [Header("Квести")]
        [SerializeField] private Button questsButton;
        [SerializeField] private Text questsText;
        [SerializeField] private TechBar questsBar;

        [Header("Мех")]
        [SerializeField] private Button mechButton;
        [SerializeField] private MenuStage stage;
        [SerializeField] private Text mechLevel;

        [Header("Скрині")]
        [SerializeField] private ChestSlot[] chests;
        [Tooltip("Зображення скринь у порядку ChestKind: вітальна, кібер, золота, квантова")]
        [SerializeField] private Sprite[] chestSprites;
        [SerializeField] private Sprite[] openChestSprites;
        [SerializeField] private RewardWindow rewardWindow;

        private void Start()
        {
            sectorButton.onClick.AddListener(() => menu.SelectTab(0));
            questsButton.onClick.AddListener(() => menu.SelectTab(3));
            mechButton.onClick.AddListener(stage.Salute);
            for (int i = 0; i < chests.Length; i++)
            {
                int slot = i;
                chests[i].Button.onClick.AddListener(() => OpenChest(slot));
            }
            PlayerProgress.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => PlayerProgress.Changed -= Refresh;

        private void Refresh()
        {
            StoryChapter current = PlayerProgress.CurrentSector;
            bool finished = PlayerProgress.StoryCleared >= StoryCampaign.Chapters.Length;
            sectorTitle.text = current.SectorName;
            chapterTitle.text = finished ? "Кампанію пройдено!" : current.Title;
            chapterReward.text = finished ? "Місії можна перегравати" : $"Нагорода: +{current.RewardCredits} енергокомірок";
            storyBar.Value = PlayerProgress.StoryCleared / (float)StoryCampaign.Chapters.Length;

            int done = PlayerProgress.CompletedQuestsCount(), ready = PlayerProgress.ClaimableQuestsCount();
            questsText.text = ready > 0 ? $"Забери нагороду: {ready}" : $"{done} / {PlayerProgress.QuestCount} виконано";
            questsBar.Value = done / (float)PlayerProgress.QuestCount;

            mechLevel.text = $"РІВЕНЬ {PlayerProgress.GetCardLevel("Мех-01")}  •  ВАЖКИЙ МЕХ";

            for (int i = 0; i < chests.Length; i++)
            {
                ChestKind kind = PlayerProgress.GetChest(i);
                chests[i].Show(kind, SpriteOf(kind));
            }
        }

        private Sprite SpriteOf(ChestKind kind) => kind == ChestKind.Empty ? null : chestSprites[(int)kind - 1];

        private void OpenChest(int slot)
        {
            ChestKind kind = PlayerProgress.GetChest(slot);
            if (!PlayerProgress.TryOpenChest(slot, out int credits, out int xp, out int crystals))
            {
                menu.ShowToast("Слот порожній — переможи в бою, щоб отримати скриню");
                return;
            }
            rewardWindow.Show(SpriteOf(kind), openChestSprites[(int)kind - 1], ChestSlot.Title(kind), credits, xp, crystals);
        }
    }
}
