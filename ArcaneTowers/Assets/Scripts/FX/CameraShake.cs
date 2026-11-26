using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Тряска камери (вибухи, руйнування башт). Сила згасає сама.</summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float decay = 3f;
        [SerializeField] private float maxOffset = 0.6f;

        private Vector3 basePosition;
        private float trauma;

        private void Awake()
        {
            basePosition = transform.localPosition;
        }

        /// <summary>Нова «спокійна» позиція камери (після зміни розкладки екрана).</summary>
        public void SetBasePosition(Vector3 localPosition) => basePosition = localPosition;

        /// <summary>Додати тряску: 0.3 — легка, 1 — сильна.</summary>
        public void Shake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            if (trauma <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }

            // Квадрат «травми» дає м'якший кінець тряски.
            float strength = trauma * trauma * maxOffset;
            float t = Time.unscaledTime * 25f;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * 2f * strength;
            transform.localPosition = basePosition + offset;

            trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
        }
    }
}
