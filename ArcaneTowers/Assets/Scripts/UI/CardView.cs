using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Одна карта в руці гравця: портрет, назва, вартість, підсвітка вибору.
    /// Коли енергії не вистачає, вікно карти знизу затягує темна завіса — її висота показує,
    /// скільки енергії ще бракує. Вибрана карта піднімається над рядом. Карту можна клікнути або перетягнути на поле.
    /// </summary>
    public class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text costText;
        [SerializeField] private GameObject selectionFrame;
        [Tooltip("Темна завіса у вікні карти (точка опори — внизу)")]
        [SerializeField] private RectTransform shade;
        [SerializeField] private float shadeHeight = 168f;
        [SerializeField] private float liftWhenSelected = 26f;

        private int slot;
        private PlayerInputController input;
        private RectTransform rect;
        private Vector2 basePosition;
        private CardData shown;
        private Spring lift, punch; // пружини: підйом вибраної карти і «стрибок» нової

        public void Init(int slotIndex, PlayerInputController controller)
        {
            slot = slotIndex;
            input = controller;
            rect = (RectTransform)transform;
            basePosition = rect.anchoredPosition;
            button.onClick.AddListener(() => input.SelectSlot(slot));
        }

        public void OnBeginDrag(PointerEventData _) => input.BeginDrag(slot);
        public void OnDrag(PointerEventData _) { } // потрібен, щоб система подій вважала карту «перетяжною»
        public void OnEndDrag(PointerEventData _) => input.EndDrag();

        /// <summary>Оновлює вигляд карти. energy — скільки енергії зараз у гравця.</summary>
        public void Show(CardData card, float energy, bool selected)
        {
            if (shown != card)
            {
                if (shown != null) punch.Kick(5f); // на місце зіграної карти прийшла нова
                shown = card;
                icon.sprite = card.icon;
                nameText.text = card.displayName;
                costText.text = card.cost.ToString();
            }

            float missing = card.cost > 0 ? Mathf.Clamp01((card.cost - energy) / card.cost) : 0f;
            shade.sizeDelta = new Vector2(shade.sizeDelta.x, shadeHeight * missing);
            icon.color = missing > 0f ? new Color(0.62f, 0.66f, 0.78f) : Color.white;

            selectionFrame.SetActive(selected);
            float dt = RealTime.Delta;
            lift.Step(selected ? 1f : 0f, 4.5f, 0.55f, dt);
            punch.Step(0f, 3.4f, 0.4f, dt);
            rect.anchoredPosition = basePosition + Vector2.up * (liftWhenSelected * lift.Value);
            rect.localScale = Vector3.one * (1f + lift.Value * 0.05f + punch.Value * 0.35f);
        }
    }
}
