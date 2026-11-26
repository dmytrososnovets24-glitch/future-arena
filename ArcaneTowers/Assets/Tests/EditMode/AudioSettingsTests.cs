using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    /// <summary>Налаштування звуку: межі значень, вимкнення музики, збереження.</summary>
    public class AudioSettingsTests
    {
        [SetUp]
        public void SetUp() => AudioSettingsStore.ResetToDefaults();

        [TearDown]
        public void TearDown() => AudioSettingsStore.ResetToDefaults();

        [Test]
        public void Defaults_AreFullVolume_MusicOn()
        {
            Assert.AreEqual(1f, AudioSettingsStore.MusicVolume, 0.001f);
            Assert.AreEqual(1f, AudioSettingsStore.EffectsVolume, 0.001f);
            Assert.IsFalse(AudioSettingsStore.MusicMuted);
        }

        [Test]
        public void Volumes_AreClampedToZeroOne()
        {
            AudioSettingsStore.MusicVolume = 2f;
            AudioSettingsStore.EffectsVolume = -1f;
            Assert.AreEqual(1f, AudioSettingsStore.MusicVolume, 0.001f);
            Assert.AreEqual(0f, AudioSettingsStore.EffectsVolume, 0.001f);
        }

        [Test]
        public void Muting_MakesEffectiveMusicVolumeZero_AndKeepsSliderValue()
        {
            AudioSettingsStore.MusicVolume = 0.6f;
            AudioSettingsStore.MusicMuted = true;
            Assert.AreEqual(0f, AudioSettingsStore.EffectiveMusicVolume, 0.001f);
            Assert.AreEqual(0.6f, AudioSettingsStore.MusicVolume, 0.001f, "Після ввімкнення повернеться та сама гучність");

            AudioSettingsStore.MusicMuted = false;
            Assert.AreEqual(0.6f, AudioSettingsStore.EffectiveMusicVolume, 0.001f);
        }

        [Test]
        public void Changed_IsRaisedOnEveryChange()
        {
            int calls = 0;
            void Handler() => calls++;
            AudioSettingsStore.Changed += Handler;
            AudioSettingsStore.MusicVolume = 0.5f;
            AudioSettingsStore.EffectsVolume = 0.5f;
            AudioSettingsStore.MusicMuted = true;
            AudioSettingsStore.Changed -= Handler;
            Assert.AreEqual(3, calls);
        }
    }
}
