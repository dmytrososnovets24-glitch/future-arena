using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Пружина для «живих» рухів: значення наздоганяє ціль, трохи перелітає її й заспокоюється.
    /// Віддача, присідання після кроку, нахил корпусу — усе це поштовхи такої пружини.
    /// </summary>
    public struct Spring
    {
        public float Value;
        public float Velocity;

        /// <summary>
        /// frequency — скільки коливань за секунду (жорсткість), damping — згасання: 1 — без перельоту, 0.3 — хитається.
        /// Формула неявна, тому пружина не «вибухає» навіть на великих кроках часу.
        /// </summary>
        public void Step(float target, float frequency, float damping, float dt)
        {
            float w = frequency * 2f * Mathf.PI;
            float f = 1f + 2f * dt * damping * w;
            float k = dt * w * w;
            float inverse = 1f / (f + dt * k);
            float value = (f * Value + dt * Velocity + dt * k * target) * inverse;
            Velocity = (Velocity + k * (target - Value)) * inverse;
            Value = value;
        }

        /// <summary>Поштовх: одразу додає швидкість.</summary>
        public void Kick(float impulse) => Velocity += impulse;
    }

    /// <summary>Та сама пружина для точки в просторі.</summary>
    public struct Spring3
    {
        private Spring x, y, z;

        public Vector3 Value
        {
            get => new Vector3(x.Value, y.Value, z.Value);
            set { x.Value = value.x; y.Value = value.y; z.Value = value.z; }
        }

        public Vector3 Velocity => new Vector3(x.Velocity, y.Velocity, z.Velocity);

        public void Step(Vector3 target, float frequency, float damping, float dt)
        {
            x.Step(target.x, frequency, damping, dt);
            y.Step(target.y, frequency, damping, dt);
            z.Step(target.z, frequency, damping, dt);
        }

        public void Kick(Vector3 impulse)
        {
            x.Kick(impulse.x);
            y.Kick(impulse.y);
            z.Kick(impulse.z);
        }
    }
}
