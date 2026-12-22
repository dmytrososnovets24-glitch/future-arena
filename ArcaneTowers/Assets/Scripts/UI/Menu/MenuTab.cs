using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Кнопка-перемикач: вкладка внизу меню або рівень складності. Вибрана — яскрава й трохи піднята.</summary>
    public class MenuTab : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TechPanel panel;
        [SerializeField] private Text label;
        [Tooltip("Те, що піднімається (іконка вкладки)")]
        [SerializeField] private RectTransform icon;
        [SerializeField] private float lift = 14f;
        [SerializeField] private Color accent = new Color(0.25f, 0.82f, 1f);
        [SerializeField] private GameObject badge;
        [SerializeField] private Text badgeText;

        private static readonly Color IdleTop = new Color(0.10f, 0.16f, 0.27f, 0.92f), IdleBottom = new Color(0.05f, 0.08f, 0.15f, 0.92f);
        private Vector2 iconHome;
        private bool active;
        private Spring move;
        private bool ready;

        public Button Button => button;

        private void Awake() => Remember();

        private void Remember()
        {
            if (ready) return;
            ready = true;
            if (icon != null) iconHome = icon.anchoredPosition;
        }

        public void Show(bool selected)
        {
            Remember();
            active = selected;
            Color deep = Color.Lerp(accent, Color.black, 0.62f), light = Color.Lerp(accent, Color.black, 0.22f);
            panel.SetFill(selected ? new Color(light.r, light.g, light.b, 0.96f) : IdleTop, selected ? new Color(deep.r, deep.g, deep.b, 0.96f) : IdleBottom);
            panel.SetBorder(selected ? Color.Lerp(accent, Color.white, 0.35f) : new Color(accent.r, accent.g, accent.b, 0.28f));
            label.color = selected ? Color.white : new Color(0.68f, 0.78f, 0.90f);
        }

        public void SetBadge(int count)
        {
            if (badge == null) return;
            badge.SetActive(count > 0);
            badgeText.text = count.ToString();
        }

        private void Update()
        {
            if (icon == null) return;
            move.Step(active ? 1f : 0f, 3.6f, 0.5f, RealTime.Delta);
            icon.anchoredPosition = iconHome + Vector2.up * (lift * move.Value);
            icon.localScale = Vector3.one * (1f + 0.16f * move.Value);
        }
    }
}
