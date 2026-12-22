using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Числа шкоди й лікування над тими, хто їх отримав. Слухає GameEvents — правила гри про числа не знають.
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        [Tooltip("Від якої шкоди число велике й помаранчеве (орбітальний удар, залп Меха)")]
        [SerializeField] private float bigHit = 150f;

        private static readonly Color DamageColor = Color.white;
        private static readonly Color BigDamageColor = new Color(1f, 0.71f, 0.23f);
        private static readonly Color HealColor = new Color(0.45f, 1f, 0.70f);

        private readonly Dictionary<Health, FloatingNumber> last = new Dictionary<Health, FloatingNumber>();
        private FloatingNumber sample;

        private void Awake() => sample = FloatingNumber.CreateSample(transform);
        private void OnEnable() => GameEvents.HealthDelta += OnHealthDelta;
        private void OnDisable() => GameEvents.HealthDelta -= OnHealthDelta;

        private void OnHealthDelta(Health health, float delta)
        {
            if (CameraRig.Instance == null) return;
            bool heal = delta > 0f;
            bool big = !heal && -delta >= bigHit;
            // Звичайні влучання поспіль складаємо в одне число, інакше в гущі бою висить каша з цифр.
            if (!big && last.TryGetValue(health, out FloatingNumber number) && number != null && number.TryAdd(delta)) return;
            Color color = heal ? HealColor : big ? BigDamageColor : DamageColor;

            // Над смужкою HP юніта або перед стіною споруди (нижче її смужки).
            Vector3 place = Field.Point(health.Position, health.AimHeight + 0.6f);
            if (health.Layer != UnitLayer.Building)
                place = Field.Point(health.Position, health.Top) + CameraRig.Instance.transform.up * (HealthBar.Gap + 0.42f);
            number = sample.Spawn(delta, place, color, big ? 0.85f : 0.54f);
            if (!big) last[health] = number;
        }
    }
}
