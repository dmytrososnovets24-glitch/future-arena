using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Слот скрині: порожній або зі скринею, яку можна відкрити.</summary>
    public class ChestSlot : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TechPanel panel;
        [SerializeField] private Image icon;
        [SerializeField] private Text title;
        [SerializeField] private Text action;
        [SerializeField] private TechPanel actionPanel;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.20f);
        private bool full;

        public Button Button => button;

        public static string Title(ChestKind kind)
        {
            switch (kind)
            {
                case ChestKind.Starter: return "ВІТАЛЬНА СКРИНЯ";
                case ChestKind.Cyber: return "КІБЕР-СКРИНЯ";
                case ChestKind.Golden: return "ЗОЛОТА СКРИНЯ";
                case ChestKind.Quantum: return "КВАНТОВА СКРИНЯ";
                default: return "ВІЛЬНИЙ СЛОТ";
            }
        }

        public void Show(ChestKind kind, Sprite sprite)
        {
            full = kind != ChestKind.Empty;
            icon.enabled = full;
            icon.sprite = sprite;
            title.text = Title(kind);
            title.color = full ? Color.white : new Color(0.62f, 0.72f, 0.86f);
            action.text = full ? "ВІДКРИТИ" : "за перемогу в бою";
            action.color = full ? new Color(0.20f, 0.12f, 0.02f) : new Color(0.50f, 0.62f, 0.78f);
            actionPanel.enabled = full;
            panel.SetBorder(full ? new Color(Gold.r, Gold.g, Gold.b, 0.85f) : new Color(0.25f, 0.82f, 1f, 0.22f));
        }

        private void Update()
        {
            // Повна скриня раз на кілька секунд нетерпляче здригається.
            if (!full) return;
            float t = (Time.unscaledTime + transform.GetSiblingIndex() * 0.7f) % 3.4f;
            float shake = t < 0.5f ? Mathf.Sin(t * 42f) * (0.5f - t) * 14f : 0f;
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, shake);
        }
    }
}
