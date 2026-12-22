using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Рядок завдання: назва, що зробити, смужка прогресу, нагорода й кнопка.</summary>
    public class QuestRow : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TechPanel panel;
        [SerializeField] private TechPanel buttonPanel;
        [SerializeField] private Text title;
        [SerializeField] private Text description;
        [SerializeField] private TechBar bar;
        [SerializeField] private Text progress;
        [SerializeField] private Text credits;
        [SerializeField] private Text xp;
        [SerializeField] private Text action;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.20f), GoldDark = new Color(0.86f, 0.48f, 0.08f);

        public Button Button => button;

        public void Show(string questTitle, string text, int current, int target, int rewardCredits, int rewardXp, bool claimed)
        {
            bool ready = current >= target && !claimed;
            title.text = questTitle;
            description.text = text;
            bar.Value = current / (float)Mathf.Max(1, target);
            progress.text = $"{current} / {target}";
            credits.text = "+" + rewardCredits;
            xp.text = $"+{rewardXp} досвіду";
            action.text = claimed ? "ОТРИМАНО" : ready ? "ЗАБРАТИ" : "У ПРОЦЕСІ";
            action.color = ready ? new Color(0.20f, 0.11f, 0.02f) : new Color(0.62f, 0.70f, 0.82f);
            buttonPanel.SetFill(ready ? Gold : new Color(0.20f, 0.27f, 0.40f), ready ? GoldDark : new Color(0.12f, 0.17f, 0.27f));
            panel.SetBorder(ready ? new Color(Gold.r, Gold.g, Gold.b, 0.9f) : new Color(0.25f, 0.82f, 1f, 0.3f));
        }
    }
}
