using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Одна карта в руці гравця: іконка, назва, вартість, підсвітка вибору.</summary>
    public class CardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text costText;
        [SerializeField] private GameObject selectionFrame;
        [SerializeField] private CanvasGroup canvasGroup;

        private int slot;
        private PlayerInputController input;

        public void Init(int slotIndex, PlayerInputController controller)
        {
            slot = slotIndex;
            input = controller;
            button.onClick.AddListener(() => input.SelectSlot(slot));
        }

        /// <summary>Оновлює вигляд карти. affordable = чи вистачає енергії.</summary>
        public void Show(CardData card, bool affordable, bool selected)
        {
            icon.sprite = card.icon;
            icon.color = card.color;
            icon.transform.localScale = Vector3.one * card.iconScale;
            nameText.text = card.displayName;
            costText.text = card.cost.ToString();

            canvasGroup.alpha = affordable ? 1f : 0.45f;
            selectionFrame.SetActive(selected);
            transform.localScale = Vector3.one * (selected ? 1.08f : 1f);
        }
    }
}
