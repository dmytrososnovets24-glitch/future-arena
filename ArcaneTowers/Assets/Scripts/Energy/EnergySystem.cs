using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Енергія однієї сторони (розділ 4): максимум 10, на старті 5,
    /// +1 за 2 с, в останню хвилину +1 за 1 с. Окремий екземпляр для гравця і для ШІ.
    /// </summary>
    public class EnergySystem : MonoBehaviour
    {
        [SerializeField] private float max = 10f;
        [SerializeField] private float startAmount = 5f;
        [SerializeField] private float secondsPerEnergy = 2f;
        [SerializeField] private float lastMinuteSecondsPerEnergy = 1f;

        public float Max => max;
        public float Current { get; private set; }

        /// <summary>Ціла кількість енергії (те, що показуємо гравцю).</summary>
        public int Whole => Mathf.FloorToInt(Current + 0.0001f);

        private void Awake() => ResetToStart();

        public void ResetToStart() => Current = startAmount;

        private void Update()
        {
            MatchTimer timer = MatchTimer.Instance;
            if (timer != null && !timer.IsRunning) return;

            Regenerate(Time.deltaTime, timer != null && timer.IsLastMinute);
        }

        /// <summary>Накопичення енергії за dt секунд. Повний запас далі не росте.</summary>
        public void Regenerate(float deltaTime, bool lastMinute)
        {
            float interval = lastMinute ? lastMinuteSecondsPerEnergy : secondsPerEnergy;
            Current = Mathf.Min(max, Current + deltaTime / interval);
        }

        public bool CanSpend(int cost) => Current + 0.0001f >= cost;

        /// <summary>Списує енергію, якщо її достатньо. Повертає false, якщо не вистачає.</summary>
        public bool TrySpend(int cost)
        {
            if (!CanSpend(cost)) return false;
            Current = Mathf.Max(0f, Current - cost);
            return true;
        }
    }
}
