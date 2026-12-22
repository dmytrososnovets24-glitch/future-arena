using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Вкладка «Карти»: шість карт колоди, їхні параметри й покращення за зароблені енергокомірки.</summary>
    public class MenuCards : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;
        [SerializeField] private CardTile[] tiles;

        private const int MaxLevel = 10;
        private static readonly string[] Names = { "Тінь", "Спектр", "Мех-01", "Оса", "Орбітальний удар", "Ремонтне поле" };

        private void Start()
        {
            foreach (CardTile tile in tiles)
            {
                CardTile current = tile;
                tile.Button.onClick.AddListener(() => Upgrade(current));
            }
            PlayerProgress.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => PlayerProgress.Changed -= Refresh;

        private void Refresh()
        {
            foreach (CardTile tile in tiles) tile.Refresh(MaxLevel);
        }

        /// <summary>Скільки карт гравець може покращити просто зараз.</summary>
        public static int UpgradableCount()
        {
            int count = 0;
            foreach (string card in Names)
                if (PlayerProgress.GetCardLevel(card) < MaxLevel && PlayerProgress.Credits >= PlayerProgress.GetUpgradeCost(card)) count++;
            return count;
        }

        private void Upgrade(CardTile tile)
        {
            string card = tile.Card.displayName;
            if (PlayerProgress.TryUpgradeCard(card, out int level, out int cost))
            {
                tile.Celebrate();
                AudioManager.Play(SoundId.Upgrade);
                menu.ShowToast($"«{card}» — рівень {level}: HP і шкода +5 %");
            }
            else
            {
                AudioManager.Play(SoundId.Reject);
                menu.ShowToast(PlayerProgress.GetCardLevel(card) >= MaxLevel
                    ? $"«{card}» уже має найвищий рівень"
                    : $"Потрібно {cost} енергокомірок — зіграй бій або відкрий скриню");
            }
        }
    }
}
