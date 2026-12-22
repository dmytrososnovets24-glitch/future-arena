using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Рахунок угорі екрана: скільки ворожих споруд зруйнував гравець (ліворуч, блакитні значки) і скільки
    /// своїх втратив (праворуч, червоні). Значок споруди «загоряється», коли її зруйновано.
    /// </summary>
    public class TowerScoreView : MonoBehaviour
    {
        [Tooltip("Значки зруйнованих гравцем ворожих споруд (зліва направо)")]
        [SerializeField] private Graphic[] playerScore;
        [Tooltip("Значки зруйнованих ворогом споруд гравця")]
        [SerializeField] private Graphic[] enemyScore;
        [SerializeField] private Text playerCount;
        [SerializeField] private Text enemyCount;

        private static readonly Color Unlit = new Color(0.40f, 0.48f, 0.62f, 0.45f);
        private int byPlayer;
        private int byEnemy;
        private Transform popping; // значок і число, що щойно «загорілися»
        private Spring pop;

        private void OnEnable() => GameEvents.TowerDestroyed += OnTowerDestroyed;
        private void OnDisable() => GameEvents.TowerDestroyed -= OnTowerDestroyed;

        private void Start() => Refresh();

        private void OnTowerDestroyed(Tower tower)
        {
            // Зруйновано ворожу споруду — очко гравцю, свою — очко ворогу.
            bool mine = tower.Team == Team.Enemy;
            int index = mine ? byPlayer++ : byEnemy++;
            Graphic[] icons = mine ? playerScore : enemyScore;
            if (popping != null) popping.localScale = Vector3.one;
            popping = index < icons.Length ? icons[index].transform : null;
            pop.Kick(14f);
            Refresh();
        }

        private void Update()
        {
            if (popping == null) return;
            pop.Step(0f, 2.8f, 0.35f, RealTime.Delta);
            popping.localScale = Vector3.one * (1f + Mathf.Max(-0.4f, pop.Value));
        }

        private void Refresh()
        {
            Show(playerScore, byPlayer, TeamColors.Player);
            Show(enemyScore, byEnemy, TeamColors.Enemy);
            playerCount.text = byPlayer.ToString();
            enemyCount.text = byEnemy.ToString();
        }

        private static void Show(Graphic[] icons, int count, Color lit)
        {
            for (int i = 0; i < icons.Length; i++) icons[i].color = i < count ? lit : Unlit;
        }
    }
}
