using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>
    /// Знімки гри для перевірки вигляду й для звіту. Працюють, лише якщо задано змінну середовища ARCANE_CAPTURE_DIR —
    /// папку, куди класти PNG. У звичайному запуску тестів пропускаються.
    /// </summary>
    [Category("Screenshots")]
    public class ScreenshotTests
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("ARCANE_CAPTURE_DIR");

        [SetUp]
        public void SkipWithoutFolder()
        {
            if (string.IsNullOrEmpty(Folder)) Assert.Ignore("ARCANE_CAPTURE_DIR не задано");
        }

        [UnityTest]
        public IEnumerator Menu_AllTabs()
        {
            PlayerProgress.ResetToRookie();
            yield return TestScene.Load(stayInMenu: true);
            yield return new WaitForSecondsRealtime(1.2f); // відчиняються стулки
            yield return Shot("menu_wide", 1920, 1080);
            yield return Shot("menu_tall", 1080, 1920);
            yield return Shot("menu_4x3", 1440, 1080);

            MainMenu menu = Object.FindFirstObjectByType<MainMenu>();
            string[] tabs = { "menu_story", "menu_cards", null, "menu_quests" }; // 2 — сама вкладка «Бій»
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                menu.SelectTab(i);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot(tabs[i], 1920, 1080);
            }
        }

        [UnityTest]
        public IEnumerator Settings_Window()
        {
            yield return TestScene.Load(startMatch: true);
            yield return null;
            Object.FindAnyObjectByType<SettingsPanel>().Open();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("settings", 1920, 1080);
        }

        /// <summary>Усі чотири юніти обох команд, сутичка біля мосту, обидва заклинання, підбита башта, вибрана карта.</summary>
        [UnityTest]
        public IEnumerator Battle_Showcase()
        {
            yield return TestScene.Load(startMatch: true);
            UnitData ninja = Data("Warrior"), trooper = Data("Archer"), mech = Data("Treant"), drone = Data("Sorceress");
            var strike = TestScene.Load<FireballCardData>("Assets/Data/Cards/Fireball.asset");
            var repair = TestScene.Load<HealCardData>("Assets/Data/Cards/Heal.asset");

            Spawn(ninja, Team.Player, -5.2f, -2.5f);
            Spawn(trooper, Team.Player, -4.4f, -5f);
            Spawn(drone, Team.Player, -6f, -4f);
            Spawn(ninja, Team.Enemy, -5.2f, 2.5f);
            Spawn(trooper, Team.Enemy, -6f, 5f);
            Spawn(drone, Team.Enemy, -4.4f, 4f);
            Spawn(mech, Team.Player, 5f, -3f);
            Spawn(mech, Team.Enemy, 5.5f, 6f);
            GameObject.Find("Tower_Enemy_Right").GetComponent<Tower>().Health.TakeDamage(900f);
            yield return TestScene.Wait(2.2f);

            FireballEffect.Spawn(strike, Team.Player, new Vector2(-5.2f, 1.6f));
            HealZoneEffect.Spawn(repair, Team.Player, new Vector2(-5f, -2.6f));
            Object.FindFirstObjectByType<PlayerInputController>().SelectSlot(1);
            yield return TestScene.Wait(strike.travelTime + 0.1f); // удар у розпалі
            yield return Shot("battle_wide", 1920, 1080);
            yield return Shot("battle_tall", 1080, 1920);
        }

        /// <summary>Мех зблизька: десант, хода, залп по башті, загибель.</summary>
        [UnityTest]
        public IEnumerator Mech_CloseUp()
        {
            yield return TestScene.Load(startMatch: true);
            yield return new WaitForSecondsRealtime(1f); // відчиняються стулки
            Unit mech = Spawn(Data("Treant"), Team.Player, 4.6f, 4.3f);
            float[] pauses = { 0.15f, 0.45f, 1f };
            for (int i = 0; i < pauses.Length; i++)
            {
                yield return TestScene.Wait(pauses[i]);
                Near(mech.transform.position, 13f, "mech_" + (i + 1));
            }

            bool fired = false;
            mech.Combat.Attacked += (_, __) => fired = true;
            for (float t = 0f; t < 8f && !fired; t += Time.deltaTime) yield return null;
            yield return TestScene.Wait(0.05f);
            Near(mech.transform.position, 13f, "mech_shot");

            Vector2 place = mech.transform.position; // об'єкт правил зникає одразу, а модель ще падає й вибухає
            mech.Health.TakeDamage(99999f);
            yield return TestScene.Wait(0.9f);
            Near(place, 13f, "mech_death");
        }

        [UnityTest]
        public IEnumerator Units_CloseUp()
        {
            yield return TestScene.Load(startMatch: true);
            yield return new WaitForSecondsRealtime(1f); // відчиняються стулки
            Spawn(Data("Warrior"), Team.Player, -5.3f, -2.2f);
            Spawn(Data("Archer"), Team.Player, -4.2f, -3.6f);
            Spawn(Data("Sorceress"), Team.Player, -6.2f, -3f);
            Spawn(Data("Warrior"), Team.Enemy, -5f, 2.4f);
            Spawn(Data("Archer"), Team.Enemy, -6f, 3.8f);
            Spawn(Data("Sorceress"), Team.Enemy, -4f, 3.2f);
            for (int i = 1; i <= 3; i++)
            {
                yield return TestScene.Wait(1f);
                Near(new Vector2(-5f, 0.2f), 22f, "units_" + i);
            }
        }

        private static UnitData Data(string file) => TestScene.Load<UnitData>($"Assets/Data/Units/{file}.asset");

        private static Unit Spawn(UnitData data, Team team, float x, float y) =>
            UnitSpawner.Instance.Spawn(data, team, new Vector2(x, y));

        /// <summary>Знімок усього екрана. Спершу перемикаємо розкладку, а за два кадри написи повертаються до камери.</summary>
        private static IEnumerator Shot(string name, int width, int height)
        {
            ResponsiveLayout layout = ResponsiveLayout.Instance;
            layout.ForcedAspect = width / (float)height;
            yield return null;
            yield return null;
            CameraCapture.SavePng(Camera.main, Path.Combine(Folder, name + ".png"), width, height);
            layout.ForcedAspect = 0f;
        }

        /// <summary>Знімок зблизька: камера дивиться на точку поля збоку з відстані distance.</summary>
        private static void Near(Vector2 point, float distance, string name)
        {
            CameraRig rig = CameraRig.Instance;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(-0.75f, 0.25f, 0.62f), Field.Up);
            rig.SetShot(Field.Point(point, 1f) - rotation * Vector3.forward * distance, rotation, 26f, 90f, 0f);
            CameraCapture.SavePng(rig.Camera, Path.Combine(Folder, name + ".png"), 1000, 1000, false);
        }
    }
}
