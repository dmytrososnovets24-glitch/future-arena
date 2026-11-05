using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Таймер матчу: 4 хвилини (розділ 2). Остання хвилина — подвійна швидкість енергії.
    /// </summary>
    public class MatchTimer : MonoBehaviour
    {
        public static MatchTimer Instance { get; private set; }

        [SerializeField] private float duration = 240f;
        [Tooltip("Скільки секунд до кінця енергія йде вдвічі швидше")]
        [SerializeField] private float doubleEnergyTime = 60f;
        [SerializeField] private bool startOnAwake = true;

        public float Duration => duration;
        public float Remaining { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsLastMinute => Remaining <= doubleEnergyTime;

        /// <summary>Час вийшов.</summary>
        public event Action Finished;

        private void Awake()
        {
            Instance = this;
            Remaining = duration;
            IsRunning = startOnAwake;
        }

        public void StartTimer()
        {
            Remaining = duration;
            IsRunning = true;
        }

        public void Stop() => IsRunning = false;

        /// <summary>Встановити залишок часу (для тестів і налагодження).</summary>
        public void SetRemaining(float seconds) => Remaining = Mathf.Clamp(seconds, 0f, duration);

        private void Update()
        {
            if (!IsRunning) return;

            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            if (Remaining <= 0f)
            {
                IsRunning = false;
                Finished?.Invoke();
            }
        }

        /// <summary>Секунди у вигляді «3:05».</summary>
        public static string Format(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
