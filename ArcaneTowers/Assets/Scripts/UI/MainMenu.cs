using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Головне меню: назва гри, вибір складності ШІ, кнопки «Грати» і «Вихід».</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;
        [Tooltip("Кнопки складності в порядку: Легкий, Звичайний, Складний")]
        [SerializeField] private Button[] difficultyButtons;
        [SerializeField] private Text difficultyHint;

        private static readonly string[] Hints =
        {
            "Суперник думає повільно і грає навмання",
            "Суперник захищається, атакує слабші башти й береже енергію",
            "Те саме, але суперник реагує вдвічі швидше"
        };

        private void Start()
        {
            playButton.onClick.AddListener(game.StartFromMenu);
            quitButton.onClick.AddListener(game.QuitGame);

            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                var difficulty = (AIDifficulty)i;
                difficultyButtons[i].onClick.AddListener(() => Select(difficulty));
            }

            Refresh();
        }

        private void Update()
        {
            bool show = game.State == MatchState.Menu;
            if (panel.activeSelf != show) panel.SetActive(show);
        }

        private void Select(AIDifficulty difficulty)
        {
            GameSettings.Difficulty = difficulty;
            Refresh();
        }

        private void Refresh()
        {
            int selected = (int)GameSettings.Difficulty;
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                bool active = i == selected;
                difficultyButtons[i].transform.localScale = Vector3.one * (active ? 1.08f : 0.95f);
                difficultyButtons[i].targetGraphic.color = active ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }

            difficultyHint.text = Hints[selected];
        }
    }
}
