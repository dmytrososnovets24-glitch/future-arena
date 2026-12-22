using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Оголошення в бою: «Ворожу вежу знищено», «Остання хвилина». Плашка влітає збоку, стоїть і тане.</summary>
    public class Announcer : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private MatchTimer timer;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform plate;
        [SerializeField] private TechPanel panel;
        [SerializeField] private Text title;
        [SerializeField] private Text subtitle;

        private struct Message
        {
            public string title, subtitle;
            public Color color;
        }

        private const float ShowTime = 2.1f;
        private static readonly Color Violet = new Color(0.72f, 0.45f, 1f);

        private readonly Queue<Message> queue = new Queue<Message>();
        private float time = ShowTime + 1f;
        private bool lastMinuteShown;

        private void OnEnable() => GameEvents.TowerDestroyed += OnTowerDestroyed;
        private void OnDisable() => GameEvents.TowerDestroyed -= OnTowerDestroyed;

        private void OnTowerDestroyed(Tower tower)
        {
            if (tower.Type == TowerType.Fortress) return; // про кінець матчу скаже екран результату
            bool enemy = tower.Team == Team.Enemy;
            Say(enemy ? "ВОРОЖУ ВЕЖУ ЗНИЩЕНО!" : "ВТРАЧЕНО ВЕЖУ!", enemy ? "Шлях до фортеці відкрито" : "Захищай фортецю",
                enemy ? TeamColors.Player : TeamColors.Enemy);
        }

        private void Say(string text, string details, Color color) =>
            queue.Enqueue(new Message { title = text, subtitle = details, color = color });

        private void Update()
        {
            if (!lastMinuteShown && timer.IsRunning && timer.IsLastMinute)
            {
                lastMinuteShown = true;
                Say("ОСТАННЯ ХВИЛИНА", "Енергія накопичується вдвічі швидше", Violet);
            }

            time += RealTime.Delta;
            if (time > ShowTime && queue.Count > 0 && game.State == MatchState.Playing) Next();

            float enter = Mathf.Clamp01(time / 0.22f), leave = Mathf.Clamp01((ShowTime - time) / 0.3f);
            group.alpha = Mathf.Min(enter, leave);
            float eased = 1f - Mathf.Pow(1f - enter, 3f);
            plate.anchoredPosition = new Vector2(-420f * (1f - eased) + (1f - leave) * 160f + Mathf.Clamp01(time / ShowTime) * 18f, 0f);
        }

        private void Next()
        {
            Message message = queue.Dequeue();
            time = 0f;
            title.text = message.title;
            title.color = Color.Lerp(message.color, Color.white, 0.35f);
            subtitle.text = message.subtitle;
            panel.SetBorder(new Color(message.color.r, message.color.g, message.color.b, 0.9f));
        }
    }
}
