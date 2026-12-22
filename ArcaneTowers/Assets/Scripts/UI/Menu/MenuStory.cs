using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Вкладка «Сюжет»: п'ять глав операції «НЕОН», брифінг вибраної глави й кнопка запуску місії.</summary>
    public class MenuStory : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;
        [SerializeField] private ChapterRow[] chapters;
        [SerializeField] private Text progressText;
        [Header("Брифінг")]
        [SerializeField] private Text sectorText;
        [SerializeField] private Text titleText;
        [SerializeField] private Text enemyText;
        [SerializeField] private Text storyText;
        [SerializeField] private Text goalText;
        [SerializeField] private Text rewardText;
        [SerializeField] private Image rewardChest;
        [Tooltip("Зображення скринь: кібер, золота, квантова")]
        [SerializeField] private Sprite[] chestSprites;
        [SerializeField] private Button startButton;
        [SerializeField] private Text startText;

        private static readonly string[] Difficulties = { "легкий", "звичайний", "складний" };
        private int selected = 1;

        private void Start()
        {
            for (int i = 0; i < chapters.Length; i++)
            {
                int number = i + 1;
                chapters[i].Button.onClick.AddListener(() => Select(number));
            }
            startButton.onClick.AddListener(StartMission);
            PlayerProgress.Changed += Refresh;
            Select(PlayerProgress.StoryUnlocked);
        }

        private void OnDestroy() => PlayerProgress.Changed -= Refresh;

        private void Select(int number)
        {
            selected = number;
            Refresh();
        }

        private void Refresh()
        {
            int unlocked = PlayerProgress.StoryUnlocked, cleared = PlayerProgress.StoryCleared;
            progressText.text = $"ПРОЙДЕНО {cleared} / {StoryCampaign.Chapters.Length}";
            for (int i = 0; i < chapters.Length; i++)
                chapters[i].Show(StoryCampaign.Chapters[i], i + 1 <= unlocked, i + 1 <= cleared, i + 1 == selected);

            StoryChapter chapter = StoryCampaign.GetChapter(selected);
            sectorText.text = chapter.SectorName;
            titleText.text = chapter.Title;
            enemyText.text = $"Суперник: {chapter.EnemyName}  •  рівень «{Difficulties[(int)chapter.Difficulty]}»";
            storyText.text = chapter.Briefing;
            goalText.text = chapter.Objective;
            rewardText.text = $"+{chapter.RewardCredits} комірок\n+{chapter.RewardXp} досвіду";
            rewardChest.sprite = chestSprites[Mathf.Clamp(chapter.RewardChestKind - 1, 0, chestSprites.Length - 1)];

            bool open = selected <= unlocked;
            startButton.interactable = open;
            startText.text = !open ? $"СПОЧАТКУ ГЛАВА {selected - 1}" : selected <= cleared ? "ПЕРЕГРАТИ" : "ПОЧАТИ МІСІЮ";
        }

        private void StartMission()
        {
            if (selected <= PlayerProgress.StoryUnlocked) menu.StartMission(StoryCampaign.GetChapter(selected));
        }
    }
}
