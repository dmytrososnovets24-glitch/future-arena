using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Якість графіки: висока, середня або низька (рівні створює RenderSetup). У режимі «авто» гра починає
    /// з високої, міряє час кадру й сама знижує рівень, якщо комп'ютер не встигає.
    /// </summary>
    public class GraphicsQuality : MonoBehaviour
    {
        private const string Key = "ArcaneTowers.Graphics"; // −1 — авто, інакше номер рівня
        private const float Window = 2.5f;                  // стільки секунд усереднюємо час кадру
        private const float SlowFrame = 1f / 42f;           // повільніше за 42 кадри на секунду — уже помітно

        private static readonly string[] Names = { "низька", "середня", "висока" };

        public static event Action Changed;

        private float time;
        private int frames;

        public static bool Auto => PlayerPrefs.GetInt(Key, -1) < 0;

        /// <summary>Підпис для кнопки в налаштуваннях.</summary>
        public static string Title
        {
            get
            {
                string level = Names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Names.Length - 1)];
                return Auto ? $"Графіка: авто ({level})" : $"Графіка: {level}";
            }
        }

        /// <summary>Наступний варіант по колу: авто → висока → середня → низька → авто.</summary>
        public static void Next()
        {
            int choice = PlayerPrefs.GetInt(Key, -1);
            PlayerPrefs.SetInt(Key, choice < 0 ? Names.Length - 1 : choice - 1);
            PlayerPrefs.Save();
            Apply(Auto ? Names.Length - 1 : PlayerPrefs.GetInt(Key));
        }

        private static void Apply(int level)
        {
            QualitySettings.SetQualityLevel(level, true);
            Changed?.Invoke();
        }

        private void Start()
        {
            // У редакторі рівень обирають у Project Settings → Quality.
            if (!Application.isEditor && !Auto) Apply(PlayerPrefs.GetInt(Key));
            time = -Window; // перші секунди вантажаться шейдери — не рахуємо
        }

        private void Update()
        {
            if (Application.isEditor || !Auto || !Application.isFocused) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.3f) return; // разова затримка: завантаження чи перетягування вікна
            time += dt;
            if (time < 0f) return;
            frames++;
            if (time < Window) return;

            float average = time / frames;
            int level = QualitySettings.GetQualityLevel();
            if (average > SlowFrame && level > 0)
            {
                Debug.Log($"[Future Arena] {average * 1000f:0.0} мс на кадр — графіка: {Names[level - 1]}");
                Apply(level - 1);
                time = -1f;
            }
            else time = 0f;
            frames = 0;
        }
    }
}
