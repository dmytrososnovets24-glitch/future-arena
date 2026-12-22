using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Перехід між меню й боєм: дві броньовані стулки з'їжджаються, за ними змінюється кадр, і вони роз'їжджаються.
    /// Після завантаження сцени стулки відчиняються самі.
    /// </summary>
    public class ScreenDoors : MonoBehaviour
    {
        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;
        [Tooltip("Спалах на стику, коли стулки вдаряються")]
        [SerializeField] private Graphic flash;
        [SerializeField] private float closeTime = 0.22f;
        [SerializeField] private float openTime = 0.45f;

        private float closed = 1f;   // 1 — зачинено, 0 — відчинено
        private bool closing;
        private float hold = 0.12f;  // коротка пауза, поки сцена «прокидається»
        private Action whenClosed;
        private float hit;           // 1 — щойно вдарились, далі згасає

        public static ScreenDoors Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            Place();
        }

        /// <summary>Зачинити стулки, виконати дію (змінити кадр) і відчинити.</summary>
        public void Cover(Action action)
        {
            whenClosed += action;
            if (!closing) AudioManager.Play(SoundId.DoorsClose);
            closing = true;
        }

        private void Update()
        {
            float dt = RealTime.Delta; // перший кадр після завантаження буває довгим
            if (closing)
            {
                closed = Mathf.MoveTowards(closed, 1f, dt / closeTime);
                if (closed >= 1f)
                {
                    closing = false;
                    hold = 0.22f;
                    hit = 1f;
                    Action action = whenClosed;
                    whenClosed = null;
                    action?.Invoke();
                }
            }
            else if (hold > 0f)
            {
                hold -= dt;
                if (hold <= 0f) AudioManager.Play(SoundId.DoorsOpen);
            }
            else closed = Mathf.MoveTowards(closed, 0f, dt / openTime);
            hit = Mathf.MoveTowards(hit, 0f, dt / 0.32f);
            Place();
        }

        private void Place()
        {
            bool visible = closed > 0f;
            if (left.gameObject.activeSelf != visible)
            {
                left.gameObject.SetActive(visible);
                right.gameObject.SetActive(visible);
                flash.gameObject.SetActive(visible);
            }
            if (!visible) return;
            // Рушають повільно, далі — швидше; зачиняються з розгону.
            float shift = closing ? 1f - closed * closed : Mathf.SmoothStep(0f, 1f, 1f - closed);
            float half = ((RectTransform)transform).rect.width * 0.5f + 160f;
            left.sizeDelta = right.sizeDelta = new Vector2(half, 0f);
            // Від удару стулки ледь здригаються.
            float shake = Mathf.Sin(hit * 34f) * hit * hit * 9f;
            left.anchoredPosition = new Vector2(-half * shift, shake);
            right.anchoredPosition = new Vector2(half * shift, shake);
            Color color = flash.color;
            color.a = hit * hit * 0.8f;
            flash.color = color;
        }
    }
}
