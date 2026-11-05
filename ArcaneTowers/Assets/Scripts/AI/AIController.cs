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
        private bool configured; // складність застосовано (вибір у меню відбувається вже після Awake)

        public CardPlayer Player => player;

        private void Awake()
        {
            ApplyDifficulty(GameSettings.Difficulty);
            timer = decisionInterval;
        }

        /// <summary>
        /// Рівні складності: Легкий — базовий ШІ, повільний; Звичайний — покращений ШІ;
        /// Складний — покращений ШІ, який приймає рішення частіше. Правила гри однакові для всіх рівнів.
        /// </summary>
        public void ApplyDifficulty(AIDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AIDifficulty.Easy:
                    strategy = new BasicAIStrategy();
                    decisionInterval = 2.6f;
                    intervalJitter = 1.4f;
                    break;
                case AIDifficulty.Normal:
                    strategy = new ScoredAIStrategy();
                    decisionInterval = 1.4f;
                    intervalJitter = 0.8f;
                    break;
                case AIDifficulty.Hard:
                    strategy = new ScoredAIStrategy();
                    decisionInterval = 0.7f;
                    intervalJitter = 0.4f;
                    break;
            }
        }

        /// <summary>Призначити сторону з коду (наприклад, для матчу «ШІ проти ШІ» в тестах).</summary>
        public void Init(CardPlayer side) => player = side;

        /// <summary>Замінити стратегію вручну (наприклад, у тестах балансу).</summary>
        public void SetStrategy(IAIStrategy newStrategy)
        {
            strategy = newStrategy;
            configured = true;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.State != MatchState.Playing) return;

            if (!configured)
            {
                ApplyDifficulty(GameSettings.Difficulty);
                configured = true;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = decisionInterval + Random.value * intervalJitter;

            if (strategy.TryChooseAction(player, out AIAction action))
                player.TryPlay(action.Slot, action.Position);
        }
    }
}
