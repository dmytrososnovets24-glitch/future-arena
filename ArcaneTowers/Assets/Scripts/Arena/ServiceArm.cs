using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Роборука в ангарі меню: по колу обходить кілька робочих точок — сканує Меха, зварює деталь, відпочиває.
    /// Кожна точка задана положенням інструмента, а кути плечей рахує інверсна кінематика (теорема косинусів).
    /// </summary>
    public class ServiceArm : MonoBehaviour
    {
        public enum Work { Rest, Scan, Weld }

        [System.Serializable]
        public struct Stop
        {
            [Tooltip("Куди торкнутися інструментом (координати ангара)")] public Vector3 point;
            [Tooltip("Нахил інструмента: 90 — уперед, 180 — униз")] public float pitch;
            public float hold;
            public Work work;
        }

        private const float Travel = 1.7f; // секунд на переїзд до наступної точки

        [SerializeField] private Transform turn;
        [SerializeField] private Transform low;
        [SerializeField] private Transform high;
        [SerializeField] private Transform head;
        [SerializeField] private Transform tip;
        [SerializeField] private Renderer beam;
        [SerializeField] private Stop[] stops;
        [SerializeField] private int first;

        // Положення інструмента навколо основи: напрям, відстань, висота, нахил. Кожне доганяє ціль окремо, тому рух
        // виходить плавною дугою, а не прямою крізь саму руку.
        private readonly float[] value = new float[4], speed = new float[4];
        private static readonly float[] Lag = { 0.42f, 0.50f, 0.34f, 0.30f };
        private int current;
        private float time, nextSpark;

        private void OnEnable()
        {
            current = first;
            time = first * 0.8f;
            Aim(value, stops[current]);
            Solve();
        }

        private void Update()
        {
            float dt = RealTime.Delta;
            Stop stop = stops[current];
            time += dt;
            bool working = time > Travel;
            if (time > Travel + stop.hold)
            {
                time = 0f;
                current = (current + 1) % stops.Length;
                return;
            }

            // Під час роботи інструмент веде вздовж шва або водить променем угору-вниз.
            if (working && stop.work == Work.Weld) stop.point.x += Mathf.Sin((time - Travel) * 1.9f) * 0.22f;
            if (working && stop.work == Work.Scan) { stop.point.y += Mathf.Sin((time - Travel) * 1.6f) * 0.42f; stop.pitch += Mathf.Sin((time - Travel) * 1.6f) * 9f; }
            if (time < Travel * 0.35f) stop.point.y += 0.55f; // спершу піднятися, щоб нічого не зачепити

            var wanted = new float[4];
            Aim(wanted, stop);
            for (int i = 0; i < 4; i++)
                value[i] = i == 0
                    ? Mathf.SmoothDampAngle(value[i], wanted[i], ref speed[i], Lag[i], 160f, dt)
                    : Mathf.SmoothDamp(value[i], wanted[i], ref speed[i], Lag[i], 400f, dt);
            Solve();

            beam.enabled = working && stop.work == Work.Scan;
            if (working && stop.work == Work.Weld) Weld(dt);
        }

        private void Aim(float[] result, Stop stop)
        {
            Vector3 to = stop.point - turn.localPosition;
            result[0] = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            result[1] = new Vector2(to.x, to.z).magnitude;
            result[2] = to.y;
            result[3] = stop.pitch;
        }

        /// <summary>Два плеча й голівка в одній площині: зап'ястя відоме, лікоть — третя вершина трикутника.</summary>
        private void Solve()
        {
            float upper = high.localPosition.y, lower = head.localPosition.y, tool = tip.localPosition.y;
            float pitch = value[3] * Mathf.Deg2Rad;
            float forward = value[1] - Mathf.Sin(pitch) * tool, up = value[2] - low.localPosition.y - Mathf.Cos(pitch) * tool;
            float distance = Mathf.Clamp(Mathf.Sqrt(forward * forward + up * up), 0.6f, (upper + lower) * 0.998f);
            float shoulder = Mathf.Atan2(forward, up) - Angle(upper, distance, lower);
            float elbow = Mathf.PI - Angle(upper, lower, distance);

            turn.localRotation = Quaternion.Euler(0f, value[0], 0f);
            low.localRotation = Quaternion.Euler(shoulder * Mathf.Rad2Deg, 0f, 0f);
            high.localRotation = Quaternion.Euler(elbow * Mathf.Rad2Deg, 0f, 0f);
            head.localRotation = Quaternion.Euler(value[3] - (shoulder + elbow) * Mathf.Rad2Deg, 0f, 0f);
        }

        /// <summary>Кут трикутника між сторонами a і b навпроти сторони c.</summary>
        private static float Angle(float a, float b, float c) => Mathf.Acos(Mathf.Clamp((a * a + b * b - c * c) / (2f * a * b), -1f, 1f));

        private void Weld(float dt)
        {
            nextSpark -= dt;
            if (nextSpark > 0f) return;
            nextSpark = Random.Range(0.03f, 0.07f);
            Vector3 position = tip.position;
            AudioManager.PlayAt(SoundId.Weld, position);
            Fx.Glow(position, new Color(0.62f, 0.86f, 1f), Random.Range(0.35f, 0.75f), 0.06f);
            Fx.Glow(position, Color.white, Random.Range(0.12f, 0.24f), 0.05f);
            Fx.Sparks(position, Field.Up * 0.8f - tip.up * 0.4f, new Color(1f, 0.72f, 0.32f), 2);
            Fx.Light(position, new Color(0.55f, 0.80f, 1f), 3.4f, Random.Range(2f, 5.5f), 0.08f);
        }
    }
}
