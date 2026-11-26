using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>Пауза й налаштування звуку на справжній сцені.</summary>
    public class SettingsPlayModeTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            AudioSettingsStore.ResetToDefaults();
        }

        private static SettingsPanel Panel => Object.FindAnyObjectByType<SettingsPanel>();

        [UnityTest]
        public IEnumerator OpeningSettingsDuringMatch_PausesGame_ClosingResumes()
        {
            yield return TestScene.Load(startMatch: true);
            yield return null; // Start() панелі

            float before = MatchTimer.Instance.Remaining;
            Panel.Open();
            Assert.IsTrue(GameManager.Instance.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(before, MatchTimer.Instance.Remaining, 0.01f, "На паузі таймер стоїть");

            string dir = System.Environment.GetEnvironmentVariable("ARCANE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(dir))
                CameraCapture.SavePng(Camera.main, System.IO.Path.Combine(dir, "settings.png"));

            Panel.Close();
            Assert.IsFalse(GameManager.Instance.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator OpeningSettingsFromMenu_DoesNotStartOrPause()
        {
            yield return TestScene.Load(stayInMenu: true);
            yield return null;

            Panel.Open();
            Assert.IsTrue(Panel.IsOpen);
            Assert.IsFalse(GameManager.Instance.IsPaused);
            Assert.AreEqual(MatchState.Menu, GameManager.Instance.State);
            Panel.Close();
        }

        [UnityTest]
        public IEnumerator MutingMusic_FadesMusicSourcesToSilence()
        {
            yield return TestScene.Load(startMatch: true);
            AudioSettingsStore.MusicMuted = true;
            yield return new WaitForSecondsRealtime(2f); // плавне згасання

            foreach (AudioSource source in Object.FindAnyObjectByType<AudioManager>().GetComponentsInChildren<AudioSource>())
                if (source.loop) Assert.AreEqual(0f, source.volume, 0.001f, "Музика має повністю стихнути");
        }
    }
}
