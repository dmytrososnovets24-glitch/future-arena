using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Налаштування звуку гравця: гучність музики, гучність ефектів, вимкнення музики.
    /// Зберігаються в PlayerPrefs, тож не скидаються після перезапуску гри.
    /// </summary>
    public static class AudioSettingsStore
    {
        private const string MusicVolumeKey = "ArcaneTowers.MusicVolume";
        private const string EffectsVolumeKey = "ArcaneTowers.EffectsVolume";
        private const string MusicMutedKey = "ArcaneTowers.MusicMuted";

        /// <summary>Будь-яке налаштування змінилося.</summary>
        public static event Action Changed;

        /// <summary>Гучність музики від 0 до 1.</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
            set => Save(() => PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)));
        }

        /// <summary>Гучність звукових ефектів від 0 до 1.</summary>
        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat(EffectsVolumeKey, 1f);
            set => Save(() => PlayerPrefs.SetFloat(EffectsVolumeKey, Mathf.Clamp01(value)));
        }

        /// <summary>Музику повністю вимкнено.</summary>
        public static bool MusicMuted
        {
            get => PlayerPrefs.GetInt(MusicMutedKey, 0) == 1;
            set => Save(() => PlayerPrefs.SetInt(MusicMutedKey, value ? 1 : 0));
        }

        /// <summary>Підсумковий множник гучності музики (0, якщо музику вимкнено).</summary>
        public static float EffectiveMusicVolume => MusicMuted ? 0f : MusicVolume;

        /// <summary>Повернути стандартні значення (використовується в тестах).</summary>
        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(MusicVolumeKey);
            PlayerPrefs.DeleteKey(EffectsVolumeKey);
            PlayerPrefs.DeleteKey(MusicMutedKey);
            Changed?.Invoke();
        }

        private static void Save(Action write)
        {
            write();
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;
    }
}
