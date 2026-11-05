using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// ТИМЧАСОВИЙ інструмент етапу 1: спавн воїнів з клавіатури, щоб перевірити бій.
    /// На етапі 2 його замінять карти й енергія.
    /// </summary>
    public class DebugSpawner : MonoBehaviour
    {
        [SerializeField] private UnitData unit;
        [SerializeField] private float autoSpawnInterval = 4f;

        private bool autoSpawn;
        private float timer;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) Spawn(Team.Player, LaneSide.Left);
            if (keyboard.digit2Key.wasPressedThisFrame) Spawn(Team.Player, LaneSide.Right);
            if (keyboard.digit3Key.wasPressedThisFrame) Spawn(Team.Enemy, LaneSide.Left);
            if (keyboard.digit4Key.wasPressedThisFrame) Spawn(Team.Enemy, LaneSide.Right);
            if (keyboard.qKey.wasPressedThisFrame) autoSpawn = !autoSpawn;

            if (!autoSpawn) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = autoSpawnInterval;
                Spawn(Team.Player, Random.value < 0.5f ? LaneSide.Left : LaneSide.Right);
                Spawn(Team.Enemy, Random.value < 0.5f ? LaneSide.Left : LaneSide.Right);
            }
        }

        private void Spawn(Team team, LaneSide side)
        {
            float x = side == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float y = team == Team.Player ? -6f : 6f;
            UnitSpawner.Instance.Spawn(unit, team, new Vector2(x, y));
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 600, 100),
                "ЕТАП 1 — тест бою\n" +
                "1 / 2 — воїн гравця: ліва / права дорога\n" +
                "3 / 4 — воїн ворога: ліва / права дорога\n" +
                "Q — автоспавн: " + (autoSpawn ? "увімкнено" : "вимкнено"));
        }
    }
}
