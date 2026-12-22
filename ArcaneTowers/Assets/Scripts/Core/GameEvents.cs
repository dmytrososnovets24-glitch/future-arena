using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Глобальні ігрові події. Логіка гри їх викликає, а UI, звук і ефекти — слухають.
    /// Так ігрова логіка нічого не знає про інтерфейс, аудіо та візуальні ефекти.
    /// </summary>
    public static class GameEvents
    {
        // --- Юніти й споруди ---
        public static event Action<Unit> UnitSpawned;
        public static event Action<Unit> UnitDied;
        /// <summary>Юніт ударив (ranged = випустив снаряд).</summary>
        public static event Action<Unit, Health, bool> UnitAttacked;
        public static event Action<Tower> TowerFired;
        public static event Action<Tower> TowerDestroyed;
        /// <summary>Снаряд влучив у ціль у точці.</summary>
        public static event Action<Vector2> ProjectileHit;
        /// <summary>HP змінилося: delta &lt; 0 — шкода, delta &gt; 0 — лікування (для чисел над головою).</summary>
        public static event Action<Health, float> HealthDelta;

        // --- Карти й заклинання ---
        public static event Action<Team, CardData, Vector2> CardPlayed;
        public static event Action<Vector2, float> FireballExploded;
        /// <summary>Гравець вибрав карту в руці.</summary>
        public static event Action<int> CardSelected;
        /// <summary>Гравцеві відмовлено в розіграші карти (нестача енергії, не те місце).</summary>
        public static event Action<PlayResult> PlayRejected;

        public static void RaiseUnitSpawned(Unit unit) => UnitSpawned?.Invoke(unit);
        public static void RaiseUnitDied(Unit unit) => UnitDied?.Invoke(unit);
        public static void RaiseUnitAttacked(Unit unit, Health target, bool ranged) => UnitAttacked?.Invoke(unit, target, ranged);
        public static void RaiseTowerFired(Tower tower) => TowerFired?.Invoke(tower);
        public static void RaiseTowerDestroyed(Tower tower) => TowerDestroyed?.Invoke(tower);
        public static void RaiseProjectileHit(Vector2 position) => ProjectileHit?.Invoke(position);
        public static void RaiseHealthDelta(Health health, float delta) => HealthDelta?.Invoke(health, delta);

        public static void RaiseCardPlayed(Team team, CardData card, Vector2 position) =>
            CardPlayed?.Invoke(team, card, position);
        public static void RaiseFireballExploded(Vector2 position, float radius) => FireballExploded?.Invoke(position, radius);
        public static void RaiseCardSelected(int slot) => CardSelected?.Invoke(slot);
        public static void RaisePlayRejected(PlayResult result) => PlayRejected?.Invoke(result);

        // Очищаємо підписки при кожному запуску гри (на випадок вимкненого Domain Reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UnitSpawned = null;
            UnitDied = null;
            UnitAttacked = null;
            TowerFired = null;
            TowerDestroyed = null;
            ProjectileHit = null;
            HealthDelta = null;
            CardPlayed = null;
            FireballExploded = null;
            CardSelected = null;
            PlayRejected = null;
        }
    }
}
