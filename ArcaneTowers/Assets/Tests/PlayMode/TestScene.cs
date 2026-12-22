using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Tests
{
    /// <summary>Спільні кроки для PlayMode-тестів: завантаження сцени, керування ШІ та часом.</summary>
    public static class TestScene
    {
        /// <summary>
        /// Завантажує Main і проходить головне меню (стан Countdown).
        /// За замовчуванням вимикає ШІ, щоб він не заважав перевірці; startMatch — одразу бій без відліку.
        /// </summary>
        public static IEnumerator Load(bool disableAi = true, bool startMatch = false, bool stayInMenu = false)
        {
            PlayerProgress.SuppressMatchRecording = true;
            AudioListener.volume = 0f; // тести працюють беззвучно
            GameSettings.SkipMenuOnce = false;
            GameSettings.Difficulty = AIDifficulty.Normal;
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;

            if (disableAi)
                foreach (AIController ai in Object.FindObjectsByType<AIController>(FindObjectsSortMode.None))
                    ai.enabled = false;

            if (stayInMenu) yield break;

            if (startMatch) GameManager.Instance.BeginMatchNow();
            else GameManager.Instance.StartFromMenu();
        }

        public static CardPlayer Side(Team team) =>
            Object.FindObjectsByType<CardPlayer>(FindObjectsSortMode.None).First(p => p.Team == team);

        public static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }

        /// <summary>Чекає задану кількість ігрових секунд.</summary>
        public static IEnumerator Wait(float gameSeconds)
        {
            float elapsed = 0f;
            while (elapsed < gameSeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }
}
