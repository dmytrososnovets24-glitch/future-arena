using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// ТИМЧАСОВИЙ інструмент: спавн ворожих юнітів з клавіатури, поки немає ШІ (етап 3).
    /// Z / X — випадковий ворог на ліву / праву дорогу, Q — автоспавн ворогів.
    /// </summary>
    public class DebugSpawner : MonoBehaviour
    {
        [SerializeField] private UnitData[] units;
        [SerializeField] private float autoSpawnInterval = 5f;

        private bool autoSpawn;
        private float timer;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.zKey.wasPressedThisFrame) SpawnEnemy(LaneSide.Left);
            if (keyboard.xKey.wasPressedThisFrame) SpawnEnemy(LaneSide.Right);
            if (keyboard.qKey.wasPressedThisFrame) autoSpawn = !autoSpawn;

            if (!autoSpawn) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = autoSpawnInterval;
                SpawnEnemy(Random.value < 0.5f ? LaneSide.Left : LaneSide.Right);
            }
        }

        private void SpawnEnemy(LaneSide side)
        {
            if (units == null || units.Length == 0) return;

            UnitData unit = units[Random.Range(0, units.Length)];
            float x = side == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            UnitSpawner.Instance.Spawn(unit, Team.Enemy, new Vector2(x, 6f));
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 600, 100),
                "ТЕСТ (до появи ШІ)\n" +
                "Z / X — ворожий юніт: ліва / права дорога\n" +
                "Q — автоспавн ворогів: " + (autoSpawn ? "увімкнено" : "вимкнено"));
        }
    }
}
