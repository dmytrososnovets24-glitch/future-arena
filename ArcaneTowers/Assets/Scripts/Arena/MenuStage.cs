using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Живий 3D-ангар за головним меню: Мех на платформі, загін поруч, дрони в повітрі. Моделі й анімації ті
    /// самі, що в бою. Камера ледь рухається за мишкою, тому видно глибину сцени.
    /// </summary>
    public class MenuStage : MonoBehaviour
    {
        /// <summary>Кадр: звідки й куди дивиться камера (координати сцени) і кут огляду.</summary>
        [System.Serializable]
        public struct Shot
        {
            public Vector3 position;
            public Vector3 target;
            public float fov;
        }

        [SerializeField] private CameraRig rig;
        [SerializeField] private Shot wide;
        [SerializeField] private Shot tall;
        [SerializeField] private UnitView mech;
        [Tooltip("Решта загону: стоять або ширяють поруч")]
        [SerializeField] private UnitView[] squad;
        [Tooltip("Куди дивиться кожен із загону (градуси: 0 — від камери)")]
        [SerializeField] private float[] squadYaw;
        [SerializeField] private float mechYaw = 158f;
        [Tooltip("Те, що повільно обертається: кільця платформи")]
        [SerializeField] private Transform[] spinning;
        [SerializeField] private Light[] flicker;

        private Vector2 look;          // згладжене положення мишки
        private Vector3 aim;           // куди дивиться Мех
        private float nextGlance;
        private float salute = -1f;
        private bool struck;
        private float[] flickerBase;

        private void OnEnable()
        {
            Stand(mech, mechYaw);
            for (int i = 0; i < squad.Length; i++) Stand(squad[i], squadYaw[i]);
            aim = Front(9f, 0f);
            flickerBase = new float[flicker.Length];
            for (int i = 0; i < flicker.Length; i++) flickerBase[i] = flicker[i].intensity;
            Frame(0f);
        }

        private static void Stand(UnitView view, float yaw)
        {
            view.Init(Team.Player, view.transform.position, view.transform.localScale.x, false);
            view.SetYaw(yaw);
        }

        /// <summary>Точка перед Мехом: side — праворуч чи ліворуч.</summary>
        private Vector3 Front(float distance, float side)
        {
            Vector2 forward = Field.Direction(mechYaw), right = new Vector2(forward.y, -forward.x);
            return Field.Point((Vector2)mech.transform.position + forward * distance + right * side, 1.5f);
        }

        /// <summary>Клік по Меху: замах і залп із гармат.</summary>
        public void Salute()
        {
            if (salute >= 0f) return;
            salute = 0f;
            struck = false;
        }

        private void Update()
        {
            float dt = RealTime.Delta;

            // Мех час від часу повертає корпус: оглядає ангар.
            nextGlance -= dt;
            if (nextGlance <= 0f)
            {
                nextGlance = Random.Range(2.2f, 4.5f);
                aim = Front(9f, Random.Range(-5.5f, 5.5f));
            }
            var input = new ViewInput { HasTarget = true, Target = aim };
            if (salute >= 0f)
            {
                if (salute == 0f)
                {
                    aim = Front(14f, 0f);
                    input.Target = aim;
                    nextGlance = 2.5f;
                    mech.BeginAttack(aim, 0.55f);
                }
                salute += dt;
                if (!struck && salute >= 0.55f)
                {
                    struck = true;
                    mech.Strike(aim);
                }
                if (salute > 2f) salute = -1f;
            }
            mech.Tick(mech.Position, input, dt);
            foreach (UnitView view in squad) view.Tick(view.Position, new ViewInput(), dt);

            for (int i = 0; i < spinning.Length; i++) spinning[i].Rotate(0f, (i % 2 == 0 ? 14f : -22f) * dt, 0f, Space.Self);
            for (int i = 0; i < flicker.Length; i++)
                flicker[i].intensity = flickerBase[i] * (0.9f + 0.2f * Mathf.PerlinNoise(Time.unscaledTime * 1.6f, i * 5.3f));

            var mouse = UnityEngine.InputSystem.Mouse.current;
            Vector2 wanted = Vector2.zero;
            if (mouse != null && Screen.width > 0)
            {
                Vector2 p = mouse.position.ReadValue();
                wanted = new Vector2(Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f));
            }
            look = Vector2.Lerp(look, wanted, 1f - Mathf.Exp(-3f * dt));
            Frame(Time.unscaledTime);
        }

        private void Frame(float time)
        {
            bool isWide = ResponsiveLayout.Instance == null || ResponsiveLayout.Instance.IsLandscape;
            Shot shot = isWide ? wide : tall;
            Vector3 forward = (shot.target - shot.position).normalized, right = Vector3.Cross(Field.Up, forward).normalized;
            Vector3 sway = right * (look.x * 0.55f + Mathf.Sin(time * 0.31f) * 0.12f) + Field.Up * (look.y * 0.30f + Mathf.Sin(time * 0.43f) * 0.06f);
            Vector3 position = shot.position + sway;
            rig.SetShot(position, Quaternion.LookRotation(shot.target - position, Field.Up), shot.fov, 32f, 0f);
        }
    }
}
