using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Час, що йде й на паузі, і під час уповільнення: для інтерфейсу, камери й меню. Дуже довгий кадр
    /// (завантаження сцени) обрізається, щоб анімація не «перестрибувала».
    /// </summary>
    public static class RealTime
    {
        public static float Delta => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        /// <summary>Секунди від запуску гри.</summary>
        public static float Now => Time.unscaledTime;
    }
}
