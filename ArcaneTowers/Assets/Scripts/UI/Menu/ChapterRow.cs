using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Рядок глави в списку: номер, назва, сектор і стан (пройдено, доступно, закрито).</summary>
    public class ChapterRow : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TechPanel panel;
        [SerializeField] private Text number;
        [SerializeField] private Text title;
        [SerializeField] private Text sector;
        [SerializeField] private TechIcon state;

        private static readonly Color Neon = new Color(0.25f, 0.82f, 1f), Green = new Color(0.40f, 1f, 0.62f);

        public Button Button => button;

        public void Show(StoryChapter chapter, bool unlocked, bool cleared, bool selected)
        {
            number.text = chapter.Number.ToString();
            // «Глава 1 • Прорив периметра» → назва без номера: номер уже стоїть ліворуч.
            int dot = chapter.Title.IndexOf('•');
            title.text = dot >= 0 ? chapter.Title.Substring(dot + 1).Trim() : chapter.Title;
            sector.text = chapter.SectorName;
            title.color = unlocked ? Color.white : new Color(0.55f, 0.62f, 0.74f);
            state.Shape = cleared ? IconShape.Check : unlocked ? IconShape.Play : IconShape.Lock;
            state.color = cleared ? Green : unlocked ? new Color(1f, 0.78f, 0.24f) : new Color(0.45f, 0.53f, 0.66f);
            panel.SetBorder(selected ? Color.Lerp(Neon, Color.white, 0.4f) : new Color(Neon.r, Neon.g, Neon.b, unlocked ? 0.35f : 0.15f));
            panel.SetFill(selected ? new Color(0.12f, 0.36f, 0.58f, 0.96f) : new Color(0.10f, 0.16f, 0.27f, 0.92f),
                selected ? new Color(0.05f, 0.17f, 0.32f, 0.96f) : new Color(0.05f, 0.08f, 0.15f, 0.92f));
        }
    }
}
