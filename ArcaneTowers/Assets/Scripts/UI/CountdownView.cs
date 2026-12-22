using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Початок бою: через екран тягнеться темна смуга з назвою місії й великим відліком 3-2-1, потім — «В БІЙ!».
    /// </summary>
    public class CountdownView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform band;
        [SerializeField] private Text number;
        [SerializeField] private Text title;
        [SerializeField] private Text subtitle;

        private const float GoTime = 0.75f; // скільки секунд бою ще видно «В БІЙ!»

        private void Update()
        {
            bool counting = game.State == MatchState.Countdown;
            bool go = game.State == MatchState.Playing && game.PlayingTime < GoTime;
            group.alpha = Mathf.MoveTowards(group.alpha, counting || go ? 1f : 0f, RealTime.Delta * 5f);
            if (group.alpha <= 0f) return;
            band.localScale = new Vector3(1f, Mathf.SmoothStep(0.2f, 1f, group.alpha), 1f);

            if (counting)
            {
                float left = game.CountdownRemaining, fraction = left - Mathf.Floor(left);
                number.text = Mathf.CeilToInt(left).ToString();
                // Кожна цифра «падає» на екран: велика й прозора стає звичайною.
                float t = 1f - fraction;
                number.transform.localScale = Vector3.one * (1f + 1.5f * Mathf.Pow(1f - Mathf.Clamp01(t * 4f), 3f));
                SetAlpha(Mathf.Clamp01(t * 6f));
                ShowMission();
            }
            else if (go)
            {
                float t = game.PlayingTime / GoTime;
                number.text = "В БІЙ!";
                number.transform.localScale = Vector3.one * (0.78f + 0.12f * t + 0.9f * Mathf.Pow(1f - Mathf.Clamp01(t * 4f), 3f));
                SetAlpha(1f);
            }
        }

        private void SetAlpha(float alpha)
        {
            Color c = number.color;
            number.color = new Color(c.r, c.g, c.b, alpha);
        }

        private void ShowMission()
        {
            int mission = StoryCampaign.ActiveMissionNumber;
            if (mission > 0)
            {
                StoryChapter chapter = StoryCampaign.GetChapter(mission);
                title.text = chapter.Title.ToUpperInvariant();
                subtitle.text = "Суперник: " + chapter.EnemyName;
            }
            else
            {
                title.text = "ШВИДКИЙ БІЙ";
                subtitle.text = "Зруйнуй ворожу фортецю";
            }
        }
    }
}
