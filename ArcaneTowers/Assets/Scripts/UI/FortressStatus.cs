using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Кут екрана: чия це сторона й скільки HP у її фортеці.</summary>
    public class FortressStatus : MonoBehaviour
    {
        [SerializeField] private Team team;
        [SerializeField] private TechBar bar;
        [SerializeField] private Text hpText;
        [SerializeField] private Text nameText;

        private Health fortress;

        private void Start()
        {
            foreach (Tower tower in FindObjectsByType<Tower>(FindObjectsSortMode.None))
                if (tower.Team == team && tower.Type == TowerType.Fortress) fortress = tower.Health;
            fortress.Changed += OnChanged;
            OnChanged(fortress);
        }

        private void OnEnable()
        {
            if (nameText == null) return;
            if (team == Team.Player)
            {
                nameText.text = "КОМАНДИР • РІВЕНЬ " + PlayerProgress.Level;
                return;
            }
            int mission = StoryCampaign.ActiveMissionNumber;
            string level = GameSettings.Difficulty == AIDifficulty.Easy ? "ЛЕГКИЙ" : GameSettings.Difficulty == AIDifficulty.Normal ? "ЗВИЧАЙНИЙ" : "СКЛАДНИЙ";
            nameText.text = mission > 0 ? StoryCampaign.GetChapter(mission).EnemyName.ToUpperInvariant() : "ШІ • " + level;
        }

        private void OnDestroy()
        {
            if (fortress != null) fortress.Changed -= OnChanged;
        }

        private void OnChanged(Health health)
        {
            bar.Value = health.Fraction;
            hpText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Max)}";
        }
    }
}
