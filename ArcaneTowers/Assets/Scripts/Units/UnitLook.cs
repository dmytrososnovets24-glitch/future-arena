using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Кадрова анімація: послідовність спрайтів із заданою швидкістю.</summary>
    [Serializable]
    public class SpriteClip
    {
        public Sprite[] frames = new Sprite[0];
        [Tooltip("Кадрів на секунду")]
        public float fps = 12f;

        public bool IsEmpty => frames == null || frames.Length == 0;
        public float Duration => IsEmpty ? 0f : frames.Length / Mathf.Max(0.01f, fps);

        /// <summary>Кадр для моменту time (з повтором або з зупинкою на останньому кадрі).</summary>
        public Sprite FrameAt(float time, bool loop)
        {
            if (IsEmpty) return null;
            int index = Mathf.FloorToInt(time * fps);
            index = loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
            return frames[Mathf.Max(0, index)];
        }
    }

    /// <summary>
    /// Вигляд юніта для однієї команди: анімації (стоїть, іде, атакує, отримав удар) і надгробок.
    /// Ассети лежать у Assets/Data/Looks. Окремі ассети для гравця і для ворога.
    /// </summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Unit Look", fileName = "UnitLook")]
    public class UnitLook : ScriptableObject
    {
        public SpriteClip idle = new SpriteClip();
        public SpriteClip walk = new SpriteClip();
        public SpriteClip attack = new SpriteClip();
        public SpriteClip hurt = new SpriteClip();

        [Tooltip("Надгробок, що з'являється на місці загиблого юніта")]
        public Sprite grave;

        [Tooltip("Персонаж на кадрах дивиться праворуч")]
        public bool facesRight = true;

        /// <summary>Перший кадр «стоїть» — для іконки карти.</summary>
        public Sprite Portrait => idle.IsEmpty ? null : idle.frames[0];
    }
}
