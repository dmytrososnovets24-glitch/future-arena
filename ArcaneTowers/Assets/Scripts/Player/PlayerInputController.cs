using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// Керування гравця: вибір карти (клік по карті або клавіші 1–4) і установка кліком на полі.
    /// Права кнопка миші або Esc — скасувати вибір. Сама гра карти йде через CardPlayer.
    /// </summary>
    public class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private CardPlayer player;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private UIManager ui;
        [Tooltip("Підсвітка своєї половини поля, коли вибрано військо")]
        [SerializeField] private SpriteRenderer placementHighlight;
        [Tooltip("Коло під курсором: місце появи війська або радіус заклинання")]
        [SerializeField] private SpriteRenderer cursorPreview;

        private static readonly Color ValidColor = new Color(0.4f, 1f, 0.5f, 0.35f);
        private static readonly Color InvalidColor = new Color(1f, 0.3f, 0.3f, 0.35f);

        /// <summary>Номер вибраного слота руки або -1.</summary>
        public int SelectedSlot { get; private set; } = -1;

        public CardData SelectedCard => SelectedSlot >= 0 ? player.Deck.Hand[SelectedSlot] : null;

        public void SelectSlot(int slot)
        {
            SelectedSlot = SelectedSlot == slot ? -1 : slot; // повторний вибір — скасування
            GameEvents.RaiseCardSelected(SelectedSlot);
        }

        public void ClearSelection() => SelectedSlot = -1;

        private void Update()
        {
            HandleKeyboard();
            HandleMouse();
            UpdatePreview();
        }

        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) SelectSlot(0);
            if (keyboard.digit2Key.wasPressedThisFrame) SelectSlot(1);
            if (keyboard.digit3Key.wasPressedThisFrame) SelectSlot(2);
            if (keyboard.digit4Key.wasPressedThisFrame) SelectSlot(3);
            if (keyboard.escapeKey.wasPressedThisFrame) ClearSelection();
        }

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || SelectedSlot < 0) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClearSelection();
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return; // клік по UI

            Vector2 point = MouseWorldPosition(mouse);
            CardData card = SelectedCard;

            PlayResult result = player.TryPlay(SelectedSlot, point);
            if (result != PlayResult.Success) GameEvents.RaisePlayRejected(result);

            switch (result)
            {
                case PlayResult.Success:
                    ClearSelection();
                    break;
                case PlayResult.NotEnoughEnergy:
                    ui.ShowHint($"Недостатньо енергії: потрібно {card.cost}");
                    break;
                case PlayResult.InvalidPosition:
                    ui.ShowHint(card.IsSpell
                        ? "Заклинання діє лише в межах арени"
                        : "Військо можна ставити лише на своїй половині поля");
                    break;
                case PlayResult.MatchNotRunning:
                    bool countdown = GameManager.Instance != null && GameManager.Instance.State == MatchState.Countdown;
                    ui.ShowHint(countdown ? "Зачекайте початку бою" : "Матч завершено");
                    break;
            }
        }

        private void UpdatePreview()
        {
            CardData card = SelectedCard;
            Mouse mouse = Mouse.current;

            if (placementHighlight != null)
                placementHighlight.enabled = card != null && !card.IsSpell;

            if (cursorPreview == null) return;

            bool show = card != null && mouse != null;
            cursorPreview.enabled = show;
            if (!show) return;

            Vector2 point = MouseWorldPosition(mouse);
            cursorPreview.transform.position = point;

            float diameter = card is SpellCardData spell ? spell.radius * 2f : 1.2f;
            cursorPreview.transform.localScale = Vector3.one * diameter;

            bool valid = card.CanPlaceAt(point, player.Team) && player.Energy.CanSpend(card.cost);
            cursorPreview.color = valid ? ValidColor : InvalidColor;
        }

        private Vector2 MouseWorldPosition(Mouse mouse)
        {
            Vector2 screen = mouse.position.ReadValue();
            return worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
        }
    }
}
