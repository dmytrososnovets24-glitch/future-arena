using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// Керування гравця. Карту вибирають кліком або клавішами 1–4, а ставлять кліком на полі; можна й просто
    /// перетягнути карту на поле. Права кнопка миші або Esc — скасувати вибір. Сама гра карти йде через CardPlayer.
    /// </summary>
    public class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private CardPlayer player;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private UIManager ui;
        [Tooltip("Підказка на полі: своя половина, коло під курсором, голограма юніта")]
        [SerializeField] private PlacementGuide guide;

        private bool dragging;

        /// <summary>Номер вибраного слота руки або -1.</summary>
        public int SelectedSlot { get; private set; } = -1;

        public CardData SelectedCard => SelectedSlot >= 0 ? player.Deck.Hand[SelectedSlot] : null;

        public void SelectSlot(int slot)
        {
            SelectedSlot = SelectedSlot == slot ? -1 : slot; // повторний вибір — скасування
            GameEvents.RaiseCardSelected(SelectedSlot);
        }

        public void ClearSelection() => SelectedSlot = -1;

        /// <summary>Карту почали тягнути з руки.</summary>
        public void BeginDrag(int slot)
        {
            if (SelectedSlot != slot) SelectSlot(slot);
            dragging = true;
        }

        /// <summary>Карту відпустили: над полем — грає, над панеллю карт — просто лишається вибраною.</summary>
        public void EndDrag()
        {
            dragging = false;
            if (Mouse.current != null && SelectedSlot >= 0 && !PointerOverUi()) PlaySelected(PointerOnField());
        }

        private void Update()
        {
            HandleKeyboard();
            HandleMouse();
            UpdateGuide();
        }

        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) SelectSlot(0);
            if (keyboard.digit2Key.wasPressedThisFrame) SelectSlot(1);
            if (keyboard.digit3Key.wasPressedThisFrame) SelectSlot(2);
            if (keyboard.digit4Key.wasPressedThisFrame) SelectSlot(3);
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SelectedSlot >= 0) ClearSelection();
                else
                {
                    var settings = FindFirstObjectByType<SettingsPanel>();
                    if (settings != null && GameManager.Instance != null &&
                        (GameManager.Instance.State == MatchState.Countdown || GameManager.Instance.State == MatchState.Playing))
                        settings.TogglePause();
                }
            }
        }

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || SelectedSlot < 0 || dragging) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClearSelection();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !PointerOverUi()) PlaySelected(PointerOnField());
        }

        private void PlaySelected(Vector2 point)
        {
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

        private void UpdateGuide()
        {
            CardData card = SelectedCard;
            if (card == null || Mouse.current == null || PointerOverUi())
            {
                guide.Hide();
                return;
            }
            Vector2 point = PointerOnField();
            bool valid = card.CanPlaceAt(point, player.Team) && player.Energy.CanSpend(card.cost);
            if (valid && card is UnitCardData army) point = Arena.FreeSpot(point, army.unit.bodyRadius); // стане поруч зі спорудою, а не в ній
            guide.Show(card, point, valid);
        }

        private static bool PointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private Vector2 PointerOnField() => cameraRig.ScreenToField(Mouse.current.position.ReadValue());
    }
}
