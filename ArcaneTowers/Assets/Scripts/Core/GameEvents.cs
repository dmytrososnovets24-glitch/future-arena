using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Глобальні ігрові події. Логіка гри їх викликає, а UI, звук і ефекти — слухають.
    /// Так ігрова логіка нічого не знає про інтерфейс і аудіо.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<Unit> UnitSpawned;
        public static event Action<Tower> TowerDestroyed;

        public static void RaiseUnitSpawned(Unit unit) => UnitSpawned?.Invoke(unit);
        public static void RaiseTowerDestroyed(Tower tower) => TowerDestroyed?.Invoke(tower);

        // Очищаємо підписки при кожному запуску гри (на випадок вимкненого Domain Reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UnitSpawned = null;
            TowerDestroyed = null;
        }
    }
}
