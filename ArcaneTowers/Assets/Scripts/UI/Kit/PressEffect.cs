using UnityEngine;
using UnityEngine.EventSystems;

namespace ArcaneTowers
{
    /// <summary>Кнопка оживає: під курсором трохи більшає, від натискання пружно стискається й клацає.</summary>
    public class PressEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private SoundId sound = SoundId.Click;

        private bool over, down;
        private Spring size;

        /// <summary>Звичайний розмір кнопки: ResponsiveLayout збільшує її на вертикальному екрані.</summary>
        public float BaseScale { get; set; } = 1f;

        public void OnPointerEnter(PointerEventData _) => over = true;
        public void OnPointerExit(PointerEventData _) => over = down = false;
        public void OnPointerDown(PointerEventData _)
        {
            down = true;
            AudioManager.Play(sound);
        }

        public void OnPointerUp(PointerEventData _) => down = false;
        private void OnDisable() => over = down = false;

        private void Update()
        {
            size.Step(down ? -0.06f : over ? 0.035f : 0f, 5f, 0.45f, RealTime.Delta);
            transform.localScale = Vector3.one * (BaseScale * (1f + size.Value));
        }
    }
}
