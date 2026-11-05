using System;

namespace ArcaneTowers
{
    /// <summary>Що це за ціль: наземна, повітряна чи будівля.</summary>
    public enum UnitLayer
    {
        Ground,
        Air,
        Building
    }

    /// <summary>
    /// Які цілі може атакувати юніт або башта («допустимі цілі» з розділів 3 і 7 завдання).
    /// Прапорці можна комбінувати: Ground | Buildings.
    /// </summary>
    [Flags]
    public enum TargetMask
    {
        None = 0,
        Ground = 1 << 0,
        Air = 1 << 1,
        Buildings = 1 << 2,
        All = Ground | Air | Buildings
    }

    public static class TargetMaskExtensions
    {
        /// <summary>Чи дозволяє маска атакувати ціль такого шару.</summary>
        public static bool Allows(this TargetMask mask, UnitLayer layer)
        {
            switch (layer)
            {
                case UnitLayer.Ground: return (mask & TargetMask.Ground) != 0;
                case UnitLayer.Air: return (mask & TargetMask.Air) != 0;
                case UnitLayer.Building: return (mask & TargetMask.Buildings) != 0;
                default: return false;
            }
        }
    }
}
