using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Рішення ШІ: яку карту з руки зіграти і куди.</summary>
    public struct AIAction
    {
        public int Slot;
        public Vector2 Position;

        public AIAction(int slot, Vector2 position)
        {
            Slot = slot;
            Position = position;
        }
    }

    /// <summary>
    /// Стратегія ШІ. Різні стратегії (базова, покращена) можна підставляти в AIController,
    /// не змінюючи сам контролер.
    /// </summary>
    public interface IAIStrategy
    {
        /// <summary>Повертає true і дію, якщо зараз варто зіграти карту.</summary>
        bool TryChooseAction(CardPlayer self, out AIAction action);
    }
}
