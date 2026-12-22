using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Верхня смуга меню: командир (рівень, досвід), валюта й вікно профілю зі статистикою.</summary>
    public class MenuTopBar : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;
        [SerializeField] private Button profileButton;
        [SerializeField] private Text levelText;
        [SerializeField] private Text xpText;
        [SerializeField] private TechBar xpBar;
        [SerializeField] private Text creditsText;
        [SerializeField] private Text crystalsText;
        [SerializeField] private Text trophiesText;

        [Header("Вікно профілю")]
        [SerializeField] private GameObject profileWindow;
        [SerializeField] private Text profileNames;
        [SerializeField] private Text profileValues;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button resetButton;

        // Числа «набігають» до нового значення, коли гравець отримує нагороду.
        private float credits, crystals, trophies;

        private void Start()
        {
            profileButton.onClick.AddListener(() => profileWindow.SetActive(true));
            closeButton.onClick.AddListener(() => profileWindow.SetActive(false));
            resetButton.onClick.AddListener(ResetProgress);
            profileWindow.SetActive(false);
            credits = PlayerProgress.Credits;
            crystals = PlayerProgress.Crystals;
            trophies = PlayerProgress.Trophies;
            PlayerProgress.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => PlayerProgress.Changed -= Refresh;

        private void Update()
        {
            Count(ref credits, PlayerProgress.Credits, creditsText);
            Count(ref crystals, PlayerProgress.Crystals, crystalsText);
            Count(ref trophies, PlayerProgress.Trophies, trophiesText);
        }

        private static void Count(ref float shown, int real, Text text)
        {
            shown = Mathf.MoveTowards(shown, real, Mathf.Max(40f, Mathf.Abs(real - shown) * 4f) * RealTime.Delta);
            text.text = Format(Mathf.RoundToInt(shown));
        }

        private static string Format(int value) => value.ToString("N0").Replace('\u00A0', ' ');

        private void Refresh()
        {
            levelText.text = PlayerProgress.Level.ToString();
            xpText.text = $"{PlayerProgress.Xp} / {PlayerProgress.XpForNextLevel}";
            xpBar.Value = PlayerProgress.Xp / (float)Mathf.Max(1, PlayerProgress.XpForNextLevel);

            int matches = PlayerProgress.MatchesPlayed, wins = PlayerProgress.Wins;
            int rate = matches > 0 ? Mathf.RoundToInt(wins * 100f / matches) : 0;
            profileNames.text = "Рівень командира\nСюжет пройдено\nЗіграно боїв\nПеремог\nЗруйновано споруд\nКубки";
            profileValues.text = $"{PlayerProgress.Level}\n{PlayerProgress.StoryCleared} / {StoryCampaign.Chapters.Length}\n{matches}\n{wins} ({rate}%)\n{PlayerProgress.TowersDestroyed}\n{PlayerProgress.Trophies}";
        }

        private void ResetProgress()
        {
            PlayerProgress.ResetToRookie();
            profileWindow.SetActive(false);
            menu.ShowToast("Прогрес скинуто — новий старт із рівня 1");
        }
    }
}
