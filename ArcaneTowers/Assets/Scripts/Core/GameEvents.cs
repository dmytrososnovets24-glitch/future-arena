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
        public static event Action<Team, CardData, Vector2> CardPlayed;

        public static void RaiseUnitSpawned(Unit unit) => UnitSpawned?.Invoke(unit);
        public static void RaiseTowerDestroyed(Tower tower) => TowerDestroyed?.Invoke(tower);
        public static void RaiseCardPlayed(Team team, CardData card, Vector2 position) =>
            CardPlayed?.Invoke(team, card, position);

        // Очищаємо підписки при кожному запуску гри (на випадок вимкненого Domain Reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UnitSpawned = null;
            TowerDestroyed = null;
            CardPlayed = null;
        }
    }
}
