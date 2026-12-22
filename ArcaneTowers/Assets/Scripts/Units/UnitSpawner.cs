using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Створює юнітів на полі з префаба і даних UnitData.</summary>
    public class UnitSpawner : MonoBehaviour
    {
        public static UnitSpawner Instance { get; private set; }

        [SerializeField] private Unit unitPrefab;
        [SerializeField] private Transform unitsRoot;

        private void Awake()
        {
            Instance = this;
        }

        public Unit Spawn(UnitData data, Team team, Vector2 position)
        {
            position = Arena.FreeSpot(position, data.bodyRadius);
            Lane lane = Arena.Instance.ClosestLane(position);

            Unit unit = Instantiate(unitPrefab, position, Quaternion.identity, unitsRoot);
            unit.name = $"{data.displayName}_{team}";
            unit.Init(data, team, lane);
            return unit;
        }
    }
}
