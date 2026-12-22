using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Картка колекції: портрет, рівень, параметри (беруться з даних карти) і кнопка покращення.</summary>
    public class CardTile : MonoBehaviour
    {
        [SerializeField] private CardData card;
        [SerializeField] private Button button;
        [SerializeField] private TechPanel buttonPanel;
        [SerializeField] private Image portrait;
        [SerializeField] private Text levelText;
        [SerializeField] private Text nameText;
        [SerializeField] private Text costText;
        [SerializeField] private Text statNames;
        [SerializeField] private Text statValues;
        [SerializeField] private Text description;
        [SerializeField] private Text priceText;
        [SerializeField] private Graphic flash;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.20f), GoldDark = new Color(0.86f, 0.48f, 0.08f);
        private Spring pop;
        private float glow;

        public CardData Card => card;
        public Button Button => button;

        public void Refresh(int maxLevel)
        {
            int level = PlayerProgress.GetCardLevel(card.displayName);
            portrait.sprite = card.icon;
            nameText.text = card.displayName.ToUpperInvariant();
            costText.text = card.cost.ToString();
            levelText.text = "РІВЕНЬ " + level;
            description.text = card.description;
            Stats(PlayerProgress.GetCardStatMultiplier(card.displayName));

            bool max = level >= maxLevel;
            int price = PlayerProgress.GetUpgradeCost(card.displayName);
            priceText.text = max ? "МАКСИМУМ" : price.ToString();
            bool can = !max && PlayerProgress.Credits >= price;
            buttonPanel.SetFill(can ? Gold : new Color(0.20f, 0.27f, 0.40f), can ? GoldDark : new Color(0.12f, 0.17f, 0.27f));
            priceText.color = can ? new Color(0.20f, 0.11f, 0.02f) : new Color(0.62f, 0.70f, 0.82f);
        }

        private void Stats(float multiplier)
        {
            switch (card)
            {
                case UnitCardData unitCard:
                    UnitData u = unitCard.unit;
                    statNames.text = "HP\nШКОДА\nДАЛЬНІСТЬ\nБ'Є";
                    statValues.text = $"{Mathf.Round(u.maxHp * multiplier):0}\n{Mathf.Round(u.damage * multiplier):0}\n{u.attackRange:0.#}\n{Targets(u)}";
                    break;
                case FireballCardData strike:
                    statNames.text = "ШКОДА\nСПОРУДАМ\nРАДІУС\nЗАТРИМКА";
                    statValues.text = $"{strike.damage:0}\n{strike.buildingDamageFactor * 100f:0} %\n{strike.radius:0.#}\n{strike.travelTime:0.#} с";
                    break;
                case HealCardData heal:
                    statNames.text = "РЕМОНТ\nТРИВАЄ\nРАДІУС\nДІЄ НА";
                    statValues.text = $"+{heal.totalHeal:0} HP\n{heal.duration:0.#} с\n{heal.radius:0.#}\nсвоїх";
                    break;
            }
        }

        private static string Targets(UnitData unit)
        {
            if (unit.targets == TargetMask.Buildings) return "споруди";
            return (unit.targets & TargetMask.Air) != 0 ? "усіх" : "наземних";
        }

        /// <summary>Картка підскакує й спалахує після покращення.</summary>
        public void Celebrate()
        {
            pop.Kick(6f);
            glow = 1f;
        }

        private void Update()
        {
            pop.Step(0f, 3f, 0.35f, RealTime.Delta);
            transform.localScale = Vector3.one * (1f + pop.Value * 0.3f);
            glow = Mathf.MoveTowards(glow, 0f, RealTime.Delta * 2.2f);
            flash.color = new Color(1f, 0.92f, 0.6f, glow * glow * 0.8f);
        }
    }
}
