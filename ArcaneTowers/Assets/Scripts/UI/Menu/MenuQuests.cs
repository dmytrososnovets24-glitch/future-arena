using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Вкладка «Квести»: три завдання з нагородами й стартове постачання командира.</summary>
    public class MenuQuests : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;
        [SerializeField] private QuestRow[] rows;
        [SerializeField] private QuestRow supply;

        private void Start()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].Button.onClick.AddListener(() => Claim(index));
            }
            supply.Button.onClick.AddListener(ClaimSupply);
            PlayerProgress.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => PlayerProgress.Changed -= Refresh;

        private void Refresh()
        {
            for (int i = 0; i < rows.Length && i < PlayerProgress.QuestCount; i++)
            {
                PlayerProgress.GetQuestInfo(i, out string title, out string description, out int current, out int target,
                    out int credits, out int xp, out bool claimed);
                rows[i].Show(title, description, current, target, credits, xp, claimed);
            }
            supply.Show("Стартове постачання", "Подарунок новому командиру", 1, 1, 100, 20, PlayerProgress.DailySupplyClaimed);
        }

        private void Claim(int index)
        {
            if (PlayerProgress.TryClaimQuest(index, out int credits, out int xp))
            {
                AudioManager.Play(SoundId.Claim);
                menu.ShowToast($"Отримано: +{credits} енергокомірок, +{xp} досвіду");
                return;
            }
            AudioManager.Play(SoundId.Reject);
            PlayerProgress.GetQuestInfo(index, out _, out string description, out _, out _, out _, out _, out bool claimed);
            menu.ShowToast(claimed ? "Цю нагороду вже отримано" : "Ще не виконано: " + description);
        }

        private void ClaimSupply()
        {
            bool claimed = PlayerProgress.TryClaimDailySupply(out int credits);
            AudioManager.Play(claimed ? SoundId.Claim : SoundId.Reject);
            menu.ShowToast(claimed ? $"Постачання отримано: +{credits} енергокомірок" : "Постачання вже отримано");
        }
    }
}
