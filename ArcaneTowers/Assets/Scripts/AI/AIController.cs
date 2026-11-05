using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Комп'ютерний гравець. Раз на кілька секунд питає стратегію, що зіграти,
    /// і грає карту через той самий CardPlayer, що й людина — з тими самими правилами.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        [SerializeField] private CardPlayer player;
        [Tooltip("Як часто ШІ приймає рішення (секунди)")]
        [SerializeField] private float decisionInterval = 1.5f;
        [Tooltip("Випадкова добавка до інтервалу, щоб ШІ не був передбачуваним")]
        [SerializeField] private float intervalJitter = 1f;

        private IAIStrategy strategy;
        private float timer;

        public CardPlayer Player => player;

        private void Awake()
        {
            strategy = new BasicAIStrategy();
            timer = decisionInterval;
        }

        /// <summary>Призначити сторону з коду (наприклад, для матчу «ШІ проти ШІ» в тестах).</summary>
        public void Init(CardPlayer side) => player = side;

        /// <summary>Замінити стратегію (наприклад, на покращений ШІ).</summary>
        public void SetStrategy(IAIStrategy newStrategy) => strategy = newStrategy;

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.State != MatchState.Playing) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = decisionInterval + Random.value * intervalJitter;

            if (strategy.TryChooseAction(player, out AIAction action))
                player.TryPlay(action.Slot, action.Position);
        }
    }
}
